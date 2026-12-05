using System;
using Newtonsoft.Json.Linq;
using TimelineUI.Model;
using TimelineUI.Serialization;
using TimelineUI.View;
using UnityEngine.Scripting;

namespace TimelineUI.Tracks
{
    [TrackDefinition, Preserve]
    public sealed class ClipTrackDefinition : TrackDefinition<ClipTrack>
    {
        public override string TypeName => "clip";
        public override string DisplayName => "Clip Track";

        protected override ClipTrack Create(string id) => new ClipTrack(id);

        protected override void Write(ClipTrack track, JObject json)
        {
            var clips = new JArray();
            foreach (var clip in track.Clips)
            {
                clips.Add(new JObject
                {
                    ["id"] = clip.Id,
                    ["name"] = clip.Name,
                    ["start"] = clip.Start.Value,
                    ["length"] = clip.Length.Value,
                    ["payload"] = clip.PayloadJson,
                });
            }
            json["clips"] = clips;
        }

        protected override void Read(ClipTrack track, JObject json)
        {
            foreach (var item in JsonFields.Objects(json, "clips"))
            {
                track.Clips.Add(new Clip(JsonFields.String(item, "id"))
                {
                    Name = JsonFields.String(item, "name"),
                    Start = JsonFields.Time(item, "start"),
                    Length = JsonFields.Time(item, "length"),
                    PayloadJson = JsonFields.String(item, "payload"),
                });
            }
        }

        protected override TrackLane CreateLane(TimelineView view, ClipTrack track) => new ClipTrackLane(view, track);
    }

    [TrackDefinition, Preserve]
    public sealed class PropertyTrackDefinition : TrackDefinition<PropertyTrack>
    {
        public override string TypeName => "property";
        public override string DisplayName => "Property Track";

        protected override PropertyTrack Create(string id) => new PropertyTrack(id);

        protected override void Write(PropertyTrack track, JObject json)
        {
            json["propertyPath"] = track.PropertyPath;
            json["defaultValue"] = track.DefaultValue;
            var keys = new JArray();
            foreach (var key in track.Keys)
            {
                keys.Add(new JObject
                {
                    ["id"] = key.Id,
                    ["time"] = key.Time.Value,
                    ["value"] = key.Value,
                    ["interpolation"] = key.Interpolation == KeyInterpolation.Constant ? "constant" : "linear",
                });
            }
            json["keys"] = keys;
        }

        protected override void Read(PropertyTrack track, JObject json)
        {
            track.PropertyPath = JsonFields.String(json, "propertyPath");
            track.DefaultValue = JsonFields.Float(json, "defaultValue");
            foreach (var item in JsonFields.Objects(json, "keys"))
            {
                var interpolation = JsonFields.String(item, "interpolation");
                track.Keys.Add(new Keyframe(JsonFields.String(item, "id"))
                {
                    Time = JsonFields.Time(item, "time"),
                    Value = JsonFields.Float(item, "value"),
                    Interpolation = string.Equals(interpolation, "constant", StringComparison.Ordinal)
                        ? KeyInterpolation.Constant
                        : KeyInterpolation.Linear,
                });
            }
        }

        protected override TrackLane CreateLane(TimelineView view, PropertyTrack track) => new PropertyTrackLane(view, track);
    }

    [TrackDefinition, Preserve]
    public sealed class MarkerTrackDefinition : TrackDefinition<MarkerTrack>
    {
        public override string TypeName => "marker";
        public override string DisplayName => "Marker Track";

        protected override MarkerTrack Create(string id) => new MarkerTrack(id);

        protected override void Write(MarkerTrack track, JObject json)
        {
            var markers = new JArray();
            foreach (var marker in track.Markers)
            {
                markers.Add(new JObject
                {
                    ["id"] = marker.Id,
                    ["time"] = marker.Time.Value,
                    ["eventName"] = marker.EventName,
                    ["payload"] = marker.PayloadJson,
                });
            }
            json["markers"] = markers;
        }

        protected override void Read(MarkerTrack track, JObject json)
        {
            foreach (var item in JsonFields.Objects(json, "markers"))
            {
                track.Markers.Add(new Marker(JsonFields.String(item, "id"))
                {
                    Time = JsonFields.Time(item, "time"),
                    EventName = JsonFields.String(item, "eventName"),
                    PayloadJson = JsonFields.String(item, "payload"),
                });
            }
        }

        protected override TrackLane CreateLane(TimelineView view, MarkerTrack track) => new MarkerTrackLane(view, track);
    }
}
