using TimelineUI.Editing;
using TimelineUI.Model;
using UnityEngine;
using UnityEngine.UIElements;

namespace TimelineUI.View
{
    public sealed class MarkerTrackLane : TrackLane
    {
        const float HitWidth = 10f;

        public MarkerTrackLane(TimelineView view, MarkerTrack track) : base(view, track.Id)
        {
        }

        public override EditOperation CreateAddOperation(TimeTick time)
        {
            var track = Track as MarkerTrack;
            return track == null ? null : new AddMarker(TrackId, time, track.DefaultMarkerType, "Event");
        }

        protected override TrackItemElement CreateItemElement(TrackItem item) => new MarkerItemElement(item.Id, HitWidth);

        protected override void LayoutItemElement(TrackItemElement element, TrackItem item, TimeAxis axis)
        {
            element.style.left = axis.TimeToPixel(item.Time) - HitWidth / 2;
            ((MarkerItemElement)element).Text = ((Marker)item).EventName;
        }
    }

    /// <summary>A flag: a thin stem with a head, and the event name beside it.</summary>
    public sealed class MarkerItemElement : TrackItemElement
    {
        static readonly Color NormalColor = new Color(0.95f, 0.6f, 0.2f);
        static readonly Color SelectedColor = new Color(1f, 0.9f, 0.4f);

        readonly VisualElement stem;
        readonly VisualElement head;
        readonly Label label;

        public MarkerItemElement(string itemId, float width) : base(itemId)
        {
            name = "marker";
            style.top = 0;
            style.bottom = 0;
            style.width = width;
            style.overflow = Overflow.Visible;

            stem = new VisualElement { pickingMode = PickingMode.Ignore };
            stem.style.position = Position.Absolute;
            stem.style.left = width / 2 - 1;
            stem.style.width = 2;
            stem.style.top = 0;
            stem.style.bottom = 0;
            Add(stem);

            head = new VisualElement { pickingMode = PickingMode.Ignore };
            head.style.position = Position.Absolute;
            head.style.left = 0;
            head.style.top = 2;
            head.style.width = width;
            head.style.height = width;
            Add(head);

            label = new Label { pickingMode = PickingMode.Ignore };
            label.style.position = Position.Absolute;
            label.style.left = width + 2;
            label.style.top = 0;
            label.style.fontSize = 11;
            label.style.color = new Color(1, 1, 1, 0.85f);
            Add(label);

            OnSelectedChanged(false);
        }

        public string Text
        {
            get => label.text;
            set => label.text = value;
        }

        protected override void OnSelectedChanged(bool selected)
        {
            var color = selected ? SelectedColor : NormalColor;
            stem.style.backgroundColor = color;
            head.style.backgroundColor = color;
        }
    }
}
