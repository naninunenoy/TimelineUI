using System.Collections.Generic;
using NUnit.Framework;
using TimelineUI.Evaluation;
using TimelineUI.Model;
using static TimelineUI.Tests.TestSequences;

namespace TimelineUI.Tests
{
    public class SequenceEvaluatorTests
    {
        sealed class RecordingEvaluator : IClipEvaluator
        {
            public readonly List<(string clipId, TimeTick localTime)> Calls = new List<(string, TimeTick)>();

            public void Evaluate(ClipTrack track, Clip clip, TimeTick localTime) => Calls.Add((clip.Id, localTime));
        }

        [Test]
        public void EvaluatesActiveClipsWithLocalTime()
        {
            var recorder = new RecordingEvaluator();
            new SequenceEvaluator(recorder).Evaluate(OneClip(out _, out var clip), Seconds(2.5));

            Assert.That(recorder.Calls, Is.EqualTo(new[] { (clip.Id, Seconds(1.5)) }));
        }

        [Test]
        public void ClipRangeIsStartInclusiveEndExclusive()
        {
            var sequence = OneClip(out _, out _);
            var recorder = new RecordingEvaluator();
            var evaluator = new SequenceEvaluator(recorder);

            evaluator.Evaluate(sequence, Seconds(1));
            Assert.That(recorder.Calls, Has.Count.EqualTo(1));

            recorder.Calls.Clear();
            evaluator.Evaluate(sequence, Seconds(3));
            Assert.That(recorder.Calls, Is.Empty);
        }

        [Test]
        public void MutedTracksAreSkipped()
        {
            var sequence = OneClip(out var track, out _);
            track.Muted = true;
            var recorder = new RecordingEvaluator();

            new SequenceEvaluator(recorder).Evaluate(sequence, Seconds(2));

            Assert.That(recorder.Calls, Is.Empty);
        }

        [Test]
        public void SeekingGivesTheSameResultRegardlessOfHistory()
        {
            var sequence = OneClip(out _, out _);

            var direct = new RecordingEvaluator();
            new SequenceEvaluator(direct).Evaluate(sequence, Seconds(2));

            var seeked = new RecordingEvaluator();
            var evaluator = new SequenceEvaluator(seeked);
            foreach (var t in new[] { 9.0, 0.0, 2.9, 1.2 }) evaluator.Evaluate(sequence, Seconds(t));
            seeked.Calls.Clear();
            evaluator.Evaluate(sequence, Seconds(2));

            Assert.That(seeked.Calls, Is.EqualTo(direct.Calls));
        }
    }
}
