using System;
using TimelineUI.Model;

namespace TimelineUI.View
{
    /// <summary>
    /// How the view shows one track type. Register one in a <see cref="TrackLaneRegistry"/> to display
    /// a new track type without changing the UI core.
    /// </summary>
    public abstract class TrackLaneFactory
    {
        public abstract Type TrackType { get; }

        public virtual string DisplayName => TrackType.Name;

        public abstract TrackLane CreateLane(TimelineView view, Track track);
    }

    public abstract class TrackLaneFactory<TTrack> : TrackLaneFactory where TTrack : Track
    {
        public sealed override Type TrackType => typeof(TTrack);

        public sealed override TrackLane CreateLane(TimelineView view, Track track) => CreateLane(view, (TTrack)track);

        protected abstract TrackLane CreateLane(TimelineView view, TTrack track);
    }

    /// <summary>
    /// Marks a <see cref="TrackLaneFactory"/> for <see cref="TrackLaneRegistry.RegisterFromAttributes"/>.
    /// The class needs a public parameterless constructor.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class TrackLaneFactoryAttribute : Attribute
    {
    }
}
