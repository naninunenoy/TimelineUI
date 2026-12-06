using System;
using System.Collections.Generic;
using TimelineUI.Editing;
using TimelineUI.Model;
using UnityEngine;
using UnityEngine.UIElements;

namespace TimelineUI.View
{
    /// <summary>
    /// Shows the fields of the selected clip, marker or keyframe (see <see cref="ItemField"/>) and edits them.
    /// Like the timeline, it never changes the model: it reports <see cref="SetItemField"/> edits.
    /// Connect it with <c>controller.Attach(inspector)</c> and share the view state with the <see cref="TimelineView"/>.
    /// </summary>
    /// <remarks>Dragging a slider is one undo step. Escape cancels a drag.</remarks>
    public sealed class ItemInspector : VisualElement, IEditEvents
    {
        public const string UssClassName = "timeline-item-inspector";

        readonly struct Row
        {
            public readonly ItemField Field;
            public readonly FieldEditor Editor;

            public Row(ItemField field, FieldEditor editor)
            {
                Field = field;
                Editor = editor;
            }
        }

        readonly TimelineViewState viewState;
        readonly FieldEditorRegistry editors;
        readonly FieldEditSession session = new FieldEditSession();
        readonly Label header;
        readonly ScrollView fields;
        readonly List<Row> rows = new List<Row>();
        ITimelineModelSource modelSource;
        string itemId;

        public event Action<EditOperation> EditBegan;
        public event Action<EditOperation> EditUpdated;
        public event Action<EditOperation> EditCommitted;
        public event Action<EditOperation> EditCanceled;
        public event Action UndoRequested;
        public event Action RedoRequested;

        public TimelineViewState ViewState => viewState;
        public FieldEditorRegistry Editors => editors;

        /// <summary>The id of the item shown, or null.</summary>
        public string ItemId => itemId;

        public ItemInspector(TimelineViewState viewState, FieldEditorRegistry editors = null)
        {
            this.viewState = viewState ?? throw new ArgumentNullException(nameof(viewState));
            this.editors = editors ?? FieldEditorRegistry.CreateDefault();
            AddToClassList(UssClassName);
            style.paddingLeft = 4;
            style.paddingRight = 4;
            style.paddingTop = 4;

            header = new Label();
            header.style.unityFontStyleAndWeight = FontStyle.Bold;
            header.style.marginBottom = 4;
            header.style.marginLeft = 3;
            Add(header);
            fields = new ScrollView(ScrollViewMode.Vertical);
            fields.style.flexGrow = 1;
            Add(fields);

            session.Began += operation => EditBegan?.Invoke(operation);
            session.Updated += operation => EditUpdated?.Invoke(operation);
            session.Committed += operation => EditCommitted?.Invoke(operation);
            session.Canceled += operation => EditCanceled?.Invoke(operation);

            // Trickle down: sliders capture the pointer, and their children get the events first otherwise.
            RegisterCallback<PointerDownEvent>(_ => session.PointerDown(), TrickleDown.TrickleDown);
            RegisterCallback<PointerUpEvent>(_ => session.PointerUp(), TrickleDown.TrickleDown);
            RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            // Bubble up: a focused field handles its own keys first.
            RegisterCallback<KeyDownEvent>(OnUndoKey);
            RegisterCallback<AttachToPanelEvent>(_ =>
            {
                viewState.Changed += OnViewStateChanged;
                Rebuild();
            });
            RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                session.PointerUp();
                viewState.Changed -= OnViewStateChanged;
            });
            Rebuild();
        }

        public void SetModelSource(ITimelineModelSource source)
        {
            session.CommitPending();
            if (modelSource != null) modelSource.Changed -= OnModelChanged;
            modelSource = source;
            if (modelSource != null) modelSource.Changed += OnModelChanged;
            Rebuild();
        }

        void OnKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode != KeyCode.Escape || !session.IsEditing) return;
            session.Cancel();
            evt.StopPropagation();
        }

        // The same keys as the timeline, so that undo works wherever the focus is.
        void OnUndoKey(KeyDownEvent evt)
        {
            if (!evt.actionKey) return;
            if (evt.keyCode == KeyCode.Z) RequestUndoOrRedo(evt.shiftKey);
            else if (evt.keyCode == KeyCode.Y) RequestUndoOrRedo(true);
            else return;
            evt.StopPropagation();
        }

        void RequestUndoOrRedo(bool redo)
        {
            // Finish a drag first, so that undo takes back the whole drag.
            session.CommitPending();
            if (redo) RedoRequested?.Invoke();
            else UndoRequested?.Invoke();
        }

        void OnViewStateChanged(ViewStateAspects aspects)
        {
            if ((aspects & ViewStateAspects.Selection) == 0) return;
            session.CommitPending();
            Rebuild();
        }

        void OnModelChanged(ModelChange change)
        {
            if (change.IsReset || ContainsItem(change.RemovedIds) || ContainsItem(change.AddedIds) || itemId == null) Rebuild();
            else if (ContainsItem(change.ModifiedIds)) RefreshValues();
        }

        bool ContainsItem(IReadOnlyList<string> ids)
        {
            if (itemId == null) return false;
            foreach (var id in ids)
            {
                if (id == itemId) return true;
            }
            return false;
        }

        /// <summary>Shows the selected item again: its type, its fields and whether its track is locked.</summary>
        public void Rebuild()
        {
            rows.Clear();
            fields.Clear();
            itemId = null;

            var selected = viewState.SelectedIds;
            if (selected.Count > 1)
            {
                header.text = $"{selected.Count} items selected";
                return;
            }
            var sequence = modelSource?.Current;
            string id = null;
            foreach (var selectedId in selected) id = selectedId;
            if (sequence == null || id == null || !sequence.TryFindItem(id, out var track, out TrackItem item))
            {
                header.text = "No item selected";
                return;
            }

            itemId = item.Id;
            header.text = track.Locked ? $"{item.GetType().Name} (locked)" : item.GetType().Name;
            foreach (var field in ItemField.Of(item.GetType()))
            {
                var editor = editors.Create(field) ?? new ReadOnlyFieldEditor(field.DisplayName);
                var fieldName = field.Name;
                editor.ValueChanged += value => session.ValueChanged(new SetItemField(itemId, fieldName, value));
                editor.SetValueWithoutNotify(field.GetValue(item));
                rows.Add(new Row(field, editor));
                fields.Add(editor.Element);
            }
            if (rows.Count == 0) fields.Add(new Label("No editable fields"));
            fields.SetEnabled(!track.Locked);
        }

        void RefreshValues()
        {
            var sequence = modelSource?.Current;
            if (sequence == null || !sequence.TryFindItem(itemId, out _, out TrackItem item))
            {
                Rebuild();
                return;
            }
            foreach (var row in rows) row.Editor.SetValueWithoutNotify(row.Field.GetValue(item));
        }
    }
}
