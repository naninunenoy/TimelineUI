using System;
using TimelineUI.Model;

namespace TimelineUI.Evaluation
{
    /// <summary>Evaluates "time t to scene state" for a whole sequence.</summary>
    public sealed class SequenceEvaluator
    {
        readonly IClipEvaluator clipEvaluator;

        public SequenceEvaluator(IClipEvaluator clipEvaluator)
        {
            this.clipEvaluator = clipEvaluator ?? throw new ArgumentNullException(nameof(clipEvaluator));
        }

        /// <summary>Calls the clip evaluator for every clip active at <paramref name="time"/> on unmuted tracks.</summary>
        public void Evaluate(Sequence sequence, TimeTick time)
        {
            if (sequence == null) throw new ArgumentNullException(nameof(sequence));
            foreach (var track in sequence.Tracks)
            {
                if (track.Muted || !(track is ClipTrack clipTrack)) continue;
                foreach (var clip in clipTrack.Clips)
                {
                    if (clip.Contains(time)) clipEvaluator.Evaluate(clipTrack, clip, time - clip.Start);
                }
            }
        }
    }
}
