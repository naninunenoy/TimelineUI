using System;
using System.Collections.Generic;
using TimelineUI.Editing;

namespace TimelineUI.View
{
    /// <summary>What the timeline UI reports to the outside. The UI never changes the model itself.</summary>
    public interface ITimelineEvents
    {
        /// <summary>Begin / Update / Commit / Cancel of a drag. A one-shot edit is a Commit without Begin.</summary>
        event Action<EditOperation> EditBegan;
        event Action<EditOperation> EditUpdated;
        event Action<EditOperation> EditCommitted;
        event Action<EditOperation> EditCanceled;

        event Action UndoRequested;
        event Action RedoRequested;

        event Action<TimeTick> PlayheadScrubbed;
        event Action PlayRequested;
        event Action PauseRequested;

        event Action<IReadOnlyCollection<string>> SelectionChanged;
    }
}
