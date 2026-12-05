using System;
using System.Collections.Generic;
using TimelineUI.Editing;
using TimelineUI.Model;
using UnityEngine;
using UnityEngine.UIElements;

namespace TimelineUI.View
{
    /// <summary>
    /// The timeline UI. It reads the model through <see cref="ITimelineModelSource"/> and reports
    /// edits through <see cref="ITimelineEvents"/>; it never changes the model itself.
    /// </summary>
    public sealed class TimelineView : VisualElement, ITimelineEvents
    {
        public const float TrackHeight = 32f;
        public const float HeaderWidth = 120f;

        static readonly Color BackgroundColor = new Color(0.16f, 0.16f, 0.16f);
        static readonly Color HeaderColor = new Color(0.20f, 0.20f, 0.20f);
        static readonly Color LineColor = new Color(0.10f, 0.10f, 0.10f);
        static readonly Color PlayheadColor = new Color(0.95f, 0.30f, 0.25f);

        readonly VisualElement tracks;
        readonly VisualElement playhead;
        readonly Dictionary<string, ClipElement> clipElements = new Dictionary<string, ClipElement>();

        ITimelineModelSource modelSource;
        ClipDragManipulator activeDrag;

        public event Action<EditOperation> EditBegan;
        public event Action<EditOperation> EditUpdated;
        public event Action<EditOperation> EditCommitted;
        public event Action<EditOperation> EditCanceled;
        public event Action UndoRequested;
        public event Action RedoRequested;

        public TimelineViewState ViewState { get; }

        public TimelineView(TimelineViewState viewState)
        {
            ViewState = viewState ?? throw new ArgumentNullException(nameof(viewState));
            name = "timeline-view";
            focusable = true;
            style.flexGrow = 1;
            style.overflow = Overflow.Hidden;
            style.backgroundColor = BackgroundColor;

            tracks = new VisualElement { name = "tracks" };
            tracks.style.flexGrow = 1;
            Add(tracks);

            playhead = new VisualElement { name = "playhead", pickingMode = PickingMode.Ignore };
            playhead.style.position = Position.Absolute;
            playhead.style.top = 0;
            playhead.style.bottom = 0;
            playhead.style.width = 2;
            playhead.style.marginLeft = -1;
            playhead.style.backgroundColor = PlayheadColor;
            Add(playhead);

            RegisterCallback<PointerDownEvent>(_ => Focus());
            RegisterCallback<KeyDownEvent>(OnKeyDown);
            RegisterCallback<AttachToPanelEvent>(_ => ViewState.Changed += OnViewStateChanged);
            RegisterCallback<DetachFromPanelEvent>(_ => ViewState.Changed -= OnViewStateChanged);
        }

        public void SetModelSource(ITimelineModelSource source)
        {
            if (modelSource != null) modelSource.Changed -= OnModelChanged;
            modelSource = source;
            if (modelSource != null) modelSource.Changed += OnModelChanged;
            Rebuild();
        }

        internal void OnDragBegan(ClipDragManipulator drag, EditOperation operation)
        {
            activeDrag = drag;
            EditBegan?.Invoke(operation);
        }

        internal void OnDragUpdated(EditOperation operation) => EditUpdated?.Invoke(operation);

        internal void OnDragCommitted(ClipDragManipulator drag, EditOperation operation)
        {
            if (activeDrag == drag) activeDrag = null;
            EditCommitted?.Invoke(operation);
        }

        internal void OnDragCanceled(ClipDragManipulator drag, EditOperation operation)
        {
            if (activeDrag == drag) activeDrag = null;
            EditCanceled?.Invoke(operation);
        }

        void OnKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Escape && activeDrag != null)
            {
                activeDrag.Cancel();
                evt.StopPropagation();
                return;
            }
            // Undo/redo in the middle of a drag would leave the drag without an edit to commit.
            if (!evt.actionKey || activeDrag != null) return;
            if (evt.keyCode == KeyCode.Z)
            {
                if (evt.shiftKey) RedoRequested?.Invoke();
                else UndoRequested?.Invoke();
                evt.StopPropagation();
            }
            else if (evt.keyCode == KeyCode.Y)
            {
                RedoRequested?.Invoke();
                evt.StopPropagation();
            }
        }

        void OnModelChanged(ModelChange change)
        {
            if (change.IsReset || change.AddedIds.Count > 0 || change.RemovedIds.Count > 0)
            {
                Rebuild();
                return;
            }
            foreach (var id in change.ModifiedIds)
            {
                if (!clipElements.ContainsKey(id))
                {
                    // Not a clip (a track or the sequence): rebuild until finer updates are needed.
                    Rebuild();
                    return;
                }
            }
            foreach (var id in change.ModifiedIds) RefreshClip(id);
        }

        void OnViewStateChanged()
        {
            foreach (var id in clipElements.Keys) RefreshClip(id);
            RefreshPlayhead();
        }

        void Rebuild()
        {
            activeDrag?.Cancel();
            tracks.Clear();
            clipElements.Clear();

            var sequence = modelSource?.Current;
            if (sequence != null)
            {
                foreach (var track in sequence.Tracks) tracks.Add(CreateTrackRow(track));
            }
            RefreshPlayhead();
        }

        VisualElement CreateTrackRow(Track track)
        {
            var row = new VisualElement { name = "track" };
            row.style.flexDirection = FlexDirection.Row;
            row.style.height = TrackHeight;
            row.style.borderBottomWidth = 1;
            row.style.borderBottomColor = LineColor;

            var header = new Label(track.Name) { name = "track-header" };
            header.style.width = HeaderWidth;
            header.style.flexShrink = 0;
            header.style.paddingLeft = 6;
            header.style.unityTextAlign = TextAnchor.MiddleLeft;
            header.style.color = Color.white;
            header.style.backgroundColor = HeaderColor;
            header.style.borderRightWidth = 1;
            header.style.borderRightColor = LineColor;
            row.Add(header);

            var lane = new VisualElement { name = "track-lane" };
            lane.style.flexGrow = 1;
            lane.style.overflow = Overflow.Hidden;
            row.Add(lane);

            // Only clip tracks exist so far. Add a registration mechanism with the second track type
            // instead of branching on types here.
            if (track is ClipTrack clipTrack)
            {
                foreach (var clip in clipTrack.Clips)
                {
                    var element = new ClipElement(clip.Id);
                    if (!track.Locked) element.AddManipulator(new ClipDragManipulator(this, element));
                    lane.Add(element);
                    clipElements[clip.Id] = element;
                    RefreshClip(clip.Id);
                }
            }
            return row;
        }

        void RefreshClip(string clipId)
        {
            if (!clipElements.TryGetValue(clipId, out var element)) return;
            var sequence = modelSource?.Current;
            if (sequence == null || !sequence.TryFindClip(clipId, out _, out var clip)) return;

            var axis = ViewState.Axis;
            element.style.left = axis.TimeToPixel(clip.Start);
            element.style.width = Mathf.Max(axis.DurationToPixels(clip.Length), 2f);
            element.Text = clip.Name;
        }

        void RefreshPlayhead()
        {
            var x = ViewState.Axis.TimeToPixel(ViewState.Playhead);
            playhead.style.left = HeaderWidth + x;
            playhead.style.display = x >= 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
