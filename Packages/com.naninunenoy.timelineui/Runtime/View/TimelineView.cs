using System;
using System.Collections.Generic;
using System.Linq;
using TimelineUI.Editing;
using TimelineUI.Model;
using TimelineUI.Tracks;
using UnityEngine;
using UnityEngine.UIElements;

namespace TimelineUI.View
{
    /// <summary>
    /// The timeline UI. It reads the model through <see cref="ITimelineModelSource"/>, keeps view-only state in
    /// <see cref="TimelineViewState"/> and reports edits and playback requests through <see cref="ITimelineEvents"/>.
    /// It never changes the model itself.
    /// </summary>
    public sealed partial class TimelineView : VisualElement, ITimelineEvents
    {
        public const float TrackHeight = 32f;
        public const float HeaderWidth = 140f;

        static readonly Color BackgroundColor = new Color(0.16f, 0.16f, 0.16f);
        static readonly Color HeaderColor = new Color(0.20f, 0.20f, 0.20f);
        static readonly Color LineColor = new Color(0.10f, 0.10f, 0.10f);
        static readonly Color TextColor = new Color(0.9f, 0.9f, 0.9f);
        static readonly Color PlayheadColor = new Color(0.95f, 0.30f, 0.25f);
        static readonly Color SnapLineColor = new Color(1f, 0.85f, 0.2f, 0.9f);
        static readonly Color LoopBandColor = new Color(0.3f, 0.6f, 1f, 0.08f);
        static readonly Color OutOfRangeColor = new Color(0f, 0f, 0f, 0.25f);
        static readonly Color RubberBandColor = new Color(0.4f, 0.6f, 1f, 0.15f);
        static readonly Color RubberBandBorderColor = new Color(0.5f, 0.7f, 1f, 0.8f);

        readonly TrackRegistry registry;
        readonly Label timeLabel;
        readonly TimeRuler ruler;
        readonly VisualElement body;
        readonly VisualElement tracks;
        readonly VisualElement overlay;
        readonly VisualElement outOfRange;
        readonly VisualElement loopBand;
        readonly VisualElement snapLine;
        readonly VisualElement playhead;
        readonly VisualElement rubberBandElement;

        // One entry per track row, null for a track type without a definition.
        readonly List<TrackLane> rows = new List<TrackLane>();
        readonly Dictionary<string, TrackLane> lanes = new Dictionary<string, TrackLane>();

        ITimelineModelSource modelSource;

        public event Action<EditOperation> EditBegan;
        public event Action<EditOperation> EditUpdated;
        public event Action<EditOperation> EditCommitted;
        public event Action<EditOperation> EditCanceled;
        public event Action UndoRequested;
        public event Action RedoRequested;
        public event Action<TimeTick> PlayheadScrubbed;
        public event Action PlayRequested;
        public event Action PauseRequested;
        public event Action<IReadOnlyCollection<string>> SelectionChanged;

        public TimelineViewState ViewState { get; }
        public TrackRegistry Registry => registry;
        public ITimelineModelSource ModelSource => modelSource;
        public Sequence Sequence => modelSource?.Current;
        public FrameRate FrameRate => Sequence?.FrameRate ?? FrameRate.Fps60;

        /// <summary>What Ctrl+C copied. Share one instance between views to copy across them.</summary>
        public ClipboardContent Clipboard { get; set; }

