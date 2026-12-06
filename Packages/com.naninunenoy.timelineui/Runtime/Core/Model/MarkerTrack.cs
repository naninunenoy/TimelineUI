using System;
using System.Collections.Generic;

namespace TimelineUI.Model
{
    /// <summary>
    /// Events that cannot be evaluated by seeking (sounds, effects, callbacks). They fire while playing.
    /// </summary>
    public sealed class MarkerTrack : Track<Marker>
    {
        Type defaultMarkerType = typeof(Marker);

        public List<Marker> Markers => ItemList;

        /// <summary>
        /// The marker type the UI creates on this track. Must derive from <see cref="Marker"/>
        /// and have a public parameterless constructor.
        /// </summary>
        public Type DefaultMarkerType
        {
            get => defaultMarkerType;
            set => defaultMarkerType = TypeCheck.Require<Marker>(value, nameof(value));
        }

        public MarkerTrack(string id = null) : base(id)
        {
        }
    }
}
