using TimelineUI.Model;

namespace TimelineUI.Tests
{
    /// <summary>Shared fixtures; also used by the Playback and View tests.</summary>
    public static class TestSequences
    {
        public static TimeTick Seconds(double seconds) => TimeConversion.FromSeconds(seconds);

        /// <summary>One clip track with one clip at [1s, 3s).</summary>
        public static Sequence OneClip(out ClipTrack track, out Clip clip)
        {
            var sequence = new Sequence("sequence") { Duration = Seconds(10) };
            track = new ClipTrack("track") { Name = "Track" };
            clip = new Clip("clip") { Name = "Clip", Start = Seconds(1), Length = Seconds(2) };
            track.Clips.Add(clip);
            sequence.Tracks.Add(track);
            return sequence;
        }

        /// <summary>
        /// A clip track (clip at [1s, 3s)), a property track (0 at 0s, 10 at 2s) and
        /// a marker track ("A" at 0.5s, "B" at 1.5s). Duration 10s, 30 fps.
        /// </summary>
        public static Sequence Full()
        {
            var sequence = OneClip(out _, out _);
            sequence.FrameRate = FrameRate.Fps30;

            var property = new PropertyTrack("property") { Name = "X", PropertyPath = "position.x", BindingId = "cube" };
            property.Keys.Add(new Keyframe("key0") { Time = Seconds(0), Value = 0 });
            property.Keys.Add(new Keyframe("key1") { Time = Seconds(2), Value = 10, Interpolation = KeyInterpolation.Constant });
            sequence.Tracks.Add(property);

            var markers = new MarkerTrack("markers") { Name = "Events" };
            markers.Markers.Add(new Marker("markerA") { Time = Seconds(0.5), EventName = "A" });
            markers.Markers.Add(new Marker("markerB") { Time = Seconds(1.5), EventName = "B" });
            sequence.Tracks.Add(markers);
            return sequence;
        }
    }
}
