using System;
using System.Collections.Generic;
using TimelineUI.Model;

namespace TimelineUI.Playback
{
    /// <summary>
    /// The clock of playback: moves the time, evaluates the sequence there and fires markers.
    /// Call <see cref="Update"/> every frame (for example from MonoBehaviour.Update).
    /// It knows nothing about the UI: connect <see cref="TimeChanged"/> and <see cref="PlayingChanged"/> to it yourself.
    /// </summary>
    public sealed class TimelinePlayer : IDisposable
    {
        static readonly TimeTick OneTick = new TimeTick(1);

        readonly ITimelineModelSource model;
        readonly SequenceEvaluator evaluator;
        readonly List<(MarkerTrack track, Marker marker)> firing = new List<(MarkerTrack, Marker)>();

        TimeTick time;
        bool isPlaying;
        bool disposed;

        // True until the first Update after Play or a jump, so markers at the start time fire too.
        bool includeStart;

        public TimeTick Time => time;
        public bool IsPlaying => isPlaying;
        public SequenceEvaluator Evaluator => evaluator;

        /// <summary>Playback speed. 1 is real time.</summary>
        public double Speed { get; set; } = 1.0;

        /// <summary>The range to loop over while playing. Null or empty: no loop.</summary>
        public TimeRange? LoopRange { get; set; }

        /// <summary>Fire markers passed while seeking forward. Off by default.</summary>
        public bool FireMarkersWhileScrubbing { get; set; }

        public event Action<TimeTick> TimeChanged;
        public event Action<bool> PlayingChanged;
        public event Action<MarkerTrack, Marker> MarkerFired;

        public TimelinePlayer(ITimelineModelSource model, SequenceEvaluator evaluator = null)
        {
            this.model = model ?? throw new ArgumentNullException(nameof(model));
            this.evaluator = evaluator ?? new SequenceEvaluator();
            model.Changed += OnModelChanged;
        }

        public void Play()
        {
            if (isPlaying || disposed) return;
            if (TryGetLoop(out var loop))
            {
                if (!loop.Contains(time)) Jump(loop.Start);
            }
            else if (time >= model.Current.Duration)
            {
                Jump(TimeTick.Zero);
            }
            includeStart = true;
            SetPlaying(true);
        }

        public void Pause() => SetPlaying(false);

        public void TogglePlay()
        {
            if (isPlaying) Pause();
            else Play();
        }

        /// <summary>Moves to <paramref name="target"/> (clamped to [0, Duration]) without playing through.</summary>
        public void Seek(TimeTick target)
        {
            if (disposed) return;
            var previous = time;
            target = TimeTick.Max(TimeTick.Zero, TimeTick.Min(model.Current.Duration, target));
            if (FireMarkersWhileScrubbing && target > previous) FireMarkers(previous, target, false);
            Jump(target);
        }

        public void Update(double deltaSeconds)
        {
            if (!isPlaying || disposed || deltaSeconds <= 0) return;

            var sequence = model.Current;
            var from = time;
            var to = from + TimeConversion.FromSeconds(deltaSeconds * Speed);
            var start = includeStart;
            includeStart = false;

            if (TryGetLoop(out var loop) && to >= loop.End)
            {
                // The loop end is outside [Start, End), so play up to just before it, then jump back.
                var last = loop.End - OneTick;
                FireMarkers(from, last, start);
                evaluator.Advance(sequence, from, last);
                to = loop.Start + new TimeTick((to - loop.End).Value % loop.Length.Value);
                evaluator.Evaluate(sequence, loop.Start, true);
                FireMarkers(loop.Start, to, true);
                evaluator.Advance(sequence, loop.Start, to);
                SetTime(to);
                return;
            }

            if (to >= sequence.Duration)
            {
                to = sequence.Duration;
                FireMarkers(from, to, start);
                evaluator.Advance(sequence, from, to);
                SetTime(to);
                SetPlaying(false);
                return;
            }

            FireMarkers(from, to, start);
            evaluator.Advance(sequence, from, to);
            SetTime(to);
        }

        /// <summary>Evaluates again at the current time, for example after changing bindings.</summary>
        public void Evaluate()
        {
            if (!disposed) evaluator.Evaluate(model.Current, time, isPlaying);
        }

        /// <summary>Stops listening to the model and exits and destroys every clip behaviour.</summary>
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            model.Changed -= OnModelChanged;
            isPlaying = false;
            evaluator.Reset();
        }

        void OnModelChanged(ModelChange change)
        {
            // A replaced sequence may reuse ids with new objects: start the behaviours over.
            if (change.IsReset) evaluator.Reset();
            Evaluate();
        }

        void Jump(TimeTick target)
        {
            includeStart = true;
            evaluator.Evaluate(model.Current, target, false);
            SetTime(target);
        }

        void SetTime(TimeTick value)
        {
            if (time == value) return;
            time = value;
            TimeChanged?.Invoke(value);
        }

        void SetPlaying(bool value)
        {
            if (isPlaying == value) return;
            isPlaying = value;
            PlayingChanged?.Invoke(value);
        }

        bool TryGetLoop(out TimeRange loop)
        {
            loop = LoopRange ?? default;
            return LoopRange.HasValue && !loop.IsEmpty;
        }

        /// <summary>Fires markers in (from, to], or [from, to] when <paramref name="includeFrom"/>, in time order.</summary>
        void FireMarkers(TimeTick from, TimeTick to, bool includeFrom)
        {
            if (MarkerFired == null || to < from) return;
            firing.Clear();
            foreach (var track in model.Current.Tracks)
            {
                if (track.Muted || !(track is MarkerTrack markerTrack)) continue;
                foreach (var marker in markerTrack.Markers)
                {
                    var t = marker.Time;
                    if ((includeFrom ? t >= from : t > from) && t <= to) firing.Add((markerTrack, marker));
                }
            }
            // Insertion sort is stable: markers at the same time keep track order.
            for (var i = 1; i < firing.Count; i++)
            {
                var current = firing[i];
                var j = i - 1;
                while (j >= 0 && firing[j].marker.Time > current.marker.Time)
                {
                    firing[j + 1] = firing[j];
                    j--;
                }
                firing[j + 1] = current;
            }
            foreach (var (track, marker) in firing) MarkerFired?.Invoke(track, marker);
        }
    }
}
