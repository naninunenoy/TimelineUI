using System;
using System.Collections.Generic;

namespace TimelineUI.Model
{
    /// <summary>
    /// Change notification from the model to the UI. Edits, undo/redo and reloads all arrive through this.
    /// </summary>
    public sealed class ModelChange
    {
        static readonly string[] None = Array.Empty<string>();

        /// <summary>The whole model was replaced. Listeners should rebuild everything.</summary>
        public static readonly ModelChange Reset = new ModelChange(None, None, None, true);

        public IReadOnlyList<string> AddedIds { get; }
        public IReadOnlyList<string> RemovedIds { get; }
        public IReadOnlyList<string> ModifiedIds { get; }
        public bool IsReset { get; }

        public bool IsEmpty => !IsReset && AddedIds.Count == 0 && RemovedIds.Count == 0 && ModifiedIds.Count == 0;

        public ModelChange(IReadOnlyList<string> addedIds, IReadOnlyList<string> removedIds, IReadOnlyList<string> modifiedIds)
            : this(addedIds, removedIds, modifiedIds, false)
        {
        }

        ModelChange(IReadOnlyList<string> addedIds, IReadOnlyList<string> removedIds, IReadOnlyList<string> modifiedIds, bool isReset)
        {
            AddedIds = addedIds ?? None;
            RemovedIds = removedIds ?? None;
            ModifiedIds = modifiedIds ?? None;
            IsReset = isReset;
        }

        public static ModelChange Modified(IReadOnlyList<string> ids) => new ModelChange(None, None, ids);

        /// <summary>Merges two changes into one. Either argument may be null.</summary>
        public static ModelChange Combine(ModelChange a, ModelChange b)
        {
            if (a == null) return b;
            if (b == null) return a;
            if (a.IsReset || b.IsReset) return Reset;
            return new ModelChange(Union(a.AddedIds, b.AddedIds), Union(a.RemovedIds, b.RemovedIds), Union(a.ModifiedIds, b.ModifiedIds));
        }

        static IReadOnlyList<string> Union(IReadOnlyList<string> a, IReadOnlyList<string> b)
        {
            if (b.Count == 0) return a;
            if (a.Count == 0) return b;
            var set = new HashSet<string>(a);
            var result = new List<string>(a);
            foreach (var id in b)
            {
                if (set.Add(id)) result.Add(id);
            }
            return result;
        }
    }
}
