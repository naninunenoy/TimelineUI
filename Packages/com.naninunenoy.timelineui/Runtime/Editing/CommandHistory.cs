using System;
using System.Collections.Generic;

namespace TimelineUI.Editing
{
    /// <summary>Undo/redo stacks. Unity's Undo is Editor-only, so this is our own.</summary>
    public sealed class CommandHistory
    {
        readonly List<ICommand> undoStack = new List<ICommand>();
        readonly List<ICommand> redoStack = new List<ICommand>();

        public int Capacity { get; }
        public bool CanUndo => undoStack.Count > 0;
        public bool CanRedo => redoStack.Count > 0;

        public CommandHistory(int capacity = 512)
        {
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            Capacity = capacity;
        }

        public void Push(ICommand command)
        {
            undoStack.Add(command ?? throw new ArgumentNullException(nameof(command)));
            redoStack.Clear();
            if (undoStack.Count > Capacity) undoStack.RemoveAt(0);
        }

        /// <summary>Takes the command to undo and moves it to the redo stack.</summary>
        public bool TryTakeUndo(out ICommand command) => TryMove(undoStack, redoStack, out command);

        /// <summary>Takes the command to redo and moves it to the undo stack.</summary>
        public bool TryTakeRedo(out ICommand command) => TryMove(redoStack, undoStack, out command);

        public void Clear()
        {
            undoStack.Clear();
            redoStack.Clear();
        }

        static bool TryMove(List<ICommand> from, List<ICommand> to, out ICommand command)
        {
            if (from.Count == 0)
            {
                command = null;
                return false;
            }
            command = from[from.Count - 1];
            from.RemoveAt(from.Count - 1);
            to.Add(command);
            return true;
        }
    }
}
