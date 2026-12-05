using System.Collections.Generic;
using NUnit.Framework;
using TimelineUI.Evaluation;
using TimelineUI.Model;
using static TimelineUI.Tests.TestSequences;

namespace TimelineUI.Tests
{
    public class SequenceEvaluatorTests
    {
        sealed class Recorder : IClipEvaluator, IPropertyApplier
        {
            public readonly List<string> Calls = new List<string>();

            public void Evaluate(ClipTrack track, Clip clip, TimeTick localTime) =>
                Calls.Add($"{clip.Id}@{TimeConversion.ToSeconds(localTime):0.00}");

            public void Apply(PropertyTrack track, float value) => Calls.Add($"{track.Id}={value:0.00}");
        }

        static SequenceEvaluator CreateEvaluator(Recorder recorder) =>
            new SequenceEvaluator()
                .Register(new ClipTrackEvaluator(recorder))
                .Register(new PropertyTrackEvaluator(recorder));

        [Test]
        public void EvaluatesEveryTrackTypeWithAnEvaluator()
        {
            var recorder = new Recorder();
            CreateEvaluator(recorder).Evaluate(Full(), Seconds(1.5));

            Assert.That(recorder.Calls, Is.EqualTo(new[] { "clip@0.50", "property=7.50" }));
        }

        [Test]
        public void ClipRangeIsStartInclusiveEndExclusive()
        {
            var sequence = OneClip(out _, out _);
            var recorder = new Recorder();
            var evaluator = CreateEvaluator(recorder);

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
            var recorder = new Recorder();

            CreateEvaluator(recorder).Evaluate(sequence, Seconds(2));

            Assert.That(recorder.Calls, Is.Empty);
        }

        [Test]
        public void SeekingGivesTheSameResultRegardlessOfHistory()
        {
            var sequence = Full();

            var direct = new Recorder();
            CreateEvaluator(direct).Evaluate(sequence, Seconds(1.2));

            var seeked = new Recorder();
            var evaluator = CreateEvaluator(seeked);
            foreach (var t in new[] { 9.0, 0.0, 2.9, 1.7 }) evaluator.Evaluate(sequence, Seconds(t));
            seeked.Calls.Clear();
            evaluator.Evaluate(sequence, Seconds(1.2));

            Assert.That(seeked.Calls, Is.EqualTo(direct.Calls));
        }
    }

    public class PropertyTrackTests
    {
        [Test]
        public void SamplesLinearlyAndHoldsOutsideTheKeys()
        {
            var track = new PropertyTrack { DefaultValue = 5 };
            Assert.That(track.Sample(Seconds(1)), Is.EqualTo(5f), "no keys: default value");

            track.Keys.Add(new Keyframe { Time = Seconds(3), Value = 30 });
            track.Keys.Add(new Keyframe { Time = Seconds(1), Value = 10 });

            Assert.That(track.Sample(Seconds(0)), Is.EqualTo(10f));
            Assert.That(track.Sample(Seconds(2)), Is.EqualTo(20f).Within(1e-4f));
            Assert.That(track.Sample(Seconds(5)), Is.EqualTo(30f));
        }

        [Test]
        public void ConstantKeysHoldUntilTheNextKey()
        {
            var track = new PropertyTrack();
            track.Keys.Add(new Keyframe { Time = Seconds(0), Value = 1, Interpolation = KeyInterpolation.Constant });
            track.Keys.Add(new Keyframe { Time = Seconds(2), Value = 3 });

            Assert.That(track.Sample(Seconds(1.99)), Is.EqualTo(1f));
            Assert.That(track.Sample(Seconds(2)), Is.EqualTo(3f));
        }
    }
}
