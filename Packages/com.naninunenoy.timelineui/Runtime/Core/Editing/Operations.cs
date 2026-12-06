using System;
using System.Collections.Generic;

namespace TimelineUI.Editing
{
    /// <summary>Move items by <see cref="Delta"/> from the position they had when the edit began.</summary>
    public sealed class MoveItems : EditOperation
    {
        public IReadOnlyList<string> Ids { get; }
        public TimeTick Delta { get; }

        public MoveItems(IReadOnlyList<string> ids, TimeTick delta)
        {
            Ids = ids ?? throw new ArgumentNullException(nameof(ids));
            Delta = delta;
        }
    }

    public sealed class DeleteItems : EditOperation
    {
        public IReadOnlyList<string> Ids { get; }

        public DeleteItems(IReadOnlyList<string> ids)
        {
            Ids = ids ?? throw new ArgumentNullException(nameof(ids));
        }
    }

    /// <summary>Base for operations that add one item. The new id is fixed when the operation is made.</summary>
    public abstract class AddItem : EditOperation
    {
        public string TrackId { get; }
        public TimeTick Time { get; }
        public string NewId { get; }

        protected AddItem(string trackId, TimeTick time)
        {
            TrackId = trackId ?? throw new ArgumentNullException(nameof(trackId));
            Time = time;
            NewId = TimelineId.New();
        }
    }

    public sealed class AddClip : AddItem
    {
        public TimeTick Length { get; }
        public string Name { get; }

        /// <summary>A <see cref="Model.Clip"/> type with a public parameterless constructor.</summary>
        public Type ClipType { get; }

        public AddClip(string trackId, TimeTick start, TimeTick length, Type clipType = null, string name = null) : base(trackId, start)
        {
            Length = length;
            Name = name;
            ClipType = clipType == null ? typeof(Model.Clip) : Model.TypeCheck.Require<Model.Clip>(clipType, nameof(clipType));
        }
    }

    public sealed class AddKey : AddItem
    {
        public float Value { get; }

        public AddKey(string trackId, TimeTick time, float value) : base(trackId, time)
        {
            Value = value;
        }
    }

    public sealed class AddMarker : AddItem
    {
        public string EventName { get; }

        /// <summary>A <see cref="Model.Marker"/> type with a public parameterless constructor.</summary>
        public Type MarkerType { get; }

        public AddMarker(string trackId, TimeTick time, Type markerType = null, string eventName = null) : base(trackId, time)
        {
            EventName = eventName;
            MarkerType = markerType == null ? typeof(Model.Marker) : Model.TypeCheck.Require<Model.Marker>(markerType, nameof(markerType));
        }
    }

    /// <summary>
    /// Sets a field of an item (see <see cref="Model.ItemField"/>), for example from the item inspector.
    /// In a drag, every update sets the value again from the value before the edit began.
    /// </summary>
    public sealed class SetItemField : EditOperation
    {
        public string ItemId { get; }

        /// <summary>The member name, <see cref="Model.ItemField.Name"/>.</summary>
        public string FieldName { get; }

        public object Value { get; }

        public SetItemField(string itemId, string fieldName, object value)
        {
            ItemId = itemId ?? throw new ArgumentNullException(nameof(itemId));
            FieldName = fieldName ?? throw new ArgumentNullException(nameof(fieldName));
            Value = value;
        }
    }

    /// <summary>
    /// Pastes clipboard items onto their original tracks, so that the earliest one lands at <see cref="Time"/>.
    /// </summary>
    public sealed class PasteItems : EditOperation
    {
        public ClipboardContent Content { get; }
        public TimeTick Time { get; }

        /// <summary>The ids the pasted items get, in the order of <see cref="ClipboardContent.Entries"/>.</summary>
        public IReadOnlyList<string> NewIds { get; }

        public PasteItems(ClipboardContent content, TimeTick time)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            Time = time;
            var ids = new string[content.Entries.Count];
            for (var i = 0; i < ids.Length; i++) ids[i] = TimelineId.New();
            NewIds = ids;
        }
    }
}
