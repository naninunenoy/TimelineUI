using System;
using System.Collections.Generic;

namespace TimelineUI.Editing
{
    /// <summary>Move items by <see cref="Delta"/> from the position they had when the edit began.</summary>
    public sealed class MoveItems : EditOperation
    {
        public IReadOnlyList<string> Ids { get; }
        public TimeTick Delta { get; }

        public MoveItems(IReadOnlyList<string> ids, TimeTick delta)
        {
            Ids = ids ?? throw new ArgumentNullException(nameof(ids));
            Delta = delta;
        }
    }
}
