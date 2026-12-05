using TimelineUI.Editing;
using TimelineUI.Model;
using UnityEngine;
using UnityEngine.UIElements;

namespace TimelineUI.View
{
    public sealed class ClipTrackLane : TrackLane
    {
        public ClipTrackLane(TimelineView view, ClipTrack track) : base(view, track.Id)
        {
        }

        public override EditOperation CreateAddOperation(TimeTick time) =>
            new AddClip(TrackId, time, TimeConversion.FromSeconds(1), "Clip");

        protected override TrackItemElement CreateItemElement(ITrackItem item) => new ClipItemElement(item.Id);

        protected override void LayoutItemElement(TrackItemElement element, ITrackItem item, TimeAxis axis)
        {
            var clip = (Clip)item;
            element.style.left = axis.TimeToPixel(clip.Start);
            element.style.width = Mathf.Max(axis.DurationToPixels(clip.Length), 4f);
            ((ClipItemElement)element).Text = clip.Name;
        }
    }

    public sealed class ClipItemElement : TrackItemElement
    {
        static readonly Color NormalColor = new Color(0.27f, 0.47f, 0.75f);
        static readonly Color SelectedColor = new Color(0.40f, 0.62f, 0.92f);

        readonly Label label;

        public ClipItemElement(string itemId) : base(itemId)
        {
            name = "clip";
            style.top = 3;
            style.bottom = 3;
            style.overflow = Overflow.Hidden;
            style.backgroundColor = NormalColor;
            SetRadius(3);
            SetBorder(1, new Color(0, 0, 0, 0.4f));

            label = new Label { pickingMode = PickingMode.Ignore };
            label.style.color = Color.white;
            label.style.unityTextAlign = TextAnchor.MiddleLeft;
            label.style.paddingLeft = 6;
            label.style.flexGrow = 1;
            Add(label);
        }

        public string Text
        {
            get => label.text;
            set => label.text = value;
        }

        protected override void OnSelectedChanged(bool selected)
        {
            style.backgroundColor = selected ? SelectedColor : NormalColor;
            SetBorder(selected ? 2 : 1, selected ? Color.white : new Color(0, 0, 0, 0.4f));
        }
    }
}
