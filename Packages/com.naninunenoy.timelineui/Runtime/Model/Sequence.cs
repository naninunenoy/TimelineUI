using System.Collections.Generic;

namespace TimelineUI.Model
{
    public sealed class Sequence
    {
        public string Id { get; }
        public TimeTick Duration { get; set; }
        public FrameRate FrameRate { get; set; } = FrameRate.Fps60;
        public List<Track> Tracks { get; } = new List<Track>();

        public Sequence(string id = null)
        {
            Id = string.IsNullOrEmpty(id) ? TimelineId.New() : id;
        }

        public Track FindTrack(string trackId)
        {
            foreach (var track in Tracks)
            {
                if (track.Id == trackId) return track;
            }
            return null;
        }

        public bool TryFindItem(string itemId, out Track track, out ITrackItem item)
        {
            foreach (var t in Tracks)
            {
                var found = t.FindItem(itemId);
                if (found == null) continue;
                track = t;
                item = found;
                return true;
            }
            track = null;
            item = null;
            return false;
        }

        public bool TryFindItem<TItem>(string itemId, out Track track, out TItem item) where TItem : class, ITrackItem
        {
            if (TryFindItem(itemId, out track, out ITrackItem found) && found is TItem typed)
            {
                item = typed;
                return true;
            }
            track = null;
            item = null;
            return false;
        }
    }
}
