using TimelineUI.Editing;
using UnityEngine;
using UnityEngine.UIElements;

namespace TimelineUI.View
{
    /// <summary>
    /// Turns a pointer drag on a clip into MoveItems operations. It does not move the element itself:
    /// the element follows the model through ModelChange.
    /// </summary>
    sealed class ClipDragManipulator : PointerManipulator
    {
        const float DragThreshold = 3f;

        readonly TimelineView view;
        readonly ClipElement clipElement;

        int pointerId = PointerId.invalidPointerId;
        float startX;
        bool dragging;
        MoveItems current;

        public ClipDragManipulator(TimelineView view, ClipElement clipElement)
        {
            this.view = view;
            this.clipElement = clipElement;
            activators.Add(new ManipulatorActivationFilter { button = MouseButton.LeftMouse });
        }

        protected override void RegisterCallbacksOnTarget()
        {
            target.RegisterCallback<PointerDownEvent>(OnPointerDown);
            target.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            target.RegisterCallback<PointerUpEvent>(OnPointerUp);
            target.RegisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<PointerDownEvent>(OnPointerDown);
            target.UnregisterCallback<PointerMoveEvent>(OnPointerMove);
            target.UnregisterCallback<PointerUpEvent>(OnPointerUp);
            target.UnregisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut);
        }

        void OnPointerDown(PointerDownEvent evt)
        {
            if (pointerId != PointerId.invalidPointerId || !CanStartManipulation(evt)) return;
            pointerId = evt.pointerId;
            startX = evt.position.x;
            dragging = false;
            target.CapturePointer(pointerId);
            view.Focus();
            evt.StopPropagation();
        }

        void OnPointerMove(PointerMoveEvent evt)
        {
            if (evt.pointerId != pointerId || !target.HasPointerCapture(pointerId)) return;
            var dx = evt.position.x - startX;
            if (!dragging)
            {
                if (Mathf.Abs(dx) < DragThreshold) return;
                dragging = true;
                current = new MoveItems(new[] { clipElement.ClipId }, TimeTick.Zero);
                clipElement.SetDragging(true);
                view.OnDragBegan(this, current);
            }
            current = new MoveItems(current.Ids, view.ViewState.Axis.PixelsToDuration(dx));
            view.OnDragUpdated(current);
            evt.StopPropagation();
        }

        void OnPointerUp(PointerUpEvent evt)
        {
            if (evt.pointerId != pointerId || !CanStopManipulation(evt)) return;
            var wasDragging = dragging;
            var operation = current;
            Release();
            if (wasDragging) view.OnDragCommitted(this, operation);
            evt.StopPropagation();
        }

        void OnPointerCaptureOut(PointerCaptureOutEvent evt)
        {
            Cancel();
        }

        /// <summary>Ends the drag and restores the state before it began.</summary>
        public void Cancel()
        {
            if (pointerId == PointerId.invalidPointerId) return;
            var wasDragging = dragging;
            var operation = current;
            Release();
            if (wasDragging) view.OnDragCanceled(this, operation);
        }

        void Release()
        {
            var id = pointerId;
            // Reset before releasing: ReleasePointer sends PointerCaptureOutEvent, which must be ignored here.
            pointerId = PointerId.invalidPointerId;
            dragging = false;
            current = null;
            clipElement.SetDragging(false);
            if (target.HasPointerCapture(id)) target.ReleasePointer(id);
        }
    }
}
