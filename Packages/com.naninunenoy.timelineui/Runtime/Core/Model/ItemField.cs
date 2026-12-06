using System;
using System.Collections.Generic;
using System.Reflection;

namespace TimelineUI.Model
{
    /// <summary>Hides a field or property of a <see cref="TrackItem"/> subclass from the item inspector.</summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class HideInItemInspectorAttribute : Attribute
    {
    }

    /// <summary>
    /// A value of a <see cref="TrackItem"/> that the item inspector can edit: a public instance field
    /// (not readonly) or a property with a public getter and setter.
    /// </summary>
    /// <remarks>
    /// The members are found by reflection, here only, so that code generation can replace it later.
    /// Left out: the item's time (edited by dragging), members marked <see cref="HideInItemInspectorAttribute"/>,
    /// <see cref="NonSerializedAttribute"/> or UnityEngine's HideInInspector, and indexers.
    /// Order: base class members first; within a class, fields then properties, each in declaration order.
    /// </remarks>
    public sealed class ItemField
    {
        readonly FieldInfo field;
        readonly PropertyInfo property;

        /// <summary>The member name, as used by <see cref="Editing.SetItemField"/>.</summary>
        public string Name { get; }

        /// <summary>The name to show: "fadeIn" and "FadeIn" become "Fade In".</summary>
        public string DisplayName { get; }

        public Type ValueType { get; }

        ItemField(FieldInfo field)
        {
            this.field = field;
            Name = field.Name;
            ValueType = field.FieldType;
            DisplayName = Nicify(Name);
        }

        ItemField(PropertyInfo property)
        {
            this.property = property;
            Name = property.Name;
            ValueType = property.PropertyType;
            DisplayName = Nicify(Name);
        }

        public object GetValue(TrackItem item) => field != null ? field.GetValue(item) : property.GetValue(item);

        /// <exception cref="ArgumentException"><paramref name="value"/> is not a <see cref="ValueType"/>.</exception>
        public void SetValue(TrackItem item, object value)
        {
            if (!Accepts(value)) throw new ArgumentException($"{Name} takes a {ValueType.Name}, not {value?.GetType().Name ?? "null"}.", nameof(value));
            if (field != null) field.SetValue(item, value);
            else property.SetValue(item, value);
        }

        /// <summary>True if <paramref name="value"/> can be stored in this field.</summary>
        public bool Accepts(object value) =>
            value == null ? !ValueType.IsValueType || Nullable.GetUnderlyingType(ValueType) != null : ValueType.IsInstanceOfType(value);

        /// <summary>The editable members of <paramref name="itemType"/>.</summary>
        public static IReadOnlyList<ItemField> Of(Type itemType)
        {
            if (itemType == null) throw new ArgumentNullException(nameof(itemType));
            if (!typeof(TrackItem).IsAssignableFrom(itemType)) throw new ArgumentException($"{itemType.Name} is not a TrackItem.", nameof(itemType));

            var hierarchy = new List<Type>();
            for (var type = itemType; type != typeof(TrackItem); type = type.BaseType) hierarchy.Add(type);
            hierarchy.Reverse();

            var result = new List<ItemField>();
            var members = new List<MemberInfo>();
            foreach (var type in hierarchy)
            {
                members.Clear();
                const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
                members.AddRange(type.GetFields(flags));
                members.AddRange(type.GetProperties(flags));
                members.Sort((a, b) => a.MetadataToken.CompareTo(b.MetadataToken));
                foreach (var member in members)
                {
                    if (IsHidden(member)) continue;
                    if (member is FieldInfo f && !f.IsInitOnly && !f.IsLiteral) result.Add(new ItemField(f));
                    else if (member is PropertyInfo p && IsEditable(p)) result.Add(new ItemField(p));
                }
            }
            return result;
        }

        /// <summary>The editable member named <paramref name="name"/>, or null.</summary>
        public static ItemField Find(Type itemType, string name)
        {
            foreach (var field in Of(itemType))
            {
                if (field.Name == name) return field;
            }
            return null;
        }

        static bool IsEditable(PropertyInfo property) =>
            property.GetIndexParameters().Length == 0 &&
            property.GetGetMethod() != null &&
            property.GetSetMethod() != null &&
            // Overrides are listed once, where they are first declared.
            property.GetGetMethod().GetBaseDefinition().DeclaringType == property.DeclaringType;

        static bool IsHidden(MemberInfo member)
        {
            // The time of an item is edited on the timeline, by dragging.
            if (member.DeclaringType == typeof(Clip) && (member.Name == nameof(Clip.Start) || member.Name == nameof(Clip.Length))) return true;
            foreach (var attribute in member.GetCustomAttributes(true))
            {
                if (attribute is HideInItemInspectorAttribute || attribute is NonSerializedAttribute) return true;
                // UnityEngine.HideInInspector, without a reference to UnityEngine.
                if (attribute.GetType().FullName == "UnityEngine.HideInInspector") return true;
            }
            return false;
        }

        static string Nicify(string name)
        {
            var builder = new System.Text.StringBuilder(name.Length + 4);
            for (var i = 0; i < name.Length; i++)
            {
                var c = name[i];
                if (i == 0)
                {
                    builder.Append(char.ToUpperInvariant(c));
                    continue;
                }
                var previous = name[i - 1];
                var next = i + 1 < name.Length ? name[i + 1] : '\0';
                // A word starts at an upper case letter after a lower case one, or before a lower case one in an acronym ("UIScale").
                if (char.IsUpper(c) && (char.IsLower(previous) || (char.IsUpper(previous) && char.IsLower(next)))) builder.Append(' ');
                builder.Append(c);
            }
            return builder.ToString();
        }
    }
}
