using System;
using System.Collections.Generic;
using TimelineUI.Model;

namespace TimelineUI.Evaluation
{
    /// <summary>
    /// Evaluates "time t to scene state" for a whole sequence, with one <see cref="ITrackEvaluator"/> per track type.
    /// Marker tracks are not evaluated here: markers fire during playback (see Playback.TimelinePlayer).
    /// </summary>
    public sealed class SequenceEvaluator
    {
        readonly Dictionary<Type, ITrackEvaluator> evaluators = new Dictionary<Type, ITrackEvaluator>();

        public SequenceEvaluator Register(ITrackEvaluator evaluator)
        {
            if (evaluator == null) throw new ArgumentNullException(nameof(evaluator));
            evaluators[evaluator.TrackType] = evaluator;
            return this;
        }

        /// <summary>Evaluates every unmuted track that has an evaluator for its type.</summary>
        public void Evaluate(Sequence sequence, TimeTick time)
        {
            if (sequence == null) throw new ArgumentNullException(nameof(sequence));
            foreach (var track in sequence.Tracks)
            {
                if (track.Muted) continue;
                if (evaluators.TryGetValue(track.GetType(), out var evaluator)) evaluator.Evaluate(track, time);
            }
        }
    }
}
