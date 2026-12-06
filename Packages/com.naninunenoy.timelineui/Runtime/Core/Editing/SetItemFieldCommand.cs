using System;
using TimelineUI.Model;

namespace TimelineUI.Editing
{
    public sealed class SetItemFieldCommand : ICommand
    {
        readonly string itemId;
        readonly string fieldName;
        readonly object oldValue;
        readonly object newValue;

        SetItemFieldCommand(string itemId, string fieldName, object oldValue, object newValue)
        {
            this.itemId = itemId;
            this.fieldName = fieldName;
            this.oldValue = oldValue;
            this.newValue = newValue;
        }

        /// <summary>
        /// Creates a command from the current state of <paramref name="sequence"/>.
        /// Returns null if the item is missing or on a locked track, or the value would not change.
        /// </summary>
        /// <exception cref="ArgumentException">The item has no such field, or the value does not fit it.</exception>
        public static ICommand Create(Sequence sequence, SetItemField operation)
        {
            if (!sequence.TryFindItem(operation.ItemId, out var track, out TrackItem item) || track.Locked) return null;
            var field = ItemField.Find(item.GetType(), operation.FieldName)
                ?? throw new ArgumentException($"{item.GetType().Name} has no editable field {operation.FieldName}.", nameof(operation));
            if (!field.Accepts(operation.Value))
            {
                throw new ArgumentException($"{field.Name} takes a {field.ValueType.Name}, not {operation.Value?.GetType().Name ?? "null"}.", nameof(operation));
            }
            var oldValue = field.GetValue(item);
            if (Equals(oldValue, operation.Value)) return null;
            return new SetItemFieldCommand(item.Id, field.Name, oldValue, operation.Value);
        }

        public ModelChange Execute(Sequence sequence) => Apply(sequence, newValue);

        public ModelChange Undo(Sequence sequence) => Apply(sequence, oldValue);

        ModelChange Apply(Sequence sequence, object value)
        {
            if (!sequence.TryFindItem(itemId, out _, out TrackItem item)) return null;
            ItemField.Find(item.GetType(), fieldName)?.SetValue(item, value);
            return ModelChange.Modified(new[] { itemId });
        }
    }
}
