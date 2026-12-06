using System;

namespace TimelineUI.Model
{
    /// <summary>Read-only view of the model for the UI.</summary>
    public interface ITimelineModelSource
    {
        Sequence Current { get; }
        event Action<ModelChange> Changed;
    }
}
