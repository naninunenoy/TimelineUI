using System;
using TimelineUI.Model;

namespace TimelineUI.Evaluation
{
    /// <summary>
    /// Applies one track to the scene at a given time. Implement it as a function of time:
    /// seeking to any time must give the same result, whatever was evaluated before.
    /// </summary>
    public interface ITrackEvaluator
    {
        Type TrackType { get; }
        void Evaluate(Track track, TimeTick time);
    }

    public abstract class TrackEvaluator<TTrack> : ITrackEvaluator where TTrack : Track
    {
        public Type TrackType => typeof(TTrack);

        public void Evaluate(Track track, TimeTick time) => Evaluate((TTrack)track, time);

        protected abstract void Evaluate(TTrack track, TimeTick time);
    }
}
