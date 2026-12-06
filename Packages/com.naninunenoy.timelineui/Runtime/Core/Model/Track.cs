using System.Collections.Generic;

namespace TimelineUI.Model
{
    public abstract class Track
    {
        public string Id { get; }
        public string Name { get; set; }

        /// <summary>Resolved to a scene object at playback. Never hold scene references in the model.</summary>
        public string BindingId { get; set; }

        public bool Muted { get; set; }
        public bool Locked { get; set; }

        protected Track(string id)
        {
            Id = string.IsNullOrEmpty(id) ? TimelineId.New() : id;
        }

        public abstract IReadOnlyList<TrackItem> Items { get; }

        /// <summary>True if this track can hold <paramref name="item"/>.</summary>
        public abstract bool Accepts(TrackItem item);

        public abstract void InsertItem(int index, TrackItem item);

        public abstract void RemoveItemAt(int index);

        public int IndexOf(string itemId)
        {
            var items = Items;
            for (var i = 0; i < items.Count; i++)
            {
                if (items[i].Id == itemId) return i;
            }
            return -1;
        }

        public TrackItem FindItem(string itemId)
        {
            var index = IndexOf(itemId);
            return index < 0 ? null : Items[index];
        }
    }

    /// <summary>A track that holds items of one type (and its subclasses).</summary>
    public abstract class Track<TItem> : Track where TItem : TrackItem
    {
        protected readonly List<TItem> ItemList = new List<TItem>();

        protected Track(string id) : base(id)
        {
        }

        public override IReadOnlyList<TrackItem> Items => ItemList;

        public override bool Accepts(TrackItem item) => item is TItem;

        public override void InsertItem(int index, TrackItem item) => ItemList.Insert(index, (TItem)item);

        public override void RemoveItemAt(int index) => ItemList.RemoveAt(index);
    }
}
