using System;
using NUnit.Framework;
using TimelineUI.Model;
using TimelineUI.View;

namespace TimelineUI.Tests
{
    public sealed class NoteItem : TrackItem
    {
        public string Text { get; set; }
    }

    public sealed class NoteTrack : Track<NoteItem>
    {
        public NoteTrack(string id = null) : base(id)
        {
        }
    }

    [TrackLaneFactory]
    public sealed class NoteTrackLaneFactory : TrackLaneFactory<NoteTrack>
    {
        protected override TrackLane CreateLane(TimelineView view, NoteTrack track) => throw new NotSupportedException();
    }

    public class TrackLaneRegistryTests
    {
        [Test]
        public void DefaultRegistryShowsTheBuiltInTracks()
        {
            var registry = TrackLaneRegistry.CreateDefault();
            Assert.That(registry.TryGet(typeof(ClipTrack), out _), Is.True);
            Assert.That(registry.TryGet(typeof(PropertyTrack), out _), Is.True);
            Assert.That(registry.TryGet(typeof(MarkerTrack), out _), Is.True);
        }

        [Test]
        public void FindsFactoriesByAttribute()
        {
            var registry = TrackLaneRegistry.CreateDefault();

            var added = registry.RegisterFromAttributes(new[] { typeof(NoteTrackLaneFactory).Assembly, typeof(TrackLaneRegistry).Assembly });

            Assert.That(added, Is.EqualTo(1), "built-in factories are already registered");
            Assert.That(registry.TryGet(typeof(NoteTrack), out var factory), Is.True);
            Assert.That(factory.DisplayName, Is.EqualTo(nameof(NoteTrack)));
        }
    }
}
