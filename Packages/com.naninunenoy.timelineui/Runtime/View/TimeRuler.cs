using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace TimelineUI.View
{
    /// <summary>
    /// Time ruler: ticks follow the zoom, labels use the display mode. Click or drag to scrub;
    /// Shift+drag to set the loop range.
    /// </summary>
    public sealed class TimeRuler : VisualElement
    {
        public const float Height = 24f;

        static readonly Color BackgroundColor = new Color(0.13f, 0.13f, 0.13f);
        static readonly Color TickColor = new Color(0.6f, 0.6f, 0.6f);
        static readonly Color LoopColor = new Color(0.3f, 0.6f, 1f, 0.45f);
        static readonly Color LoopDisabledColor = new Color(0.6f, 0.6f, 0.6f, 0.25f);
        static readonly Color OutOfRangeColor = new Color(0f, 0f, 0f, 0.35f);

        readonly TimelineView view;
        readonly List<TimeTick> majorTicks = new List<TimeTick>();
        readonly List<TimeTick> minorTicks = new List<TimeTick>();
        readonly List<Label> labels = new List<Label>();

        int pointerId = PointerId.invalidPointerId;
        bool settingLoop;
        TimeTick loopAnchor;

        public TimeRuler(TimelineView view)
        {
            this.view = view;
            name = "time-ruler";
            style.height = Height;
            style.flexGrow = 1;
            style.overflow = Overflow.Hidden;
            style.backgroundColor = BackgroundColor;

            generateVisualContent += Draw;
            RegisterCallback<GeometryChangedEvent>(_ => Refresh());
            RegisterCallback<PointerDownEvent>(OnPointerDown);
            RegisterCallback<PointerMoveEvent>(OnPointerMove);
            RegisterCallback<PointerUpEvent>(OnPointerUp);
            RegisterCallback<PointerCaptureOutEvent>(_ => pointerId = PointerId.invalidPointerId);
        }

        public void Refresh()
        {
            var width = float.IsNaN(resolvedStyle.width) ? 0f : resolvedStyle.width;
            var rate = view.FrameRate;
            var axis = view.ViewState.Axis;
            var spacing = RulerTicks.Choose(axis, rate);
            var start = axis.PixelToTime(0);
            var end = axis.PixelToTime(width);
            RulerTicks.Enumerate(start, end, spacing.Major, majorTicks);
            RulerTicks.Enumerate(start, end, spacing.Minor, minorTicks);

            while (labels.Count < majorTicks.Count)
            {
                var label = new Label { pickingMode = PickingMode.Ignore };
                label.style.position = Position.Absolute;
                label.style.top = 1;
                label.style.fontSize = 10;
                label.style.color = TickColor;
                label.style.paddingLeft = 0;
                label.style.marginLeft = 0;
                labels.Add(label);
                Add(label);
            }
            for (var i = 0; i < labels.Count; i++)
            {
                var label = labels[i];
                if (i >= majorTicks.Count)
                {
                    label.style.display = DisplayStyle.None;
                    continue;
                }
                label.style.display = DisplayStyle.Flex;
                label.style.left = axis.TimeToPixel(majorTicks[i]) + 3;
                label.text = TimeConversion.Format(majorTicks[i], rate, view.ViewState.TimeDisplayMode);
            }
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext context)
        {
            var rect = contentRect;
            var axis = view.ViewState.Axis;
            var painter = context.painter2D;

            var duration = view.Sequence?.Duration;
            if (duration.HasValue)
            {
                var x = axis.TimeToPixel(duration.Value);
                if (x < rect.width) FillRect(painter, Mathf.Max(0, x), rect.width, rect.height, OutOfRangeColor);
            }

            var state = view.ViewState;
            if (state.LoopRange is TimeRange loop && !loop.IsEmpty)
            {
                FillRect(painter, axis.TimeToPixel(loop.Start), axis.TimeToPixel(loop.End), rect.height,
                    state.LoopEnabled ? LoopColor : LoopDisabledColor);
            }

            painter.strokeColor = TickColor;
            painter.lineWidth = 1;
            painter.BeginPath();
            foreach (var tick in minorTicks)
            {
                var x = Mathf.Round(axis.TimeToPixel(tick)) + 0.5f;
                painter.MoveTo(new Vector2(x, rect.height));
                painter.LineTo(new Vector2(x, rect.height - 5));
            }
            foreach (var tick in majorTicks)
            {
                var x = Mathf.Round(axis.TimeToPixel(tick)) + 0.5f;
                painter.MoveTo(new Vector2(x, rect.height));
                painter.LineTo(new Vector2(x, 0));
            }
            painter.Stroke();
        }

        static void FillRect(Painter2D painter, float x0, float x1, float height, Color color)
        {
            painter.fillColor = color;
            painter.BeginPath();
            painter.MoveTo(new Vector2(x0, 0));
            painter.LineTo(new Vector2(x1, 0));
            painter.LineTo(new Vector2(x1, height));
            painter.LineTo(new Vector2(x0, height));
            painter.ClosePath();
            painter.Fill();
        }

        void OnPointerDown(PointerDownEvent evt)
        {
            if (evt.button != 0 || pointerId != PointerId.invalidPointerId) return;
            pointerId = evt.pointerId;
            this.CapturePointer(pointerId);
            view.Focus();
            var time = TimeAt(evt.position);
            settingLoop = evt.shiftKey;
            if (settingLoop)
            {
                loopAnchor = time;
                view.SetLoopRange(time, time);
            }
            else
            {
                view.ScrubTo(time);
            }
            evt.StopPropagation();
        }

        void OnPointerMove(PointerMoveEvent evt)
        {
            if (evt.pointerId != pointerId || !this.HasPointerCapture(pointerId)) return;
            var time = TimeAt(evt.position);
            if (settingLoop) view.SetLoopRange(loopAnchor, time);
            else view.ScrubTo(time);
            evt.StopPropagation();
        }

        void OnPointerUp(PointerUpEvent evt)
        {
            if (evt.pointerId != pointerId) return;
            pointerId = PointerId.invalidPointerId;
            this.ReleasePointer(evt.pointerId);
            evt.StopPropagation();
        }

        TimeTick TimeAt(Vector2 panelPosition)
        {
            var x = this.WorldToLocal(panelPosition).x;
            return view.SnapToFrame(TimeTick.Max(TimeTick.Zero, view.ViewState.Axis.PixelToTime(x)));
        }
    }
}
