using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace TimelineUI.View
{
    /// <summary>
    /// Edits one value in the <see cref="ItemInspector"/>. It never writes the item: it reports
    /// <see cref="ValueChanged"/>, and the inspector turns that into an edit operation.
    /// </summary>
    /// <remarks>Register your own in a <see cref="FieldEditorRegistry"/> for value types it does not know.</remarks>
    public abstract class FieldEditor
    {
        public const float LabelWidth = 90;

        public abstract VisualElement Element { get; }

        /// <summary>Shows <paramref name="value"/> without raising <see cref="ValueChanged"/>.</summary>
        public abstract void SetValueWithoutNotify(object value);

        /// <summary>Raised with the new value (of the field's type) when the user changes it.</summary>
        public event Action<object> ValueChanged;

        protected void RaiseValueChanged(object value) => ValueChanged?.Invoke(value);

        /// <summary>Gives the label a fixed width, so that the fields line up.</summary>
        public static void AlignLabel(Label label)
        {
            label.style.minWidth = LabelWidth;
            label.style.width = LabelWidth;
        }
    }

    /// <summary>A <see cref="FieldEditor"/> around a UI Toolkit field, with optional conversions to and from the item's value.</summary>
    public sealed class BaseFieldEditor<TField> : FieldEditor
    {
        readonly BaseField<TField> field;
        readonly Func<object, TField> toField;
        readonly Func<TField, object> fromField;

        public BaseFieldEditor(BaseField<TField> field, Func<object, TField> toField = null, Func<TField, object> fromField = null)
        {
            this.field = field ?? throw new ArgumentNullException(nameof(field));
            this.toField = toField ?? (value => (TField)value);
            this.fromField = fromField ?? (value => value);
            AlignLabel(field.labelElement);
            field.RegisterValueChangedCallback(e => RaiseValueChanged(this.fromField(e.newValue)));
        }

        public override VisualElement Element => field;

        public override void SetValueWithoutNotify(object value) => field.SetValueWithoutNotify(toField(value));
    }

    /// <summary>Shows a value it cannot edit as text.</summary>
    public sealed class ReadOnlyFieldEditor : FieldEditor
    {
        readonly TextField field;

        public ReadOnlyFieldEditor(string label)
        {
            field = new TextField(label) { isReadOnly = true };
            AlignLabel(field.labelElement);
            field.SetEnabled(false);
        }

        public override VisualElement Element => field;

        public override void SetValueWithoutNotify(object value) => field.SetValueWithoutNotify(value?.ToString() ?? "(null)");
    }

    /// <summary>A color as a swatch and RGBA sliders: UI Toolkit has no color field outside the editor.</summary>
    public sealed class ColorFieldEditor : FieldEditor
    {
        static readonly string[] ChannelNames = { "R", "G", "B", "A" };

        readonly VisualElement root;
        readonly VisualElement swatch;
        readonly Slider[] channels = new Slider[4];
        Color color;

        public ColorFieldEditor(string label)
        {
            root = new VisualElement();
            var header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            var title = new Label(label);
            AlignLabel(title);
            title.style.marginLeft = 3;
            swatch = new VisualElement();
            swatch.style.flexGrow = 1;
            swatch.style.height = 14;
            swatch.style.marginRight = 3;
            header.Add(title);
            header.Add(swatch);
            root.Add(header);

            for (var i = 0; i < channels.Length; i++)
            {
                var channel = i;
                var slider = new Slider(ChannelNames[i], 0, 1) { showInputField = true };
                slider.labelElement.style.minWidth = 16;
                slider.labelElement.style.width = 16;
                slider.style.marginLeft = 16;
                slider.RegisterValueChangedCallback(e =>
                {
                    color[channel] = e.newValue;
                    swatch.style.backgroundColor = color;
                    RaiseValueChanged(color);
                });
                channels[i] = slider;
                root.Add(slider);
            }
        }

        public override VisualElement Element => root;

        public override void SetValueWithoutNotify(object value)
        {
            color = (Color)value;
            for (var i = 0; i < channels.Length; i++) channels[i].SetValueWithoutNotify(color[i]);
            swatch.style.backgroundColor = color;
        }
    }
}
