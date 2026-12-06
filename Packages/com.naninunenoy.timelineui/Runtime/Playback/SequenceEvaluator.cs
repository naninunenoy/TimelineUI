using System;
using System.Collections.Generic;
using TimelineUI.Model;

namespace TimelineUI.Playback
{
    /// <summary>
    /// Applies a sequence at a time: calls the clip behaviours and the property applier.
    /// It remembers which clips are active, to call OnEnter / OnExit when that changes.
    /// </summary>
    /// <remarks>
    /// Enter/exit rules:
    /// <list type="bullet">
    /// <item><see cref="Evaluate"/> (seek, scrub): clips active before but not now get OnExit, then clips active now
    /// but not before get OnEnter. Clips jumped over get nothing. The active set depends only on the time,
    /// so seeking anywhere gives the same active clips whatever happened before.</item>
    /// <item><see cref="Advance"/> (playback): additionally, clips that start and end within the step get
    /// OnEnter then OnExit, so short clips are not skipped at low frame rates.</item>
    /// <item>Exits run before enters, exits in reverse order of entering, enters in track and clip order.</item>
    /// </list>
    /// State recorded through <see cref="StateRecorder"/> is put back when the track or clip that recorded it is
    /// removed or muted, and on <see cref="Reset"/>.
    /// Marker tracks are not handled here: markers fire during playback (see <see cref="TimelinePlayer"/>).
    /// </remarks>
    public sealed class SequenceEvaluator : IDisposable
    {
        readonly struct ActiveClip
        {
            public readonly ClipTrack Track;
            public readonly Clip Clip;

            public ActiveClip(ClipTrack track, Clip clip)
            {
                Track = track;
                Clip = clip;
            }
        }

        readonly ClipBehaviourRegistry registry;
        readonly IBindingResolver bindings;
        readonly IPropertyApplier properties;

        // Null values mean "no behaviour registered for this clip", to avoid looking it up again.
        readonly Dictionary<string, ClipBehaviour> behaviours = new Dictionary<string, ClipBehaviour>();
        List<ActiveClip> active = new List<ActiveClip>();
        List<ActiveClip> next = new List<ActiveClip>();
        readonly HashSet<string> activeIds = new HashSet<string>();
        readonly HashSet<string> nextIds = new HashSet<string>();
        readonly HashSet<string> presentIds = new HashSet<string>();
        readonly List<string> staleIds = new List<string>();
        readonly List<ActiveClip> crossing = new List<ActiveClip>();
        readonly StateSnapshot snapshot = new StateSnapshot();
        readonly HashSet<string> stateOwners = new HashSet<string>();
        TimeTick lastTime;

        /// <summary>
        /// Whether state recorded through <see cref="StateRecorder"/> is kept, to be put back later. On by default.
        /// Turn it off to keep what the timeline did after it ends (for example the last pose of a cutscene).
        /// </summary>
        public bool RecordState { get; set; } = true;

        /// <summary>The number of recorded pieces of state that have not been put back yet.</summary>
        public int RecordedStateCount => snapshot.Count;

        /// <summary>
        /// Called when a behaviour or the property applier throws. Evaluation goes on with the next one.
        /// Defaults to UnityEngine.Debug.LogException.
        /// </summary>
        public Action<Exception> ExceptionHandler { get; set; } = UnityEngine.Debug.LogException;

        public SequenceEvaluator(ClipBehaviourRegistry registry = null, IBindingResolver bindings = null, IPropertyApplier properties = null)
        {
            this.registry = registry ?? new ClipBehaviourRegistry();
            this.bindings = bindings;
            this.properties = properties;
        }

        /// <summary>Ids of the clips that are active now, in the order they were entered.</summary>
        public IEnumerable<string> ActiveClipIds
        {
            get
            {
                foreach (var entry in active) yield return entry.Clip.Id;
            }
        }

        /// <summary>Applies the sequence at <paramref name="time"/> as a seek.</summary>
        public void Evaluate(Sequence sequence, TimeTick time, bool isPlaying = false)
        {
            if (sequence == null) throw new ArgumentNullException(nameof(sequence));

            next.Clear();
            nextIds.Clear();
            presentIds.Clear();
            foreach (var track in sequence.Tracks)
            {
                if (!(track is ClipTrack clipTrack)) continue;
                foreach (var clip in clipTrack.Clips)
                {
                    presentIds.Add(clip.Id);
                    if (track.Muted || !clip.Contains(time)) continue;
                    next.Add(new ActiveClip(clipTrack, clip));
                    nextIds.Add(clip.Id);
                }
            }

            for (var i = active.Count - 1; i >= 0; i--)
            {
                var entry = active[i];
                if (!nextIds.Contains(entry.Clip.Id)) Call(entry, time, isPlaying, CallKind.Exit);
            }
            DestroyBehavioursNotIn(presentIds);
            ReleaseStateOfRemovedOrMuted(sequence);
            foreach (var entry in next)
            {
                if (!activeIds.Contains(entry.Clip.Id)) Call(entry, time, isPlaying, CallKind.Enter);
            }

            (active, next) = (next, active);
            activeIds.Clear();
            activeIds.UnionWith(nextIds);
            lastTime = time;

            foreach (var track in sequence.Tracks)
            {
                if (track.Muted) continue;
                if (track is PropertyTrack propertyTrack)
                {
                    if (properties == null) continue;
                    try
                    {
                        properties.Apply(new PropertyContext(propertyTrack, time, propertyTrack.Sample(time), Resolve(track), isPlaying, Recorder(track.Id)));
                    }
                    catch (Exception e)
                    {
                        ExceptionHandler?.Invoke(e);
                    }
                }
                else if (track is ClipTrack)
                {
                    foreach (var entry in active)
                    {
                        if (entry.Track == track) Call(entry, time, isPlaying, CallKind.Evaluate);
                    }
                }
            }
        }

