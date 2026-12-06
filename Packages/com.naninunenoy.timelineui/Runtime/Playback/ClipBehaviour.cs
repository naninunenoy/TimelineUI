using TimelineUI.Model;

namespace TimelineUI.Playback
{
    /// <summary>
    /// What a clip does during playback. The data lives in the clip (a <see cref="Model.Clip"/> subclass);
    /// derive from <see cref="ClipBehaviour{TClip}"/> to write the behaviour for it.
    /// </summary>
    /// <remarks>
    /// One instance exists per clip, created the first time the clip becomes active and destroyed when the
    /// clip is removed or the evaluator is reset. Call order: OnCreate, then any number of
    /// (OnEnter, Evaluate..., OnExit), then OnDestroy.
    /// <para>
    /// <see cref="Evaluate"/> must be a function of time: seeking to any time must give the same scene,
    /// whatever was evaluated before. Put side effects that cannot be undone by seeking
    /// (creating objects, playing sounds) in <see cref="OnEnter"/> and <see cref="OnExit"/>.
    /// </para>
    /// <para>
    /// Before changing scene state, record it with <see cref="ClipContext.State"/>, so that a preview can put the
    /// scene back as it was (see <see cref="StateRecorder"/>).
    /// </para>
    /// </remarks>
    public abstract class ClipBehaviour
    {
        /// <summary>The clip this behaviour belongs to. Set before <see cref="OnCreate"/>.</summary>
        public Clip Clip { get; internal set; }

        /// <summary>Called once, after <see cref="Clip"/> is set.</summary>
        protected virtual void OnCreate()
        {
        }

        /// <summary>The time moved into the clip's range [Start, End).</summary>
        protected virtual void OnEnter(ClipContext context)
        {
        }

        /// <summary>Called for every evaluation while the time is inside the clip's range.</summary>
        protected virtual void Evaluate(ClipContext context)
        {
        }

        /// <summary>The time moved out of the clip's range, or the clip was removed, muted or the evaluator reset.</summary>
        protected virtual void OnExit(ClipContext context)
        {
        }

        /// <summary>The clip was removed or the evaluator was reset. Release what the behaviour holds.</summary>
        protected virtual void OnDestroy()
        {
        }

        // Entry points for SequenceEvaluator, so that the hooks stay protected in any assembly.
        internal void InvokeCreate() => OnCreate();
        internal void InvokeEnter(ClipContext context) => OnEnter(context);
        internal void InvokeEvaluate(ClipContext context) => Evaluate(context);
        internal void InvokeExit(ClipContext context) => OnExit(context);
        internal void InvokeDestroy() => OnDestroy();
    }

    /// <summary>The behaviour for clips of type <typeparamref name="TClip"/> (and subclasses without their own behaviour).</summary>
    public abstract class ClipBehaviour<TClip> : ClipBehaviour where TClip : Clip
    {
        public new TClip Clip => (TClip)base.Clip;
    }

    /// <summary>What a <see cref="ClipBehaviour"/> gets on each call.</summary>
    public readonly struct ClipContext
    {
        public ClipTrack Track { get; }

        /// <summary>The sequence time.</summary>
        public TimeTick Time { get; }

        /// <summary>Time since the clip's start, clamped to [0, Length].</summary>
        public TimeTick LocalTime { get; }

        public TimeTick Length { get; }

        /// <summary>The object the track's BindingId resolved to, or null if it did not resolve.</summary>
        public object Binding { get; }

        /// <summary>True during playback; false while seeking or scrubbing.</summary>
        public bool IsPlaying { get; }

        /// <summary>
        /// Records state before it is changed, to put it back when the clip is removed or muted, or the evaluator is reset.
        /// Undoing a change when the clip ends is still the job of <see cref="ClipBehaviour"/>.OnExit.
        /// </summary>
        public StateRecorder State { get; }

        public ClipContext(ClipTrack track, Clip clip, TimeTick time, object binding, bool isPlaying, StateRecorder state = default)
        {
            Track = track;
            Time = time;
            Length = clip.Length;
            LocalTime = TimeTick.Max(TimeTick.Zero, TimeTick.Min(clip.Length, time - clip.Start));
            Binding = binding;
            IsPlaying = isPlaying;
            State = state;
        }

        /// <summary><see cref="LocalTime"/> / <see cref="Length"/>, in [0, 1].</summary>
        public double NormalizedTime => Length.Value > 0 ? (double)LocalTime.Value / Length.Value : 0;

        public T GetBinding<T>() where T : class => Binding as T;
    }
}
