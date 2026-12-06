using System;
using System.Collections.Generic;
using NUnit.Framework;
using TimelineUI.Editing;
using TimelineUI.Model;
using TimelineUI.Playback;
using static TimelineUI.Tests.TestSequences;

namespace TimelineUI.Tests
{
    /// <summary>Scene state the tests change: a stand-in for a Transform.</summary>
    public sealed class Box
    {
        public float X = 5;
        public float Y = 7;
        public readonly List<string> Restored = new List<string>();
    }

    public class LiftClip : Clip
    {
    }

    /// <summary>Raises the box's Y while the clip is active, recording it first.</summary>
    public sealed class LiftBehaviour : ClipBehaviour<LiftClip>
    {
        protected override void Evaluate(ClipContext context)
        {
            var box = context.GetBinding<Box>();
            context.State.Record(box, "Y", b => b.Y, (b, v) => b.Y = v);
            box.Y = 100 + (float)context.NormalizedTime;
        }
    }

    public class StateRecorderTests
    {
        /// <summary>Writes "X" tracks to Box.X, recording it first.</summary>
        sealed class BoxApplier : IPropertyApplier
        {
            public void Apply(PropertyContext context)
            {
                var box = context.GetBinding<Box>();
                context.State.Record(box, "X", b => b.X, (b, v) => b.X = v);
                box.X = context.Value;
            }
        }

        Box box;
        BindingTable bindings;
        Sequence sequence;
        SequenceEvaluator evaluator;

        [SetUp]
        public void SetUp()
        {
            box = new Box();
            bindings = new BindingTable();
            bindings.Set("box", box);
            sequence = new Sequence { Duration = Seconds(10) };
            var registry = new ClipBehaviourRegistry();
            registry.Register<LiftClip, LiftBehaviour>();
            evaluator = new SequenceEvaluator(registry, bindings, new BoxApplier());
        }

        PropertyTrack AddRamp(string id, float valueAt10s)
        {
            var track = new PropertyTrack(id) { BindingId = "box" };
            track.Keys.Add(new Keyframe { Time = Seconds(0), Value = 0 });
            track.Keys.Add(new Keyframe { Time = Seconds(10), Value = valueAt10s });
            sequence.Tracks.Add(track);
            return track;
        }

        [Test]
        public void ResetPutsBackWhatTheTimelineChanged()
        {
            AddRamp("x", 10);

            evaluator.Evaluate(sequence, Seconds(3));
            evaluator.Evaluate(sequence, Seconds(4));
            Assert.That(box.X, Is.EqualTo(4).Within(1e-4));

            evaluator.Reset();
            Assert.That(box.X, Is.EqualTo(5), "the value before the first change, not the one before the last");
            Assert.That(evaluator.RecordedStateCount, Is.Zero);
        }

        [Test]
        public void MutingOrRemovingTheTrackPutsTheValueBack()
        {
            var track = AddRamp("x", 10);
            evaluator.Evaluate(sequence, Seconds(3));

            track.Muted = true;
            evaluator.Evaluate(sequence, Seconds(3));
            Assert.That(box.X, Is.EqualTo(5));

            track.Muted = false;
            evaluator.Evaluate(sequence, Seconds(3));
            Assert.That(box.X, Is.EqualTo(3).Within(1e-4));

            sequence.Tracks.Remove(track);
            evaluator.Evaluate(sequence, Seconds(3));
            Assert.That(box.X, Is.EqualTo(5));
        }

        [Test]
        public void StateSharedByTwoTracksComesBackWhenTheLastOneGoes()
        {
            var first = AddRamp("first", 10);
            var second = AddRamp("second", 20);
            evaluator.Evaluate(sequence, Seconds(3));
            Assert.That(box.X, Is.EqualTo(6).Within(1e-4), "the later track wins");

            first.Muted = true;
            evaluator.Evaluate(sequence, Seconds(3));
            Assert.That(box.X, Is.EqualTo(6).Within(1e-4), "still driven by the second track");

            second.Muted = true;
            evaluator.Evaluate(sequence, Seconds(3));
            Assert.That(box.X, Is.EqualTo(5));
        }

        [Test]
        public void ClipStateComesBackWhenTheClipIsRemovedButNotWhenItEnds()
        {
            var track = new ClipTrack("clips") { BindingId = "box" };
            var clip = new LiftClip { Start = Seconds(1), Length = Seconds(2) };
            track.Clips.Add(clip);
            sequence.Tracks.Add(track);

            evaluator.Evaluate(sequence, Seconds(2));
            Assert.That(box.Y, Is.EqualTo(100.5f).Within(1e-4));

            evaluator.Evaluate(sequence, Seconds(5));
            Assert.That(box.Y, Is.EqualTo(100.5f).Within(1e-4), "ending a clip is undone by its OnExit, not by the recorder");

            new TimelineController(sequence).Execute(new DeleteItems(new[] { clip.Id }));
            evaluator.Evaluate(sequence, Seconds(5));
            Assert.That(box.Y, Is.EqualTo(7));
        }

        [Test]
        public void NothingIsRecordedWhenRecordStateIsOff()
        {
            AddRamp("x", 10);
            evaluator.RecordState = false;

            evaluator.Evaluate(sequence, Seconds(3));
            evaluator.Reset();

            Assert.That(box.X, Is.EqualTo(3).Within(1e-4));
            Assert.That(evaluator.RecordedStateCount, Is.Zero);
        }

        sealed class OrderApplier : IPropertyApplier
        {
            public void Apply(PropertyContext context)
            {
                var box = context.GetBinding<Box>();
                context.State.Record(box, "a", b => "a", (b, v) => b.Restored.Add(v));
                context.State.Record(box, "bad", b => "bad", (b, v) => throw new InvalidOperationException(v));
                context.State.Record(box, "b", b => "b", (b, v) => b.Restored.Add(v));
            }
        }

        [Test]
        public void RestoresInReverseOrderAndReportsErrors()
        {
            AddRamp("x", 10);
            var errors = new List<Exception>();
            var ordered = new SequenceEvaluator(null, bindings, new OrderApplier()) { ExceptionHandler = errors.Add };

            ordered.Evaluate(sequence, Seconds(3));
            ordered.Evaluate(sequence, Seconds(4));
            ordered.Reset();

            Assert.That(box.Restored, Is.EqualTo(new[] { "b", "a" }));
            Assert.That(errors, Has.Count.EqualTo(1));
        }
    }
}
