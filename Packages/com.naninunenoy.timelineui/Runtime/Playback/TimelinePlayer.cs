using System;
using System.Collections.Generic;
using TimelineUI.Evaluation;
using TimelineUI.Model;
using TimelineUI.View;

namespace TimelineUI.Playback
{
    /// <summary>
    /// Moves the playhead, evaluates the sequence there and fires markers.
    /// Call <see cref="Update"/> every frame (for example from MonoBehaviour.Update).
    /// </summary>
    public sealed class TimelinePlayer
    {
        readonly ITimelineModelSource model;
        readonly TimelineViewState viewState;
        readonly SequenceEvaluator evaluator;
        readonly List<(MarkerTrack track, Marker marker)> firing = new List<(MarkerTrack, Marker)>();

        // True until the first Update after Play or a jump, so markers at the start time fire too.
        bool includeStart;

        /// <summary>Fire markers passed while scrubbing forward. Off by default.</summary>
        public bool FireMarkersWhileScrubbing { get; set; }

        /// <summary>Playback speed. 1 is real time.</summary>
        public double Speed { get; set; } = 1.0;

        public bool IsPlaying => viewState.IsPlaying;

        public event Action<MarkerTrack, Marker> MarkerFired;

        public TimelinePlayer(ITimelineModelSource model, TimelineViewState viewState, SequenceEvaluator evaluator)
        {
            this.model = model ?? throw new ArgumentNullException(nameof(model));
            this.viewState = viewState ?? throw new ArgumentNullException(nameof(viewState));
            this.evaluator = evaluator ?? throw new ArgumentNullException(nameof(evaluator));
        }

        public void Attach(ITimelineEvents events)
        {
            events.PlayheadScrubbed += OnScrubbed;
            events.PlayRequested += Play;
            events.PauseRequested += Pause;
            model.Changed += OnModelChanged;
        }

        public void Detach(ITimelineEvents events)
        {
            events.PlayheadScrubbed -= OnScrubbed;
            events.PlayRequested -= Play;
            events.PauseRequested -= Pause;
            model.Changed -= OnModelChanged;
        }

        public void Play()
        {
            if (IsPlaying) return;
            var playhead = viewState.Playhead;
            if (TryGetLoop(out var loop))
            {
                if (!loop.Contains(playhead)) Jump(loop.Start);
            }
            else if (playhead >= model.Current.Duration)
            {
                Jump(TimeTick.Zero);
            }
            includeStart = true;
            viewState.IsPlaying = true;
        }

        public void Pause() => viewState.IsPlaying = false;

        public void TogglePlay()
        {
            if (IsPlaying) Pause();
            else Play();
        }

        /// <summary>Moves the playhead without playing through, clamped to [0, Duration].</summary>
        public void Seek(TimeTick time, bool scrubbing = true)
        {
            var previous = viewState.Playhead;
            time = Clamp(time, TimeTick.Zero, model.Current.Duration);
            if (scrubbing && FireMarkersWhileScrubbing && time > previous) FireMarkers(previous, time, false);
            Jump(time);
        }

        public void Update(double deltaSeconds)
        {
            if (!IsPlaying || deltaSeconds <= 0) return;

            var from = viewState.Playhead;
            var to = from + TimeConversion.FromSeconds(deltaSeconds * Speed);
            var start = includeStart;
            includeStart = false;

            if (TryGetLoop(out var loop) && to >= loop.End)
            {
                // Markers at the loop end are outside [Start, End), so stop just before it.
                FireMarkers(from, loop.End - new TimeTick(1), start);
                to = loop.Start + new TimeTick((to - loop.End).Value % loop.Length.Value);
                FireMarkers(loop.Start, to, true);
            }
            else if (to >= model.Current.Duration)
            {
                to = model.Current.Duration;
                FireMarkers(from, to, start);
                viewState.IsPlaying = false;
            }
            else
            {
                FireMarkers(from, to, start);
            }

            viewState.Playhead = to;
            Evaluate();
        }

        public void Evaluate() => evaluator.Evaluate(model.Current, viewState.Playhead);

        void OnScrubbed(TimeTick time) => Seek(time);

        void OnModelChanged(ModelChange change) => Evaluate();

        void Jump(TimeTick time)
        {
            viewState.Playhead = time;
            includeStart = true;
            Evaluate();
        }

        bool TryGetLoop(out TimeRange loop)
        {
            loop = viewState.LoopRange ?? default;
            return viewState.LoopEnabled && viewState.LoopRange.HasValue && !loop.IsEmpty;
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
            // Stable sort by time keeps track order for markers at the same time.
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

        static TimeTick Clamp(TimeTick value, TimeTick min, TimeTick max) => TimeTick.Max(min, TimeTick.Min(max, value));
    }
}
