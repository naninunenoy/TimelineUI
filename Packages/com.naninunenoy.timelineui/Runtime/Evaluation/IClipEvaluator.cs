using TimelineUI.Model;

namespace TimelineUI.Evaluation
{
    /// <summary>Applies one clip to the scene. Must be a function of time (see <see cref="ITrackEvaluator"/>).</summary>
    public interface IClipEvaluator
    {
        /// <param name="localTime">Time since the clip's start, in [0, Length).</param>
        void Evaluate(ClipTrack track, Clip clip, TimeTick localTime);
    }

    /// <summary>Calls an <see cref="IClipEvaluator"/> for every clip active at the time.</summary>
    public sealed class ClipTrackEvaluator : TrackEvaluator<ClipTrack>
    {
        readonly IClipEvaluator clipEvaluator;

        public ClipTrackEvaluator(IClipEvaluator clipEvaluator)
        {
            this.clipEvaluator = clipEvaluator ?? throw new System.ArgumentNullException(nameof(clipEvaluator));
        }

        protected override void Evaluate(ClipTrack track, TimeTick time)
        {
            foreach (var clip in track.Clips)
            {
                if (clip.Contains(time)) clipEvaluator.Evaluate(track, clip, time - clip.Start);
            }
        }
    }
}
