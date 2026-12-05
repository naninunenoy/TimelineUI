using TimelineUI.Model;

namespace TimelineUI.Tests
{
    static class TestSequences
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
    }
}
