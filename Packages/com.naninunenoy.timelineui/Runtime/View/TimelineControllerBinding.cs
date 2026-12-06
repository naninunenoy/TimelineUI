using TimelineUI.Editing;

namespace TimelineUI.View
{
    /// <summary>Connects the edit and undo events of the UI to a <see cref="TimelineController"/>.</summary>
    public static class TimelineControllerBinding
    {
        public static void Attach(this TimelineController controller, ITimelineEvents events)
        {
            Attach(controller, (IEditEvents)events);
            events.UndoRequested += controller.Undo;
            events.RedoRequested += controller.Redo;
        }

        public static void Detach(this TimelineController controller, ITimelineEvents events)
        {
            Detach(controller, (IEditEvents)events);
            events.UndoRequested -= controller.Undo;
            events.RedoRequested -= controller.Redo;
        }

        /// <summary>Connects only the edits, for example of an <see cref="ItemInspector"/>.</summary>
        public static void Attach(this TimelineController controller, IEditEvents events)
        {
            events.EditBegan += controller.BeginEdit;
            events.EditUpdated += controller.UpdateEdit;
            events.EditCommitted += controller.CommitEdit;
            events.EditCanceled += controller.CancelEdit;
        }

        public static void Detach(this TimelineController controller, IEditEvents events)
        {
            events.EditBegan -= controller.BeginEdit;
            events.EditUpdated -= controller.UpdateEdit;
            events.EditCommitted -= controller.CommitEdit;
            events.EditCanceled -= controller.CancelEdit;
        }
    }
}
