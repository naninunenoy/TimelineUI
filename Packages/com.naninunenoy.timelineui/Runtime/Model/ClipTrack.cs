using System.Collections.Generic;

namespace TimelineUI.Model
{
    public sealed class ClipTrack : Track
    {
        public List<Clip> Clips { get; } = new List<Clip>();

        public ClipTrack(string id = null) : base(id)
        {
        }
    }
}
