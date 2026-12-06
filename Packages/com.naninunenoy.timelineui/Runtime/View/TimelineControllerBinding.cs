using TimelineUI.Editing;

namespace TimelineUI.View
{
    /// <summary>Connects the edit and undo events of a view to a <see cref="TimelineController"/>.</summary>
    public static class TimelineControllerBinding
    {
        public static void Attach(this TimelineController controller, ITimelineEvents events)
        {
            events.EditBegan += controller.BeginEdit;
            events.EditUpdated += controller.UpdateEdit;
            events.EditCommitted += controller.CommitEdit;
            events.EditCanceled += controller.CancelEdit;
            events.UndoRequested += controller.Undo;
            events.RedoRequested += controller.Redo;
        }

        public static void Detach(this TimelineController controller, ITimelineEvents events)
        {
            events.EditBegan -= controller.BeginEdit;
            events.EditUpdated -= controller.UpdateEdit;
            events.EditCommitted -= controller.CommitEdit;
            events.EditCanceled -= controller.CancelEdit;
            events.UndoRequested -= controller.Undo;
            events.RedoRequested -= controller.Redo;
        }
    }
}
