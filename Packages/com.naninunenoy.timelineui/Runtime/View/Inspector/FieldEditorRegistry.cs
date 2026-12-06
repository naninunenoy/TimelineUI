using System;
using System.Collections.Generic;
using TimelineUI.Model;
using UnityEngine;
using UnityEngine.UIElements;

namespace TimelineUI.View
{
    /// <summary>Which <see cref="FieldEditor"/> the <see cref="ItemInspector"/> uses for each value type.</summary>
    public sealed class FieldEditorRegistry
    {
        readonly Dictionary<Type, Func<ItemField, FieldEditor>> factories = new Dictionary<Type, Func<ItemField, FieldEditor>>();

        /// <summary>
        /// Editors for float, double, int, long, bool, string, enums, <see cref="TimeTick"/> (in seconds),
        /// <see cref="Color"/>, <see cref="Vector2"/>, <see cref="Vector3"/> and <see cref="Vector4"/>.
        /// </summary>
        public static FieldEditorRegistry CreateDefault()
        {
            var registry = new FieldEditorRegistry();
            // Text input commits on Enter or when it loses focus, so typing a number is one edit.
            registry.Register<float>(f => new BaseFieldEditor<float>(new FloatField(f.DisplayName) { isDelayed = true }));
            registry.Register<double>(f => new BaseFieldEditor<double>(new DoubleField(f.DisplayName) { isDelayed = true }));
            registry.Register<int>(f => new BaseFieldEditor<int>(new IntegerField(f.DisplayName) { isDelayed = true }));
            registry.Register<long>(f => new BaseFieldEditor<long>(new LongField(f.DisplayName) { isDelayed = true }));
            registry.Register<string>(f => new BaseFieldEditor<string>(new TextField(f.DisplayName) { isDelayed = true }, v => (string)v ?? ""));
            registry.Register<bool>(f => new BaseFieldEditor<bool>(new Toggle(f.DisplayName)));
            registry.Register<TimeTick>(f => new BaseFieldEditor<double>(
                new DoubleField(f.DisplayName + " (s)") { isDelayed = true },
                v => TimeConversion.ToSeconds((TimeTick)v),
                seconds => TimeConversion.FromSeconds(seconds)));
            registry.Register<Color>(f => new ColorFieldEditor(f.DisplayName));
            registry.Register<Vector2>(f => new BaseFieldEditor<Vector2>(Delayed(new Vector2Field(f.DisplayName))));
            registry.Register<Vector3>(f => new BaseFieldEditor<Vector3>(Delayed(new Vector3Field(f.DisplayName))));
            registry.Register<Vector4>(f => new BaseFieldEditor<Vector4>(Delayed(new Vector4Field(f.DisplayName))));
            return registry;
        }

        public void Register(Type valueType, Func<ItemField, FieldEditor> factory)
        {
            if (valueType == null) throw new ArgumentNullException(nameof(valueType));
            factories[valueType] = factory ?? throw new ArgumentNullException(nameof(factory));
        }

        public void Register<TValue>(Func<ItemField, FieldEditor> factory) => Register(typeof(TValue), factory);

        /// <summary>True if <see cref="Create"/> gives an editor for <paramref name="valueType"/>. Enums always have one.</summary>
        public bool CanEdit(Type valueType) => valueType != null && (factories.ContainsKey(valueType) || valueType.IsEnum);

        /// <summary>An editor for <paramref name="field"/>, or null if its type has none.</summary>
        public FieldEditor Create(ItemField field)
        {
            if (field == null) throw new ArgumentNullException(nameof(field));
            if (factories.TryGetValue(field.ValueType, out var factory)) return factory(field);
            if (field.ValueType.IsEnum)
            {
                var initial = (Enum)Activator.CreateInstance(field.ValueType);
                return new BaseFieldEditor<Enum>(new EnumField(field.DisplayName, initial));
            }
            return null;
        }

        static T Delayed<T>(T field) where T : VisualElement
        {
            field.Query<FloatField>().ForEach(component => component.isDelayed = true);
            return field;
        }
    }
}
