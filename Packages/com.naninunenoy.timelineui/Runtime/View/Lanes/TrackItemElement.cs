using UnityEngine.UIElements;

namespace TimelineUI.View
{
    /// <summary>An item drawn on a lane. Holds only the item id, never the item object.</summary>
    public abstract class TrackItemElement : VisualElement
    {
        public string ItemId { get; }
        public bool Selected { get; private set; }

        protected TrackItemElement(string itemId)
        {
            ItemId = itemId;
            style.position = Position.Absolute;
        }

        public void SetSelected(bool selected)
        {
            if (Selected == selected) return;
            Selected = selected;
            OnSelectedChanged(selected);
        }

        protected abstract void OnSelectedChanged(bool selected);

        protected void SetBorder(float width, UnityEngine.Color color)
        {
            style.borderTopWidth = width;
            style.borderBottomWidth = width;
            style.borderLeftWidth = width;
            style.borderRightWidth = width;
            style.borderTopColor = color;
            style.borderBottomColor = color;
            style.borderLeftColor = color;
            style.borderRightColor = color;
        }

        protected void SetRadius(float radius)
        {
            style.borderTopLeftRadius = radius;
            style.borderTopRightRadius = radius;
            style.borderBottomLeftRadius = radius;
            style.borderBottomRightRadius = radius;
        }
    }
}