        /// <summary>
        /// Applies the sequence at <paramref name="to"/> as playback from <paramref name="from"/>:
        /// clips that start and end within (from, to] get OnEnter and OnExit too.
        /// </summary>
        public void Advance(Sequence sequence, TimeTick from, TimeTick to)
        {
            if (sequence == null) throw new ArgumentNullException(nameof(sequence));
            if (to < from)
            {
                Evaluate(sequence, to, true);
                return;
            }

            crossing.Clear();
            foreach (var track in sequence.Tracks)
            {
                if (track.Muted || !(track is ClipTrack clipTrack)) continue;
                foreach (var clip in clipTrack.Clips)
                {
                    if (clip.Start > from && clip.End <= to && !activeIds.Contains(clip.Id)) crossing.Add(new ActiveClip(clipTrack, clip));
                }
            }
            crossing.Sort((a, b) => a.Clip.Start.CompareTo(b.Clip.Start));
            foreach (var entry in crossing)
            {
                Call(entry, entry.Clip.Start, true, CallKind.Enter);
                Call(entry, entry.Clip.End, true, CallKind.Exit);
            }
            Evaluate(sequence, to, true);
        }

        /// <summary>
        /// Exits every active clip, destroys every behaviour and puts back all recorded state.
        /// Use it when the sequence is replaced or a preview ends.
        /// </summary>
        public void Reset()
        {
            for (var i = active.Count - 1; i >= 0; i--) Call(active[i], lastTime, false, CallKind.Exit);
            active.Clear();
            activeIds.Clear();
            presentIds.Clear();
            DestroyBehavioursNotIn(presentIds);
            snapshot.RestoreAll(ExceptionHandler);
        }

        public void Dispose() => Reset();

        enum CallKind
        {
            Enter,
            Evaluate,
            Exit,
        }

        void Call(ActiveClip entry, TimeTick time, bool isPlaying, CallKind kind)
        {
            var behaviour = GetBehaviour(entry.Clip);
            if (behaviour == null) return;
            var context = new ClipContext(entry.Track, entry.Clip, time, Resolve(entry.Track), isPlaying, Recorder(entry.Clip.Id));
            try
            {
                switch (kind)
                {
                    case CallKind.Enter:
                        behaviour.InvokeEnter(context);
                        break;
                    case CallKind.Evaluate:
                        behaviour.InvokeEvaluate(context);
                        break;
                    default:
                        behaviour.InvokeExit(context);
                        break;
                }
            }
            catch (Exception e)
            {
                ExceptionHandler?.Invoke(e);
            }
        }

        ClipBehaviour GetBehaviour(Clip clip)
        {
            if (behaviours.TryGetValue(clip.Id, out var behaviour) && (behaviour == null || behaviour.Clip == clip)) return behaviour;
            if (behaviour != null) Destroy(behaviour);

            behaviour = registry.Create(clip);
            behaviours[clip.Id] = behaviour;
            if (behaviour == null) return null;
            behaviour.Clip = clip;
            try
            {
                behaviour.InvokeCreate();
            }
            catch (Exception e)
            {
                ExceptionHandler?.Invoke(e);
            }
            return behaviour;
        }

        void DestroyBehavioursNotIn(HashSet<string> keep)
        {
            staleIds.Clear();
            foreach (var id in behaviours.Keys)
            {
                if (!keep.Contains(id)) staleIds.Add(id);
            }
            foreach (var id in staleIds)
            {
                var behaviour = behaviours[id];
                behaviours.Remove(id);
                if (behaviour != null) Destroy(behaviour);
            }
        }

        void Destroy(ClipBehaviour behaviour)
        {
            try
            {
                behaviour.InvokeDestroy();
            }
            catch (Exception e)
            {
                ExceptionHandler?.Invoke(e);
            }
        }

        StateRecorder Recorder(string owner) => RecordState ? new StateRecorder(snapshot, owner) : default;

        // State is owned by clips (recorded in their behaviour) and property tracks (recorded by the applier).
        void ReleaseStateOfRemovedOrMuted(Sequence sequence)
        {
            if (snapshot.Count == 0) return;
            stateOwners.Clear();
            foreach (var track in sequence.Tracks)
            {
                if (track.Muted) continue;
                if (track is PropertyTrack) stateOwners.Add(track.Id);
                else if (track is ClipTrack clipTrack)
                {
                    foreach (var clip in clipTrack.Clips) stateOwners.Add(clip.Id);
                }
            }
            snapshot.ReleaseOwnersNotIn(stateOwners, ExceptionHandler);
        }

        object Resolve(Track track) => string.IsNullOrEmpty(track.BindingId) ? null : bindings?.Resolve(track.BindingId);
    }
}
