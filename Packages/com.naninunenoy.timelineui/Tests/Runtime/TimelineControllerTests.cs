using System.Collections.Generic;
using NUnit.Framework;
using TimelineUI.Editing;
using TimelineUI.Model;
using static TimelineUI.Tests.TestSequences;

namespace TimelineUI.Tests
{
    public class TimelineControllerTests
    {
        static MoveItems Move(string id, double seconds) => new MoveItems(new[] { id }, Seconds(seconds));

        [Test]
        public void DragPreviewsWithoutPushingHistory()
        {
            var controller = new TimelineController(OneClip(out _, out var clip));

            controller.BeginEdit(Move(clip.Id, 0));
            controller.UpdateEdit(Move(clip.Id, 0.5));
            controller.UpdateEdit(Move(clip.Id, 1));

            Assert.That(clip.Start, Is.EqualTo(Seconds(2)));
            Assert.That(controller.IsEditing, Is.True);
            Assert.That(controller.CanUndo, Is.False);
        }

        [Test]
        public void CommitPushesOneCommandThatUndoesAndRedoes()
        {
            var controller = new TimelineController(OneClip(out _, out var clip));

            controller.BeginEdit(Move(clip.Id, 0));
            controller.UpdateEdit(Move(clip.Id, 0.5));
            controller.UpdateEdit(Move(clip.Id, 1.5));
            controller.CommitEdit(Move(clip.Id, 2));

            Assert.That(clip.Start, Is.EqualTo(Seconds(3)));
            Assert.That(controller.IsEditing, Is.False);

            controller.Undo();
            Assert.That(clip.Start, Is.EqualTo(Seconds(1)));
            Assert.That(controller.CanUndo, Is.False, "the whole drag is one undo step");
            Assert.That(controller.CanRedo, Is.True);

            controller.Redo();
            Assert.That(clip.Start, Is.EqualTo(Seconds(3)));
        }

        [Test]
        public void CancelRestoresTheStateBeforeBegin()
        {
            var controller = new TimelineController(OneClip(out _, out var clip));

            controller.BeginEdit(Move(clip.Id, 0));
            controller.UpdateEdit(Move(clip.Id, 2));
            controller.CancelEdit();

            Assert.That(clip.Start, Is.EqualTo(Seconds(1)));
            Assert.That(controller.IsEditing, Is.False);
            Assert.That(controller.CanUndo, Is.False);
        }

        [Test]
        public void CommitWithoutMovementPushesNothing()
        {
            var controller = new TimelineController(OneClip(out _, out var clip));

            controller.BeginEdit(Move(clip.Id, 0));
            controller.CommitEdit(Move(clip.Id, 0));

            Assert.That(controller.CanUndo, Is.False);
        }

        [Test]
        public void MoveIsClampedAtZero()
        {
            var controller = new TimelineController(OneClip(out _, out var clip));

            controller.Execute(Move(clip.Id, -5));

            Assert.That(clip.Start, Is.EqualTo(TimeTick.Zero));
        }

        [Test]
        public void ClipsOnLockedTracksDoNotMove()
        {
            var controller = new TimelineController(OneClip(out var track, out var clip));
            track.Locked = true;

            controller.Execute(Move(clip.Id, 1));

            Assert.That(clip.Start, Is.EqualTo(Seconds(1)));
            Assert.That(controller.CanUndo, Is.False);
        }

        [Test]
        public void NewEditClearsRedo()
        {
            var controller = new TimelineController(OneClip(out _, out var clip));
            controller.Execute(Move(clip.Id, 1));
            controller.Undo();

            controller.Execute(Move(clip.Id, 2));

            Assert.That(controller.CanRedo, Is.False);
        }

        [Test]
        public void EveryChangeIsReportedWithTheClipId()
        {
            var controller = new TimelineController(OneClip(out _, out var clip));
            var changes = new List<ModelChange>();
            controller.Changed += changes.Add;

            controller.BeginEdit(Move(clip.Id, 0));
            controller.UpdateEdit(Move(clip.Id, 1));
            controller.CommitEdit(Move(clip.Id, 1));
            controller.Undo();
            controller.Redo();

            Assert.That(changes, Is.Not.Empty);
            foreach (var change in changes)
            {
                Assert.That(change.ModifiedIds, Is.EqualTo(new[] { clip.Id }));
            }
        }

        [Test]
        public void LoadReplacesTheModelAndClearsHistory()
        {
            var controller = new TimelineController(OneClip(out _, out var clip));
            controller.Execute(Move(clip.Id, 1));
            var changes = new List<ModelChange>();
            controller.Changed += changes.Add;

            var next = OneClip(out _, out _);
            controller.Load(next);

            Assert.That(controller.Current, Is.SameAs(next));
            Assert.That(controller.CanUndo, Is.False);
            Assert.That(changes, Has.Count.EqualTo(1));
            Assert.That(changes[0].IsReset, Is.True);
        }
    }
}
