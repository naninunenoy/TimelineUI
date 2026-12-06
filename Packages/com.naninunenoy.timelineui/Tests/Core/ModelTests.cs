using System.Collections.Generic;
using NUnit.Framework;
using TimelineUI.Editing;
using TimelineUI.Model;
using static TimelineUI.Tests.TestSequences;

namespace TimelineUI.Tests
{
    /// <summary>A user-defined clip type with its own data.</summary>
    public class ColorClip : Clip
    {
        public float Hue { get; set; }
        public List<string> Tags { get; set; } = new List<string>();

        protected override void OnCloned() => Tags = new List<string>(Tags);
    }

    public class ModelTests
    {
        [Test]
        public void PropertyTrackSamplesLinearlyAndHoldsOutsideTheKeys()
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

        [Test]
        public void CloneCopiesUserFieldsWithANewId()
        {
            var original = new ColorClip { Name = "c", Start = Seconds(1), Length = Seconds(2), Hue = 0.5f };
            original.Tags.Add("a");

            var copy = (ColorClip)original.Clone();
            copy.Tags.Add("b");

            Assert.That(copy.Id, Is.Not.EqualTo(original.Id));
            Assert.That(copy.Hue, Is.EqualTo(0.5f));
            Assert.That(copy.Start, Is.EqualTo(Seconds(1)));
            Assert.That(original.Tags, Is.EqualTo(new[] { "a" }), "OnCloned deep-copies the list");
        }

        [Test]
        public void AddClipCreatesTheRequestedType()
        {
            var sequence = Full();
            var controller = new TimelineController(sequence);
            var add = new AddClip("track", Seconds(5), Seconds(1), typeof(ColorClip));

            controller.Execute(add);

            Assert.That(sequence.TryFindItem(add.NewId, out _, out ColorClip clip), Is.True);
            Assert.That(clip.Start, Is.EqualTo(Seconds(5)));
        }

        [Test]
        public void DefaultClipTypeMustBeACreatableClip()
        {
            var track = new ClipTrack();
            Assert.Throws<System.ArgumentException>(() => track.DefaultClipType = typeof(Marker));
            Assert.Throws<System.ArgumentException>(() => new AddClip("t", TimeTick.Zero, TimeTick.Zero, typeof(string)));
            track.DefaultClipType = typeof(ColorClip);
            Assert.That(track.DefaultClipType, Is.EqualTo(typeof(ColorClip)));
        }

        [Test]
        public void ClipTracksAcceptClipSubclasses()
        {
            var track = new ClipTrack();
            Assert.That(track.Accepts(new ColorClip()), Is.True);
            Assert.That(track.Accepts(new Marker()), Is.False);
        }
    }
}
