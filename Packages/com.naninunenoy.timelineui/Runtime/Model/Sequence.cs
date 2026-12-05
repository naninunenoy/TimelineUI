using System;
using System.Collections.Generic;

namespace TimelineUI.Model
{
    public sealed class Sequence
    {
        public string Id { get; }
        public TimeTick Duration { get; set; }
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

        public bool TryFindClip(string clipId, out ClipTrack track, out Clip clip)
        {
            foreach (var t in Tracks)
            {
                if (!(t is ClipTrack clipTrack)) continue;
                foreach (var c in clipTrack.Clips)
                {
                    if (c.Id != clipId) continue;
                    track = clipTrack;
                    clip = c;
                    return true;
                }
            }
            track = null;
            clip = null;
            return false;
        }
    }
}
