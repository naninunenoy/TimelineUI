using System;
using System.Collections.Generic;
using System.Linq;
using TimelineUI.Editing;
using TimelineUI.Model;
using UnityEngine;
using UnityEngine.UIElements;

namespace TimelineUI.View
{
    // Pointer, keyboard and wheel input.
    public sealed partial class TimelineView
    {
        const float RubberBandThreshold = 3f;
        const float WheelScrollPixels = 20f;
        const double ZoomStep = 1.2;

        sealed class ItemDrag
        {
            public ItemDragManipulator Manipulator;
            public string[] Ids;
            public TimeTick AnchorTime;
            public readonly List<TimeTick> MovingPoints = new List<TimeTick>();
            public readonly List<TimeTick> Targets = new List<TimeTick>();
            public MoveItems Current;
        }

        sealed class RubberBand
        {
            public int PointerId;
            public Vector2 Start;
            public bool Started;
            public HashSet<string> BaseSelection;
        }

        ItemDrag itemDrag;
        RubberBand rubberBand;

        // ---- Item selection and dragging (called by ItemDragManipulator) ----

        /// <summary>Updates the selection for a press on an item. Returns false if the item must not be dragged.</summary>
        internal bool OnItemPressed(string id, bool additive, out bool selectOnRelease)
        {
            selectOnRelease = false;
            if (additive)
            {
                if (ViewState.IsSelected(id))
                {
                    if (ViewState.Deselect(new[] { id })) SelectionChanged?.Invoke(ViewState.SelectedIds);
                    return false;
                }
                SetSelection(ViewState.SelectedIds.Append(id));
                return true;
            }
            if (!ViewState.IsSelected(id))
            {
                SetSelection(new[] { id });
                return true;
            }
            // Keep a multi-selection so it can be dragged; a plain click selects only this item on release.
            selectOnRelease = ViewState.SelectedIds.Count > 1;
            return true;
        }

        internal void SelectOnly(string id) => SetSelection(new[] { id });

        internal void BeginItemDrag(ItemDragManipulator manipulator, string anchorId)
        {
            var sequence = Sequence;
            if (sequence == null) return;

            var drag = new ItemDrag { Manipulator = manipulator, Ids = ViewState.SelectedIds.ToArray() };
            if (sequence.TryFindItem(anchorId, out _, out TrackItem anchor)) drag.AnchorTime = anchor.Time;
            foreach (var id in drag.Ids)
            {
                if (!sequence.TryFindItem(id, out _, out TrackItem item)) continue;
                drag.MovingPoints.Add(item.Time);
                if (item.Duration > TimeTick.Zero) drag.MovingPoints.Add(item.Time + item.Duration);
            }
            CollectSnapTargets(sequence, new HashSet<string>(drag.Ids), drag.Targets);

            itemDrag = drag;
            drag.Current = new MoveItems(drag.Ids, TimeTick.Zero);
            EditBegan?.Invoke(drag.Current);
        }

        internal void UpdateItemDrag(float deltaPixels)
        {
            var drag = itemDrag;
            if (drag == null) return;
            var axis = ViewState.Axis;
            var snap = ViewState.Snap;
            var delta = axis.PixelsToDuration(deltaPixels);
            var snapped = false;
            if (snap.Enabled)
            {
                if (Snapper.TrySnapDelta(delta, drag.MovingPoints, drag.Targets, axis, snap.ThresholdPixels, out var snappedDelta, out var target))
                {
                    delta = snappedDelta;
                    snapped = true;
                    snapLine.style.left = axis.TimeToPixel(target);
                    snapLine.style.display = DisplayStyle.Flex;
                }
                else if (snap.ToFrames)
                {
                    delta = TimeConversion.SnapToFrame(drag.AnchorTime + delta, FrameRate) - drag.AnchorTime;
                }
            }
            if (!snapped) snapLine.style.display = DisplayStyle.None;

            drag.Current = new MoveItems(drag.Ids, delta);
            EditUpdated?.Invoke(drag.Current);
        }

        internal void CommitItemDrag(ItemDragManipulator manipulator) => EndItemDrag(manipulator, true);

