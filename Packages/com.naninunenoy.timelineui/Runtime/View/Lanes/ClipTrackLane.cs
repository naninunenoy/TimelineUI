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

        public override EditOperation CreateAddOperation(TimeTick time)
        {
            var track = Track as ClipTrack;
            return track == null ? null : new AddClip(TrackId, time, TimeConversion.FromSeconds(1), track.DefaultClipType);
        }

        protected override TrackItemElement CreateItemElement(TrackItem item) => new ClipItemElement(item.Id);

        /// <summary>The clip type name without a "Clip" suffix, for clips without a name.</summary>
        static string DisplayNameOf(Clip clip)
        {
            var name = clip.GetType().Name;
            return name.Length > 4 && name.EndsWith("Clip") ? name.Substring(0, name.Length - 4) : name;
        }

        protected override void LayoutItemElement(TrackItemElement element, TrackItem item, TimeAxis axis)
        {
            var clip = (Clip)item;
            element.style.left = axis.TimeToPixel(clip.Start);
            element.style.width = Mathf.Max(axis.DurationToPixels(clip.Length), 4f);
            ((ClipItemElement)element).Text = string.IsNullOrEmpty(clip.Name) ? DisplayNameOf(clip) : clip.Name;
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
