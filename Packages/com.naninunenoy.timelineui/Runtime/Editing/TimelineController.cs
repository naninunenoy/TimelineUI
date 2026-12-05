using System;
using System.Collections.Generic;
using TimelineUI.Model;
using TimelineUI.View;

namespace TimelineUI.Editing
{
    /// <summary>
    /// Owns the model. Turns <see cref="EditOperation"/>s from the UI into <see cref="ICommand"/>s,
    /// runs them and reports every change through <see cref="Changed"/>.
    /// </summary>
    /// <remarks>
    /// A drag is Begin / Update / Commit / Cancel. Begin and Update only preview the edit on the model;
    /// Commit pushes exactly one command to the history; Cancel restores the state before Begin.
    /// </remarks>
    public sealed class TimelineController : ITimelineModelSource
    {
        readonly CommandHistory history;
        readonly Dictionary<Type, Func<Sequence, EditOperation, ICommand>> factories =
            new Dictionary<Type, Func<Sequence, EditOperation, ICommand>>();

        ICommand preview;

        public Sequence Current { get; private set; }
        public bool IsEditing { get; private set; }
        public bool CanUndo => history.CanUndo;
        public bool CanRedo => history.CanRedo;

        public event Action<ModelChange> Changed;

        /// <summary>Raised when <see cref="CanUndo"/> or <see cref="CanRedo"/> may have changed.</summary>
        public event Action HistoryChanged;

        public TimelineController(Sequence sequence, CommandHistory history = null)
        {
            Current = sequence ?? throw new ArgumentNullException(nameof(sequence));
            this.history = history ?? new CommandHistory();
            RegisterCommandFactory<MoveItems>(MoveItemsCommand.Create);
            RegisterCommandFactory<DeleteItems>(RemoveItemsCommand.Create);
            RegisterCommandFactory<AddClip>(AddItemsCommand.CreateClip);
            RegisterCommandFactory<AddKey>(AddItemsCommand.CreateKey);
            RegisterCommandFactory<AddMarker>(AddItemsCommand.CreateMarker);
            RegisterCommandFactory<PasteItems>(AddItemsCommand.CreatePaste);
        }

        /// <summary>
        /// Registers how an operation type becomes a command. The factory reads the current model
        /// and returns null when the operation would change nothing.
        /// </summary>
        public void RegisterCommandFactory<TOperation>(Func<Sequence, TOperation, ICommand> factory)
            where TOperation : EditOperation
        {
            if (factory == null) throw new ArgumentNullException(nameof(factory));
            factories[typeof(TOperation)] = (sequence, operation) => factory(sequence, (TOperation)operation);
        }

        /// <summary>Replaces the model and clears the history.</summary>
        public void Load(Sequence sequence)
        {
            if (sequence == null) throw new ArgumentNullException(nameof(sequence));
            DiscardEdit();
            history.Clear();
            Current = sequence;
            Raise(ModelChange.Reset);
            HistoryChanged?.Invoke();
        }

        public void BeginEdit(EditOperation operation)
        {
            if (IsEditing) CancelEdit();
            IsEditing = true;
            Preview(operation);
        }

        public void UpdateEdit(EditOperation operation)
        {
            if (!IsEditing) return;
            Preview(operation);
        }

        public void CommitEdit(EditOperation operation)
        {
            if (!IsEditing)
            {
                Execute(operation);
                return;
            }
            Preview(operation);
            var command = preview;
            preview = null;
            IsEditing = false;
            if (command != null) Push(command);
        }

        public void CancelEdit()
        {
            if (!IsEditing) return;
            Raise(DiscardEdit());
        }

        /// <summary>Runs an operation at once and pushes it to the history.</summary>
        public void Execute(EditOperation operation)
        {
            CancelEdit();
            var command = CreateCommand(operation);
            if (command == null) return;
            Raise(command.Execute(Current));
            Push(command);
        }

        public void Undo()
        {
            CancelEdit();
            if (!history.TryTakeUndo(out var command)) return;
            Raise(command.Undo(Current));
            HistoryChanged?.Invoke();
        }

        public void Redo()
        {
            CancelEdit();
            if (!history.TryTakeRedo(out var command)) return;
            Raise(command.Execute(Current));
            HistoryChanged?.Invoke();
        }

        public void Attach(ITimelineEvents events)
        {
            if (events == null) throw new ArgumentNullException(nameof(events));
            events.EditBegan += BeginEdit;
            events.EditUpdated += UpdateEdit;
            events.EditCommitted += CommitEdit;
            events.EditCanceled += OnEditCanceled;
            events.UndoRequested += Undo;
            events.RedoRequested += Redo;
        }

        public void Detach(ITimelineEvents events)
        {
            if (events == null) throw new ArgumentNullException(nameof(events));
            events.EditBegan -= BeginEdit;
            events.EditUpdated -= UpdateEdit;
            events.EditCommitted -= CommitEdit;
            events.EditCanceled -= OnEditCanceled;
            events.UndoRequested -= Undo;
            events.RedoRequested -= Redo;
        }

        void OnEditCanceled(EditOperation _) => CancelEdit();

        void Preview(EditOperation operation)
        {
            var reverted = preview?.Undo(Current);
            preview = CreateCommand(operation);
            var applied = preview?.Execute(Current);
            Raise(ModelChange.Combine(reverted, applied));
        }

        /// <summary>Reverts the preview, if any, and ends the edit. Returns the change to report.</summary>
        ModelChange DiscardEdit()
        {
            var reverted = preview?.Undo(Current);
            preview = null;
            IsEditing = false;
            return reverted;
        }

        ICommand CreateCommand(EditOperation operation)
        {
            if (operation == null) throw new ArgumentNullException(nameof(operation));
            if (!factories.TryGetValue(operation.GetType(), out var factory))
            {
                throw new NotSupportedException($"No command factory is registered for {operation.GetType().Name}.");
            }
            return factory(Current, operation);
        }

        void Push(ICommand command)
        {
            history.Push(command);
            HistoryChanged?.Invoke();
        }

        void Raise(ModelChange change)
        {
            if (change == null || change.IsEmpty) return;
            Changed?.Invoke(change);
        }
    }
}
