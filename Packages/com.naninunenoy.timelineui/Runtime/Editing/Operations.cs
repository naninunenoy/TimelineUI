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

        public AddClip(string trackId, TimeTick start, TimeTick length, string name = null) : base(trackId, start)
        {
            Length = length;
            Name = name;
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

        public AddMarker(string trackId, TimeTick time, string eventName) : base(trackId, time)
        {
            EventName = eventName;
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
