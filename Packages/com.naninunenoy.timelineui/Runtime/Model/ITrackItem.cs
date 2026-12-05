namespace TimelineUI.Model
{
    /// <summary>Something placed on a track at a time: a clip, a keyframe or a marker.</summary>
    public interface ITrackItem
    {
        string Id { get; }

        /// <summary>Where the item is placed. For clips this is the start.</summary>
        TimeTick Time { get; set; }

        /// <summary>Zero for instantaneous items such as keyframes and markers.</summary>
        TimeTick Duration { get; }

        /// <summary>A detached copy with another id.</summary>
        ITrackItem Clone(string newId);
    }
}
