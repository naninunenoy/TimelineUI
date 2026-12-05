using System;
using Newtonsoft.Json.Linq;
using TimelineUI.Model;
using TimelineUI.View;

namespace TimelineUI.Tracks
{
    /// <summary>
    /// Everything the library needs to know about one track type: its name in JSON, how its items are saved,
    /// and how its lane is drawn. Register one in a <see cref="TrackRegistry"/> to add a track type
    /// without changing the UI core.
    /// </summary>
    public abstract class TrackDefinition
    {
        /// <summary>The stable name written to JSON. Never change it once files exist.</summary>
        public abstract string TypeName { get; }

        public abstract Type TrackType { get; }

        public virtual string DisplayName => TypeName;

        /// <summary>Creates an empty track. Used when loading and when adding a track.</summary>
        public abstract Track CreateTrack(string id);

        /// <summary>Writes the type-specific fields and items. Common track fields are written by the serializer.</summary>
        public abstract void Write(Track track, JObject json);

        /// <summary>Reads what <see cref="Write"/> wrote into a track made by <see cref="CreateTrack"/>.</summary>
        public abstract void Read(Track track, JObject json);

        public abstract TrackLane CreateLane(TimelineView view, Track track);
    }

    public abstract class TrackDefinition<TTrack> : TrackDefinition where TTrack : Track
    {
        public sealed override Type TrackType => typeof(TTrack);

        public sealed override Track CreateTrack(string id) => Create(id);

        public sealed override void Write(Track track, JObject json) => Write((TTrack)track, json);

        public sealed override void Read(Track track, JObject json) => Read((TTrack)track, json);

        public sealed override TrackLane CreateLane(TimelineView view, Track track) => CreateLane(view, (TTrack)track);

        protected abstract TTrack Create(string id);

        protected abstract void Write(TTrack track, JObject json);

        protected abstract void Read(TTrack track, JObject json);

        protected abstract TrackLane CreateLane(TimelineView view, TTrack track);
    }

    /// <summary>
    /// Marks a <see cref="TrackDefinition"/> for <see cref="TrackRegistry.RegisterFromAttributes"/>.
    /// The class needs a public parameterless constructor.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class TrackDefinitionAttribute : Attribute
    {
    }
}
