using System.Linq;
using NUnit.Framework;
using TimelineUI.Editing;
using TimelineUI.Model;
using static TimelineUI.Tests.TestSequences;

namespace TimelineUI.Tests
{
    public class EditingTests
    {
        static string[] Ids(Track track) => track.Items.Select(i => i.Id).ToArray();

        [Test]
        public void MovesKeysAndMarkersLikeClips()
        {
            var sequence = Full();
            var controller = new TimelineController(sequence);

            controller.Execute(new MoveItems(new[] { "key1", "markerA" }, Seconds(1)));

            Assert.That(sequence.FindTrack("property").FindItem("key1").Time, Is.EqualTo(Seconds(3)));
            Assert.That(sequence.FindTrack("markers").FindItem("markerA").Time, Is.EqualTo(Seconds(1.5)));
        }

        [Test]
        public void DeleteAndUndoRestoresTheOriginalOrder()
        {
            var sequence = Full();
            var markers = sequence.FindTrack("markers");
            markers.InsertItem(2, new Marker("markerC") { Time = Seconds(3) });
            var before = Ids(markers);
            var controller = new TimelineController(sequence);

            controller.Execute(new DeleteItems(new[] { "markerA", "markerC", "clip" }));
            Assert.That(Ids(markers), Is.EqualTo(new[] { "markerB" }));
            Assert.That(sequence.FindTrack("track").Items, Is.Empty);

            controller.Undo();
            Assert.That(Ids(markers), Is.EqualTo(before));
            Assert.That(Ids(sequence.FindTrack("track")), Is.EqualTo(new[] { "clip" }));
        }

        [Test]
        public void DeleteSkipsLockedTracks()
        {
            var sequence = Full();
            sequence.FindTrack("markers").Locked = true;
            var controller = new TimelineController(sequence);

            controller.Execute(new DeleteItems(new[] { "markerA" }));

            Assert.That(controller.CanUndo, Is.False);
            Assert.That(sequence.FindTrack("markers").Items, Has.Count.EqualTo(2));
        }

        [Test]
        public void AddKeyAndMarkerUseTheIdOfTheOperation()
        {
            var sequence = Full();
            var controller = new TimelineController(sequence);
            var addKey = new AddKey("property", Seconds(4), 2.5f);
            var addMarker = new AddMarker("markers", Seconds(4), eventName: "C");

            controller.Execute(addKey);
            controller.Execute(addMarker);

            Assert.That(sequence.TryFindItem(addKey.NewId, out _, out Keyframe key), Is.True);
            Assert.That(key.Value, Is.EqualTo(2.5f));
            Assert.That(sequence.TryFindItem(addMarker.NewId, out _, out Marker marker), Is.True);
            Assert.That(marker.EventName, Is.EqualTo("C"));

            controller.Undo();
            controller.Undo();
            Assert.That(sequence.TryFindItem(addKey.NewId, out _, out TrackItem _), Is.False);

            controller.Redo();
            Assert.That(sequence.TryFindItem(addKey.NewId, out _, out TrackItem _), Is.True);
        }

        [Test]
        public void AddToTheWrongTrackTypeDoesNothing()
        {
            var controller = new TimelineController(Full());

            controller.Execute(new AddKey("markers", Seconds(1), 0));

            Assert.That(controller.CanUndo, Is.False);
        }

        [Test]
        public void PasteKeepsRelativeTimesAndGivesNewIds()
        {
            var sequence = Full();
            var controller = new TimelineController(sequence);
            var clipboard = ClipboardContent.Copy(sequence, new[] { "markerB", "markerA" });
            var paste = new PasteItems(clipboard, Seconds(5));

            controller.Execute(paste);

            var markers = sequence.FindTrack("markers");
            Assert.That(markers.Items, Has.Count.EqualTo(4));
            var pasted = paste.NewIds.Select(id => markers.FindItem(id)).ToArray();
            Assert.That(pasted.Select(m => m.Time), Is.EquivalentTo(new[] { Seconds(5), Seconds(6) }));
            Assert.That(pasted.Select(m => m.Id), Has.None.EqualTo("markerA").And.None.EqualTo("markerB"));

            controller.Undo();
            Assert.That(markers.Items, Has.Count.EqualTo(2));
        }

        [Test]
        public void ClipboardHoldsDetachedCopies()
        {
            var sequence = Full();
            var clipboard = ClipboardContent.Copy(sequence, new[] { "markerA" });

            ((Marker)sequence.FindTrack("markers").FindItem("markerA")).EventName = "changed";

            Assert.That(((Marker)clipboard.Entries[0].Item).EventName, Is.EqualTo("A"));
            Assert.That(clipboard.Origin, Is.EqualTo(Seconds(0.5)));
        }
    }
}
