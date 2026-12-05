using System;
using TimelineUI.Editing;

namespace TimelineUI.View
{
    /// <summary>What the timeline UI reports to the outside. The UI never changes the model itself.</summary>
    public interface ITimelineEvents
    {
        event Action<EditOperation> EditBegan;
        event Action<EditOperation> EditUpdated;
        event Action<EditOperation> EditCommitted;
        event Action<EditOperation> EditCanceled;
        event Action UndoRequested;
        event Action RedoRequested;
    }
}
