using TimelineUI.Model;

namespace TimelineUI.Evaluation
{
    /// <summary>
    /// Applies one clip to the scene at a given time. Implement it as a function of time:
    /// seeking to any time must give the same result, whatever was evaluated before.
    /// </summary>
    public interface IClipEvaluator
    {
        /// <param name="localTime">Time since the clip's start, in [0, Length).</param>
        void Evaluate(ClipTrack track, Clip clip, TimeTick localTime);
    }
}
