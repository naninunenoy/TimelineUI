using System;
using TimelineUI.Editing;

namespace TimelineUI.View
{
    /// <summary>
    /// Turns value changes of inspector fields into the Begin / Update / Commit / Cancel of an edit:
    /// changes while the pointer is down (dragging a slider) are one edit, committed when it is released;
    /// other changes (typing, toggling, picking) are committed at once.
    /// </summary>
    public sealed class FieldEditSession
    {
        EditOperation pending;
        bool pointerDown;
        bool canceled;

        /// <summary>True between the first change of a drag and its commit or cancel.</summary>
        public bool IsEditing => pending != null;

        public event Action<EditOperation> Began;
        public event Action<EditOperation> Updated;
        public event Action<EditOperation> Committed;
        public event Action<EditOperation> Canceled;

        public void PointerDown()
        {
            pointerDown = true;
            canceled = false;
        }

        public void PointerUp()
        {
            pointerDown = false;
            canceled = false;
            CommitPending();
        }

        public void ValueChanged(EditOperation operation)
        {
            if (operation == null) throw new ArgumentNullException(nameof(operation));
            if (pointerDown)
            {
                if (canceled) return;
                var first = pending == null;
                pending = operation;
                if (first) Began?.Invoke(operation);
                else Updated?.Invoke(operation);
                return;
            }
            pending = null;
            Committed?.Invoke(operation);
        }

        /// <summary>Commits the edit in progress, if any.</summary>
        public void CommitPending()
        {
            if (pending == null) return;
            var operation = pending;
            pending = null;
            Committed?.Invoke(operation);
        }

        /// <summary>Cancels the edit in progress, if any. The pointer stays down until <see cref="PointerUp"/>, but its changes are ignored.</summary>
        public void Cancel()
        {
            if (pending == null) return;
            var operation = pending;
            pending = null;
            canceled = pointerDown;
            Canceled?.Invoke(operation);
        }
    }
}
