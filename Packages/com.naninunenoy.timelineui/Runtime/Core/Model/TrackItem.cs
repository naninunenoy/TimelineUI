namespace TimelineUI.Model
{
    /// <summary>
    /// Something placed on a track at a time: a clip, a keyframe or a marker.
    /// Derive from <see cref="Clip"/> or <see cref="Marker"/> to add your own data as fields.
    /// </summary>
    public abstract class TrackItem
    {
        /// <summary>Unique and stable. Selection, undo and change notifications refer to items by id.</summary>
        public string Id { get; internal set; }

        /// <summary>Where the item is placed. For clips this is the start.</summary>
        public TimeTick Time { get; set; }

        /// <summary>Zero for instantaneous items such as keyframes and markers.</summary>
        public virtual TimeTick Duration => TimeTick.Zero;

        protected TrackItem(string id = null)
        {
            Id = string.IsNullOrEmpty(id) ? TimelineId.New() : id;
        }

        /// <summary>
        /// A copy with another id, used by copy and paste. Fields are copied shallowly:
        /// override <see cref="OnCloned"/> to deep-copy collections the item owns.
        /// </summary>
        public TrackItem Clone(string newId = null)
        {
            var copy = (TrackItem)MemberwiseClone();
            copy.Id = string.IsNullOrEmpty(newId) ? TimelineId.New() : newId;
            copy.OnCloned();
            return copy;
        }

        /// <summary>Called on the new copy made by <see cref="Clone"/>.</summary>
        protected virtual void OnCloned()
        {
        }
    }
}
