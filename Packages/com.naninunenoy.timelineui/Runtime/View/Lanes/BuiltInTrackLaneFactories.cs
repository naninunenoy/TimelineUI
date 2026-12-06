using TimelineUI.Model;
using UnityEngine.Scripting;

namespace TimelineUI.View
{
    [TrackLaneFactory, Preserve]
    public sealed class ClipTrackLaneFactory : TrackLaneFactory<ClipTrack>
    {
        public override string DisplayName => "Clip Track";

        protected override TrackLane CreateLane(TimelineView view, ClipTrack track) => new ClipTrackLane(view, track);
    }

    [TrackLaneFactory, Preserve]
    public sealed class PropertyTrackLaneFactory : TrackLaneFactory<PropertyTrack>
    {
        public override string DisplayName => "Property Track";

        protected override TrackLane CreateLane(TimelineView view, PropertyTrack track) => new PropertyTrackLane(view, track);
    }

    [TrackLaneFactory, Preserve]
    public sealed class MarkerTrackLaneFactory : TrackLaneFactory<MarkerTrack>
    {
        public override string DisplayName => "Marker Track";

        protected override TrackLane CreateLane(TimelineView view, MarkerTrack track) => new MarkerTrackLane(view, track);
    }
}