        public TimelineView(TimelineViewState viewState, TrackRegistry registry = null)
        {
            ViewState = viewState ?? throw new ArgumentNullException(nameof(viewState));
            this.registry = registry ?? TrackRegistry.CreateDefault();
            name = "timeline-view";
            focusable = true;
            style.flexGrow = 1;
            style.overflow = Overflow.Hidden;
            style.backgroundColor = BackgroundColor;

            var header = new VisualElement { name = "timeline-header" };
            header.style.flexDirection = FlexDirection.Row;
            header.style.height = TimeRuler.Height;
            header.style.flexShrink = 0;
            Add(header);

            timeLabel = new Label { name = "current-time", tooltip = "Click to change the time format" };
            timeLabel.style.width = HeaderWidth;
            timeLabel.style.flexShrink = 0;
            timeLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            timeLabel.style.color = TextColor;
            timeLabel.style.backgroundColor = HeaderColor;
            timeLabel.style.borderRightWidth = 1;
            timeLabel.style.borderRightColor = LineColor;
            timeLabel.RegisterCallback<PointerDownEvent>(_ => CycleTimeDisplayMode());
            header.Add(timeLabel);

            ruler = new TimeRuler(this);
            header.Add(ruler);

            body = new VisualElement { name = "timeline-body" };
            body.style.flexGrow = 1;
            body.style.overflow = Overflow.Hidden;
            Add(body);

            tracks = new VisualElement { name = "tracks" };
            tracks.style.position = Position.Absolute;
            tracks.style.left = 0;
            tracks.style.right = 0;
            body.Add(tracks);

            overlay = new VisualElement { name = "timeline-overlay", pickingMode = PickingMode.Ignore };
            overlay.style.position = Position.Absolute;
            overlay.style.left = HeaderWidth;
            overlay.style.top = 0;
            overlay.style.right = 0;
            overlay.style.bottom = 0;
            overlay.style.overflow = Overflow.Hidden;
            Add(overlay);

            outOfRange = CreateOverlayElement("out-of-range", OutOfRangeColor);
            outOfRange.style.top = TimeRuler.Height;
            outOfRange.style.bottom = 0;
            outOfRange.style.right = 0;

            loopBand = CreateOverlayElement("loop-band", LoopBandColor);
            loopBand.style.top = TimeRuler.Height;
            loopBand.style.bottom = 0;

            snapLine = CreateOverlayElement("snap-line", SnapLineColor);
            snapLine.style.top = 0;
            snapLine.style.bottom = 0;
            snapLine.style.width = 1;
            snapLine.style.display = DisplayStyle.None;

            playhead = CreateOverlayElement("playhead", PlayheadColor);
            playhead.style.top = 0;
            playhead.style.bottom = 0;
            playhead.style.width = 2;
            playhead.style.marginLeft = -1;

            rubberBandElement = CreateOverlayElement("rubber-band", RubberBandColor);
            rubberBandElement.style.borderTopWidth = 1;
            rubberBandElement.style.borderBottomWidth = 1;
            rubberBandElement.style.borderLeftWidth = 1;
            rubberBandElement.style.borderRightWidth = 1;
            rubberBandElement.style.borderTopColor = RubberBandBorderColor;
            rubberBandElement.style.borderBottomColor = RubberBandBorderColor;
            rubberBandElement.style.borderLeftColor = RubberBandBorderColor;
            rubberBandElement.style.borderRightColor = RubberBandBorderColor;
            rubberBandElement.style.display = DisplayStyle.None;

            RegisterCallback<KeyDownEvent>(OnKeyDown);
            RegisterCallback<WheelEvent>(OnWheel);
            RegisterCallback<PointerDownEvent>(_ => Focus());
            body.RegisterCallback<PointerDownEvent>(OnBodyPointerDown);
            body.RegisterCallback<PointerMoveEvent>(OnBodyPointerMove);
            body.RegisterCallback<PointerUpEvent>(OnBodyPointerUp);
            body.RegisterCallback<PointerCaptureOutEvent>(_ => EndRubberBand());
            body.RegisterCallback<GeometryChangedEvent>(_ => RefreshAll());
            RegisterCallback<AttachToPanelEvent>(_ => ViewState.Changed += OnViewStateChanged);
            RegisterCallback<DetachFromPanelEvent>(_ => ViewState.Changed -= OnViewStateChanged);
        }

        public void SetModelSource(ITimelineModelSource source)
        {
            if (modelSource != null) modelSource.Changed -= OnModelChanged;
            modelSource = source;
            if (modelSource != null) modelSource.Changed += OnModelChanged;
            SetSelection(null);
            Rebuild();
        }

        // ---- Model and view state changes ----

        void OnModelChanged(ModelChange change)
        {
            if (change.IsReset || TouchesTracks(change)) Rebuild();
            else SyncLanes();

            if (change.IsReset) SetSelection(null);
            else if (change.RemovedIds.Count > 0 && ViewState.Deselect(change.RemovedIds)) SelectionChanged?.Invoke(ViewState.SelectedIds);
            ruler.Refresh();
            RefreshOverlay();
        }

        bool TouchesTracks(ModelChange change)
        {
            var sequence = Sequence;
            bool IsTrackOrSequence(string id) =>
                lanes.ContainsKey(id) || sequence?.FindTrack(id) != null || id == sequence?.Id;
            return change.AddedIds.Any(IsTrackOrSequence)
                || change.RemovedIds.Any(IsTrackOrSequence)
                || change.ModifiedIds.Any(IsTrackOrSequence);
        }

        void OnViewStateChanged(ViewStateAspects aspects)
        {
            if ((aspects & ViewStateAspects.Axis) != 0)
            {
                SyncLanes();
                ruler.Refresh();
                RefreshOverlay();
            }
            if ((aspects & ViewStateAspects.ScrollY) != 0) tracks.style.top = -ViewState.ScrollY;
            if ((aspects & ViewStateAspects.Playhead) != 0)
            {
                RefreshPlayhead();
                RefreshTimeLabel();
                if (ViewState.IsPlaying) FollowPlayhead();
            }
            if ((aspects & ViewStateAspects.Selection) != 0)
            {
                foreach (var lane in lanes.Values) lane.RefreshSelection();
            }
            if ((aspects & ViewStateAspects.Loop) != 0)
            {
                ruler.MarkDirtyRepaint();
                RefreshOverlay();
            }
            if ((aspects & ViewStateAspects.Display) != 0)
            {
                ruler.Refresh();
                RefreshTimeLabel();
            }
        }

