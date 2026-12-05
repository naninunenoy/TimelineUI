using System.Collections.Generic;

namespace TimelineUI.Model
{
    public sealed class ClipTrack : Track<Clip>
    {
        public List<Clip> Clips => ItemList;

        public ClipTrack(string id = null) : base(id)
        {
        }
    }
}
