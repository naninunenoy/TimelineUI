using System.Collections.Generic;

namespace TimelineUI.Model
{
    public abstract class Track
    {
        public string Id { get; }
        public string Name { get; set; }

        /// <summary>Resolved to a scene object at load time. Never serialize scene references directly.</summary>
        public string BindingId { get; set; }

        public bool Muted { get; set; }
        public bool Locked { get; set; }

        protected Track(string id)
        {
            Id = string.IsNullOrEmpty(id) ? TimelineId.New() : id;
        }

        public abstract IReadOnlyList<ITrackItem> Items { get; }

        /// <summary>True if this track can hold <paramref name="item"/>.</summary>
        public abstract bool Accepts(ITrackItem item);

        public abstract void InsertItem(int index, ITrackItem item);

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

        public ITrackItem FindItem(string itemId)
        {
            var index = IndexOf(itemId);
            return index < 0 ? null : Items[index];
        }
    }

    /// <summary>A track that holds items of one type.</summary>
    public abstract class Track<TItem> : Track where TItem : class, ITrackItem
    {
        protected readonly List<TItem> ItemList = new List<TItem>();

        protected Track(string id) : base(id)
        {
        }

        public override IReadOnlyList<ITrackItem> Items => ItemList;

        public override bool Accepts(ITrackItem item) => item is TItem;

        public override void InsertItem(int index, ITrackItem item) => ItemList.Insert(index, (TItem)item);

        public override void RemoveItemAt(int index) => ItemList.RemoveAt(index);
    }
}
