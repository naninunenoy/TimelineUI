using TimelineUI.Editing;

namespace TimelineUI.View
{
    /// <summary>Connects the edit and undo events of the UI to a <see cref="TimelineController"/>.</summary>
    public static class TimelineControllerBinding
    {
        /// <summary>Connects the edits and undo/redo requests of a <see cref="TimelineView"/>, an <see cref="ItemInspector"/> or other UI.</summary>
        public static void Attach(this TimelineController controller, IEditEvents events)
        {
            events.EditBegan += controller.BeginEdit;
            events.EditUpdated += controller.UpdateEdit;
            events.EditCommitted += controller.CommitEdit;
            events.EditCanceled += controller.CancelEdit;
            events.UndoRequested += controller.Undo;
            events.RedoRequested += controller.Redo;
        }

        public static void Detach(this TimelineController controller, IEditEvents events)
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
