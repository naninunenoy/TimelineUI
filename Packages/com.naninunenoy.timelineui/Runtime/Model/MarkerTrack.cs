using System.Collections.Generic;

namespace TimelineUI.Model
{
    /// <summary>
    /// Events that cannot be evaluated by seeking (sounds, effects, callbacks). They fire while playing.
    /// </summary>
    public sealed class MarkerTrack : Track<Marker>
    {
        public List<Marker> Markers => ItemList;

        public MarkerTrack(string id = null) : base(id)
        {
        }
    }
}
