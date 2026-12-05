using TimelineUI.Editing;
using TimelineUI.Model;
using UnityEngine;
using UnityEngine.UIElements;
using Keyframe = TimelineUI.Model.Keyframe;

namespace TimelineUI.View
{
    /// <summary>Keyframes as diamonds, with the sampled value drawn as a line behind them.</summary>
    public sealed class PropertyTrackLane : TrackLane
    {
        const float KeySize = 10f;
        const float CurvePadding = 5f;
        static readonly Color CurveColor = new Color(0.55f, 0.8f, 0.55f, 0.8f);

        public PropertyTrackLane(TimelineView view, PropertyTrack track) : base(view, track.Id)
        {
            generateVisualContent += DrawCurve;
        }

        public override EditOperation CreateAddOperation(TimeTick time)
        {
            var track = Track as PropertyTrack;
            return track == null ? null : new AddKey(TrackId, time, track.Sample(time));
        }

        protected override TrackItemElement CreateItemElement(ITrackItem item) => new KeyframeItemElement(item.Id, KeySize);

        protected override void LayoutItemElement(TrackItemElement element, ITrackItem item, TimeAxis axis)
        {
            element.style.left = axis.TimeToPixel(item.Time) - KeySize / 2;
            element.style.top = (TimelineView.TrackHeight - 1 - KeySize) / 2;
            element.tooltip = ((Keyframe)item).Value.ToString("0.###");
        }

        protected override void OnSynced() => MarkDirtyRepaint();

        void DrawCurve(MeshGenerationContext context)
        {
            var track = Track as PropertyTrack;
            var rect = contentRect;
            if (track == null || track.Keys.Count == 0 || rect.width <= 0 || rect.height <= CurvePadding * 2) return;

            var min = float.MaxValue;
            var max = float.MinValue;
            foreach (var key in track.Keys)
            {
                min = Mathf.Min(min, key.Value);
                max = Mathf.Max(max, key.Value);
            }
            if (max - min < 1e-6f)
            {
                min -= 1;
                max += 1;
            }

            var axis = View.ViewState.Axis;
            var painter = context.painter2D;
            painter.strokeColor = CurveColor;
            painter.lineWidth = 1.5f;
            painter.BeginPath();
            const float step = 3f;
            for (var x = 0f; x <= rect.width + step; x += step)
            {
                var value = track.Sample(axis.PixelToTime(x));
                var y = Mathf.Lerp(rect.height - CurvePadding, CurvePadding, (value - min) / (max - min));
                if (x == 0f) painter.MoveTo(new Vector2(x, y));
                else painter.LineTo(new Vector2(x, y));
            }
            painter.Stroke();
        }
    }

    public sealed class KeyframeItemElement : TrackItemElement
    {
        static readonly Color NormalColor = new Color(0.85f, 0.85f, 0.85f);
        static readonly Color SelectedColor = new Color(1f, 0.75f, 0.2f);

        public KeyframeItemElement(string itemId, float size) : base(itemId)
        {
            name = "keyframe";
            style.width = size;
            style.height = size;
            style.backgroundColor = NormalColor;
            style.rotate = new Rotate(new Angle(45, AngleUnit.Degree));
            SetBorder(1, new Color(0, 0, 0, 0.6f));
        }

        protected override void OnSelectedChanged(bool selected)
        {
            style.backgroundColor = selected ? SelectedColor : NormalColor;
        }
    }
}