        internal void CancelItemDrag(ItemDragManipulator manipulator) => EndItemDrag(manipulator, false);

        void EndItemDrag(ItemDragManipulator manipulator, bool commit)
        {
            var drag = itemDrag;
            if (drag == null || drag.Manipulator != manipulator) return;
            itemDrag = null;
            snapLine.style.display = DisplayStyle.None;
            if (commit) EditCommitted?.Invoke(drag.Current);
            else EditCanceled?.Invoke(drag.Current);
        }

        void CollectSnapTargets(Sequence sequence, HashSet<string> exclude, List<TimeTick> targets)
        {
            var snap = ViewState.Snap;
            targets.Clear();
            if (!snap.Enabled) return;
            if (snap.ToItems)
            {
                foreach (var track in sequence.Tracks)
                {
                    foreach (var item in track.Items)
                    {
                        if (exclude.Contains(item.Id)) continue;
                        targets.Add(item.Time);
                        if (item.Duration > TimeTick.Zero) targets.Add(item.Time + item.Duration);
                    }
                }
            }
            if (snap.ToPlayhead) targets.Add(ViewState.Playhead);
            if (snap.ToLoopRange && ViewState.LoopRange is TimeRange loop)
            {
                targets.Add(loop.Start);
                targets.Add(loop.End);
            }
            targets.Sort();
        }

        // ---- Rubber band selection and double-click on empty lane space ----

        void OnBodyPointerDown(PointerDownEvent evt)
        {
            if (evt.button != 0 || rubberBand != null) return;
            var local = body.WorldToLocal(evt.position);
            if (local.x < HeaderWidth) return;
            Focus();

            if (evt.clickCount == 2)
            {
                AddItemAt(local);
                evt.StopPropagation();
                return;
            }

            var additive = evt.shiftKey || evt.actionKey;
            rubberBand = new RubberBand
            {
                PointerId = evt.pointerId,
                Start = local,
                BaseSelection = additive ? new HashSet<string>(ViewState.SelectedIds) : new HashSet<string>(),
            };
            if (!additive) SetSelection(null);
            body.CapturePointer(evt.pointerId);
            evt.StopPropagation();
        }

        void OnBodyPointerMove(PointerMoveEvent evt)
        {
            var band = rubberBand;
            if (band == null || evt.pointerId != band.PointerId) return;
            var local = (Vector2)body.WorldToLocal(evt.position);
            if (!band.Started && Vector2.Distance(local, band.Start) < RubberBandThreshold) return;
            band.Started = true;

            var min = Vector2.Min(band.Start, local);
            var max = Vector2.Max(band.Start, local);
            rubberBandElement.style.display = DisplayStyle.Flex;
            rubberBandElement.style.left = min.x - HeaderWidth;
            rubberBandElement.style.top = min.y + TimeRuler.Height;
            rubberBandElement.style.width = max.x - min.x;
            rubberBandElement.style.height = max.y - min.y;

            var axis = ViewState.Axis;
            var start = axis.PixelToTime(min.x - HeaderWidth);
            var end = axis.PixelToTime(max.x - HeaderWidth);
            var firstRow = Mathf.FloorToInt((min.y + ViewState.ScrollY) / TrackHeight);
            var lastRow = Mathf.FloorToInt((max.y + ViewState.ScrollY) / TrackHeight);
            var selection = new HashSet<string>(band.BaseSelection);
            for (var row = Math.Max(0, firstRow); row <= lastRow && row < rows.Count; row++)
            {
                rows[row]?.CollectItemsInRange(start, end, selection);
            }
            SetSelection(selection);
            evt.StopPropagation();
        }

        void OnBodyPointerUp(PointerUpEvent evt)
        {
            if (rubberBand == null || evt.pointerId != rubberBand.PointerId) return;
            var id = rubberBand.PointerId;
            EndRubberBand();
            if (body.HasPointerCapture(id)) body.ReleasePointer(id);
            evt.StopPropagation();
        }

        void EndRubberBand()
        {
            rubberBand = null;
            rubberBandElement.style.display = DisplayStyle.None;
        }

