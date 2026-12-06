using System;
using System.Linq;
using NUnit.Framework;
using TimelineUI.Editing;
using TimelineUI.Model;
using static TimelineUI.Tests.TestSequences;

namespace TimelineUI.Tests
{
    public class FieldClip : Clip
    {
        public float Speed = 1;
        public string Caption;
        public KeyInterpolation Mode;
        public float fadeInTime;
        public readonly int Fixed = 3;
        public const int Constant = 4;
        [HideInItemInspector] public int Hidden;
        [NonSerialized] public int Transient;
        public int Count { get; set; }
        public int ReadOnly => 1;
        public int this[int index] { get => index; set { } }
    }

    public class ItemFieldTests
    {
        static string[] Names(Type type) => ItemField.Of(type).Select(f => f.Name).ToArray();

        [Test]
        public void ListsEditableMembersBaseFirstFieldsThenProperties()
        {
            Assert.That(Names(typeof(FieldClip)), Is.EqualTo(new[] { "Name", "Speed", "Caption", "Mode", "fadeInTime", "Count" }));
            Assert.That(Names(typeof(Marker)), Is.EqualTo(new[] { "EventName" }));
            Assert.That(Names(typeof(Keyframe)), Is.EqualTo(new[] { "Value", "Interpolation" }));
        }

        [Test]
        public void MakesDisplayNames()
        {
            var names = ItemField.Of(typeof(FieldClip)).ToDictionary(f => f.Name, f => f.DisplayName);
            Assert.That(names["fadeInTime"], Is.EqualTo("Fade In Time"));
            Assert.That(names["Speed"], Is.EqualTo("Speed"));
            Assert.That(ItemField.Of(typeof(Marker))[0].DisplayName, Is.EqualTo("Event Name"));
        }

        [Test]
        public void ChecksTheValueType()
        {
            var speed = ItemField.Find(typeof(FieldClip), "Speed");
            Assert.That(speed.Accepts(2f), Is.True);
            Assert.That(speed.Accepts(2.0), Is.False);
            Assert.That(speed.Accepts(null), Is.False);
            Assert.That(ItemField.Find(typeof(FieldClip), "Caption").Accepts(null), Is.True);
            Assert.That(() => speed.SetValue(new FieldClip(), "fast"), Throws.ArgumentException);
        }

        static (Sequence sequence, ClipTrack track, FieldClip clip) OneFieldClip()
        {
            var sequence = new Sequence { Duration = Seconds(10) };
            var track = new ClipTrack("track");
            var clip = new FieldClip { Start = Seconds(1), Length = Seconds(1) };
            track.Clips.Add(clip);
            sequence.Tracks.Add(track);
            return (sequence, track, clip);
        }

        [Test]
        public void SetsAFieldWithUndoAndRedo()
        {
            var (sequence, _, clip) = OneFieldClip();
            var controller = new TimelineController(sequence);
            ModelChange change = null;
            controller.Changed += c => change = c;

            controller.Execute(new SetItemField(clip.Id, "Speed", 2.5f));
            Assert.That(clip.Speed, Is.EqualTo(2.5f));
            Assert.That(change.ModifiedIds, Is.EqualTo(new[] { clip.Id }));

            controller.Execute(new SetItemField(clip.Id, "Mode", KeyInterpolation.Constant));
            controller.Undo();
            controller.Undo();
            Assert.That(clip.Speed, Is.EqualTo(1f));
            Assert.That(clip.Mode, Is.EqualTo(KeyInterpolation.Linear));

            controller.Redo();
            Assert.That(clip.Speed, Is.EqualTo(2.5f));
        }

        [Test]
        public void ADragIsOneUndoStep()
        {
            var (sequence, _, clip) = OneFieldClip();
            var controller = new TimelineController(sequence);

            controller.BeginEdit(new SetItemField(clip.Id, "Speed", 2f));
            controller.UpdateEdit(new SetItemField(clip.Id, "Speed", 3f));
            Assert.That(clip.Speed, Is.EqualTo(3f), "previewed");
            controller.CommitEdit(new SetItemField(clip.Id, "Speed", 4f));
            Assert.That(clip.Speed, Is.EqualTo(4f));

            controller.Undo();
            Assert.That(clip.Speed, Is.EqualTo(1f));
            Assert.That(controller.CanUndo, Is.False);
        }

        [Test]
        public void CancelingADragPutsTheValueBack()
        {
            var (sequence, _, clip) = OneFieldClip();
            var controller = new TimelineController(sequence);

            controller.BeginEdit(new SetItemField(clip.Id, "Speed", 2f));
            controller.CancelEdit();

            Assert.That(clip.Speed, Is.EqualTo(1f));
            Assert.That(controller.CanUndo, Is.False);
        }

        [Test]
        public void IgnoresUnchangedValuesAndLockedTracks()
        {
            var (sequence, track, clip) = OneFieldClip();
            var controller = new TimelineController(sequence);

            controller.Execute(new SetItemField(clip.Id, "Speed", 1f));
            Assert.That(controller.CanUndo, Is.False, "same value");

            track.Locked = true;
            controller.Execute(new SetItemField(clip.Id, "Speed", 5f));
            Assert.That(clip.Speed, Is.EqualTo(1f));
        }

        [Test]
        public void RejectsUnknownFieldsAndWrongTypes()
        {
            var (sequence, _, clip) = OneFieldClip();
            var controller = new TimelineController(sequence);

            Assert.That(() => controller.Execute(new SetItemField(clip.Id, "Hidden", 1)), Throws.ArgumentException);
            Assert.That(() => controller.Execute(new SetItemField(clip.Id, "Speed", "fast")), Throws.ArgumentException);
        }
    }
}
