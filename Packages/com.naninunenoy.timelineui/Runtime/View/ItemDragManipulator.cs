using UnityEngine;
using UnityEngine.UIElements;

namespace TimelineUI.View
{
    /// <summary>
    /// Selection by click and moving by drag for any item element. It does not move the element itself:
    /// the view issues MoveItems and the element follows the model through ModelChange.
    /// </summary>
    sealed class ItemDragManipulator : PointerManipulator
    {
        const float DragThreshold = 3f;

        readonly TimelineView view;
        readonly TrackItemElement element;

        int pointerId = PointerId.invalidPointerId;
        float startX;
        bool dragging;
        bool selectOnRelease;

        public ItemDragManipulator(TimelineView view, TrackItemElement element)
        {
            this.view = view;
            this.element = element;
            activators.Add(new ManipulatorActivationFilter { button = MouseButton.LeftMouse });
            activators.Add(new ManipulatorActivationFilter { button = MouseButton.LeftMouse, modifiers = EventModifiers.Shift });
            activators.Add(new ManipulatorActivationFilter { button = MouseButton.LeftMouse, modifiers = EventModifiers.Control });
            activators.Add(new ManipulatorActivationFilter { button = MouseButton.LeftMouse, modifiers = EventModifiers.Command });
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
            evt.StopPropagation();
            view.Focus();
            var additive = evt.shiftKey || evt.actionKey;
            if (!view.OnItemPressed(element.ItemId, additive, out selectOnRelease)) return;

            pointerId = evt.pointerId;
            startX = evt.position.x;
            dragging = false;
            target.CapturePointer(pointerId);
        }

        void OnPointerMove(PointerMoveEvent evt)
        {
            if (evt.pointerId != pointerId || !target.HasPointerCapture(pointerId)) return;
            var dx = evt.position.x - startX;
            if (!dragging)
            {
                if (Mathf.Abs(dx) < DragThreshold) return;
                dragging = true;
                selectOnRelease = false;
                view.BeginItemDrag(this, element.ItemId);
            }
            view.UpdateItemDrag(dx);
            evt.StopPropagation();
        }

        void OnPointerUp(PointerUpEvent evt)
        {
            if (evt.pointerId != pointerId || !CanStopManipulation(evt)) return;
            var wasDragging = dragging;
            var select = selectOnRelease;
            Release();
            if (wasDragging) view.CommitItemDrag(this);
            else if (select) view.SelectOnly(element.ItemId);
            evt.StopPropagation();
        }

        void OnPointerCaptureOut(PointerCaptureOutEvent evt) => Cancel();

        /// <summary>Ends the drag and restores the state before it began.</summary>
        public void Cancel()
        {
            if (pointerId == PointerId.invalidPointerId) return;
            var wasDragging = dragging;
            Release();
            if (wasDragging) view.CancelItemDrag(this);
        }

        void Release()
        {
            var id = pointerId;
            // Reset before releasing: ReleasePointer sends PointerCaptureOutEvent, which must be ignored here.
            pointerId = PointerId.invalidPointerId;
            dragging = false;
            selectOnRelease = false;
            if (target.HasPointerCapture(id)) target.ReleasePointer(id);
        }
    }
}