        void AddItemAt(Vector2 bodyPosition)
        {
            var row = Mathf.FloorToInt((bodyPosition.y + ViewState.ScrollY) / TrackHeight);
            if (row < 0 || row >= rows.Count || rows[row] == null) return;
            var time = SnapToFrame(TimeTick.Max(TimeTick.Zero, ViewState.Axis.PixelToTime(bodyPosition.x - HeaderWidth)));
            var operation = rows[row].CreateAddOperation(time);
            if (operation == null) return;
            EditCommitted?.Invoke(operation);
            if (operation is AddItem add) SelectExisting(new[] { add.NewId });
        }

        // ---- Keyboard ----

        void OnKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.None) return;
            if (itemDrag != null)
            {
                // Only Escape during a drag: other edits would leave the drag without an edit to commit.
                if (evt.keyCode == KeyCode.Escape) itemDrag.Manipulator.Cancel();
                evt.StopPropagation();
                return;
            }

            var action = evt.actionKey;
            var shift = evt.shiftKey;
            switch (evt.keyCode)
            {
                case KeyCode.Z when action:
                    if (shift) RequestRedo();
                    else RequestUndo();
                    break;
                case KeyCode.Y when action:
                    RequestRedo();
                    break;
                case KeyCode.A when action:
                    SelectAll();
                    break;
                case KeyCode.C when action:
                    CopySelection();
                    break;
                case KeyCode.X when action:
                    CutSelection();
                    break;
                case KeyCode.V when action:
                    PasteAtPlayhead();
                    break;
                case KeyCode.Delete:
                case KeyCode.Backspace:
                    DeleteSelection();
                    break;
                case KeyCode.Escape:
                    ClearSelection();
                    break;
                case KeyCode.Space:
                    TogglePlay();
                    break;
                case KeyCode.LeftArrow:
                    StepFrames(shift ? -10 : -1);
                    break;
                case KeyCode.RightArrow:
                    StepFrames(shift ? 10 : 1);
                    break;
                case KeyCode.Home:
                    ScrubTo(TimeTick.Zero);
                    break;
                case KeyCode.End:
                    ScrubTo(Sequence?.Duration ?? TimeTick.Zero);
                    break;
                case KeyCode.I when !action:
                    SetLoopStartAtPlayhead();
                    break;
                case KeyCode.O when !action:
                    SetLoopEndAtPlayhead();
                    break;
                case KeyCode.L when !action:
                    ViewState.LoopEnabled = !ViewState.LoopEnabled;
                    break;
                default:
                    return;
            }
            evt.StopPropagation();
        }

        // ---- Wheel: zoom, Shift (or a horizontal swipe) for time scroll, Ctrl/Cmd for vertical scroll ----

        void OnWheel(WheelEvent evt)
        {
            var delta = evt.delta;
            var axis = ViewState.Axis;
            if (evt.shiftKey || Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
            {
                var amount = (Mathf.Abs(delta.x) > 0 ? delta.x : delta.y) * WheelScrollPixels;
                ViewState.ScrollTime += axis.PixelsToDuration(amount);
            }
            else if (evt.actionKey)
            {
                ViewState.ScrollY = Mathf.Clamp(ViewState.ScrollY + delta.y * WheelScrollPixels, 0, MaxScrollY);
            }
            else if (delta.y != 0)
            {
                // Zoom around the time under the pointer: wheel up zooms in.
                var x = body.WorldToLocal(evt.mousePosition).x - HeaderWidth;
                var anchor = axis.PixelToTime(x);
                var pixelsPerSecond = ViewState.PixelsPerSecond * (delta.y > 0 ? 1 / ZoomStep : ZoomStep);
                pixelsPerSecond = Math.Max(TimelineViewState.MinPixelsPerSecond, Math.Min(TimelineViewState.MaxPixelsPerSecond, pixelsPerSecond));
                ViewState.SetAxis(pixelsPerSecond, anchor - TimeConversion.FromSeconds(x / pixelsPerSecond));
            }
            evt.StopPropagation();
        }
    }
}
