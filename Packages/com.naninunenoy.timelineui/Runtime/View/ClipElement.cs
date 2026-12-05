using UnityEngine;
using UnityEngine.UIElements;

namespace TimelineUI.View
{
    /// <summary>A clip on a lane. Holds only the clip id, never the clip object.</summary>
    public sealed class ClipElement : VisualElement
    {
        static readonly Color NormalColor = new Color(0.27f, 0.47f, 0.75f);
        static readonly Color DraggingColor = new Color(0.40f, 0.62f, 0.92f);

        readonly Label label;

        public string ClipId { get; }

        public ClipElement(string clipId)
        {
            ClipId = clipId;
            name = "clip";
            style.position = Position.Absolute;
            style.top = 3;
            style.bottom = 3;
            style.backgroundColor = NormalColor;
            SetRadius(3);
            style.overflow = Overflow.Hidden;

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

        public void SetDragging(bool dragging)
        {
            style.backgroundColor = dragging ? DraggingColor : NormalColor;
        }

        void SetRadius(float radius)
        {
            style.borderTopLeftRadius = radius;
            style.borderTopRightRadius = radius;
            style.borderBottomLeftRadius = radius;
            style.borderBottomRightRadius = radius;
        }
    }
}