        /// <summary>Pages the view when the playhead leaves it during playback.</summary>
        void FollowPlayhead()
        {
            var width = LaneWidth;
            if (width <= 0) return;
            var x = ViewState.Axis.TimeToPixel(ViewState.Playhead);
            if (x < 0 || x > width) ViewState.ScrollTime = ViewState.Playhead;
        }

        void Rebuild()
        {
            itemDrag?.Manipulator.Cancel();
            tracks.Clear();
            rows.Clear();
            lanes.Clear();

            var sequence = Sequence;
            if (sequence != null)
            {
                foreach (var track in sequence.Tracks)
                {
                    TrackLane lane = null;
                    if (registry.TryGet(track.GetType(), out var definition)) lane = definition.CreateLane(this, track);
                    rows.Add(lane);
                    if (lane != null) lanes[track.Id] = lane;
                    tracks.Add(CreateRow(track, definition, lane));
                }
            }
            RefreshAll();
        }

        VisualElement CreateRow(Track track, TrackDefinition definition, TrackLane lane)
        {
            var row = new VisualElement { name = "track" };
            row.style.flexDirection = FlexDirection.Row;
            row.style.height = TrackHeight;
            row.style.borderBottomWidth = 1;
            row.style.borderBottomColor = LineColor;

            var text = track.Name;
            if (track.Muted) text += "  [M]";
            if (track.Locked) text += "  [L]";
            var header = new Label(text) { name = "track-header", tooltip = definition?.DisplayName ?? "Unsupported track type" };
            header.style.width = HeaderWidth;
            header.style.flexShrink = 0;
            header.style.paddingLeft = 8;
            header.style.unityTextAlign = TextAnchor.MiddleLeft;
            header.style.color = TextColor;
            header.style.backgroundColor = HeaderColor;
            header.style.borderRightWidth = 1;
            header.style.borderRightColor = LineColor;
            row.Add(header);

            if (lane != null)
            {
                row.Add(lane);
            }
            else
            {
                var placeholder = new Label("(unsupported track type)");
                placeholder.style.color = new Color(1, 1, 1, 0.4f);
                placeholder.style.unityTextAlign = TextAnchor.MiddleLeft;
                placeholder.style.paddingLeft = 8;
                row.Add(placeholder);
            }
            if (track.Muted) row.style.opacity = 0.5f;
            return row;
        }

        void RefreshAll()
        {
            ViewState.ScrollY = Mathf.Clamp(ViewState.ScrollY, 0, MaxScrollY);
            tracks.style.top = -ViewState.ScrollY;
            SyncLanes();
            ruler.Refresh();
            RefreshOverlay();
            RefreshTimeLabel();
        }

        void SyncLanes()
        {
            foreach (var lane in lanes.Values) lane.Sync();
        }

        void RefreshOverlay()
        {
            var axis = ViewState.Axis;
            RefreshPlayhead();

            if (Sequence != null)
            {
                outOfRange.style.display = DisplayStyle.Flex;
                outOfRange.style.left = Mathf.Max(0, axis.TimeToPixel(Sequence.Duration));
            }
            else
            {
                outOfRange.style.display = DisplayStyle.None;
            }

            if (ViewState.LoopEnabled && ViewState.LoopRange is TimeRange loop && !loop.IsEmpty)
            {
                var x0 = axis.TimeToPixel(loop.Start);
                loopBand.style.display = DisplayStyle.Flex;
                loopBand.style.left = x0;
                loopBand.style.width = axis.TimeToPixel(loop.End) - x0;
            }
            else
            {
                loopBand.style.display = DisplayStyle.None;
            }
        }

        void RefreshPlayhead()
        {
            var x = ViewState.Axis.TimeToPixel(ViewState.Playhead);
            playhead.style.left = x;
            playhead.style.display = x >= 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        void RefreshTimeLabel()
        {
            timeLabel.text = TimeConversion.Format(ViewState.Playhead, FrameRate, ViewState.TimeDisplayMode);
        }

        void CycleTimeDisplayMode()
        {
            var modes = (TimeDisplayMode[])Enum.GetValues(typeof(TimeDisplayMode));
            ViewState.TimeDisplayMode = modes[(Array.IndexOf(modes, ViewState.TimeDisplayMode) + 1) % modes.Length];
        }

        void SetSelection(IEnumerable<string> ids)
        {
            if (ViewState.SetSelection(ids)) SelectionChanged?.Invoke(ViewState.SelectedIds);
        }

        float LaneWidth => float.IsNaN(overlay.resolvedStyle.width) ? 0f : overlay.resolvedStyle.width;

        float BodyHeight => float.IsNaN(body.resolvedStyle.height) ? 0f : body.resolvedStyle.height;

        float MaxScrollY => Mathf.Max(0, rows.Count * TrackHeight - BodyHeight);

        VisualElement CreateOverlayElement(string elementName, Color color)
        {
            var element = new VisualElement { name = elementName, pickingMode = PickingMode.Ignore };
            element.style.position = Position.Absolute;
            element.style.backgroundColor = color;
            overlay.Add(element);
            return element;
        }
    }
}
