using System;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using TimelineUI.Model;
using TimelineUI.Serialization;
using TimelineUI.Tracks;
using TimelineUI.View;

namespace TimelineUI.Tests
{
    public sealed class NoteItem : ITrackItem
    {
        public string Id { get; }
        public TimeTick Time { get; set; }
        public TimeTick Duration => TimeTick.Zero;
        public string Text { get; set; }

        public NoteItem(string id = null) => Id = id ?? TimelineId.New();

        public ITrackItem Clone(string newId) => new NoteItem(newId) { Time = Time, Text = Text };
    }

    public sealed class NoteTrack : Track<NoteItem>
    {
        public NoteTrack(string id = null) : base(id)
        {
        }

        public System.Collections.Generic.List<NoteItem> Notes => ItemList;
    }

    [TrackDefinition]
    public sealed class NoteTrackDefinition : TrackDefinition<NoteTrack>
    {
        public override string TypeName => "test.note";

        protected override NoteTrack Create(string id) => new NoteTrack(id);

        protected override void Write(NoteTrack track, JObject json)
        {
            var notes = new JArray();
            foreach (var note in track.Notes) notes.Add(new JObject { ["id"] = note.Id, ["time"] = note.Time.Value, ["text"] = note.Text });
            json["notes"] = notes;
        }

        protected override void Read(NoteTrack track, JObject json)
        {
            foreach (var item in JsonFields.Objects(json, "notes"))
            {
                track.Notes.Add(new NoteItem(JsonFields.String(item, "id")) { Time = JsonFields.Time(item, "time"), Text = JsonFields.String(item, "text") });
            }
        }

        protected override TrackLane CreateLane(TimelineView view, NoteTrack track) => throw new NotSupportedException();
    }

    public class TrackRegistryTests
    {
        [Test]
        public void FindsDefinitionsByAttribute()
        {
            var registry = TrackRegistry.CreateDefault();

            var added = registry.RegisterFromAttributes(new[] { typeof(NoteTrackDefinition).Assembly, typeof(TrackRegistry).Assembly });

            Assert.That(added, Is.EqualTo(1), "built-in definitions are already registered");
            Assert.That(registry.TryGet("test.note", out var definition), Is.True);
            Assert.That(definition.TrackType, Is.EqualTo(typeof(NoteTrack)));
        }

        [Test]
        public void RegisteredTypesRoundTripThroughJson()
        {
            var registry = TrackRegistry.CreateDefault();
            registry.Register(new NoteTrackDefinition());
            var sequence = new Sequence();
            var track = new NoteTrack { Name = "Notes" };
            track.Notes.Add(new NoteItem("n1") { Time = TimeConversion.FromSeconds(1), Text = "hello" });
            sequence.Tracks.Add(track);
            var serializer = new SequenceSerializer(registry);

            var loaded = serializer.Deserialize(serializer.Serialize(sequence));

            var note = ((NoteTrack)loaded.Tracks[0]).Notes[0];
            Assert.That(note.Text, Is.EqualTo("hello"));
            Assert.That(note.Time, Is.EqualTo(TimeConversion.FromSeconds(1)));
        }

        [Test]
        public void RejectsATypeNameUsedByAnotherTrackType()
        {
            var registry = TrackRegistry.CreateDefault();
            Assert.Throws<ArgumentException>(() => registry.Register(new ClashingDefinition()));
        }

        sealed class ClashingDefinition : TrackDefinition<NoteTrack>
        {
            public override string TypeName => "clip";
            protected override NoteTrack Create(string id) => new NoteTrack(id);
            protected override void Write(NoteTrack track, JObject json) { }
            protected override void Read(NoteTrack track, JObject json) { }
            protected override TrackLane CreateLane(TimelineView view, NoteTrack track) => null;
        }
    }
}
