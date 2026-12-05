using System.Collections.Generic;
using TimelineUI.Model;

namespace TimelineUI.Editing
{
    public sealed class MoveItemsCommand : ICommand
    {
        readonly struct Move
        {
            public readonly string Id;
            public readonly TimeTick From;
            public readonly TimeTick To;

            public Move(string id, TimeTick from, TimeTick to)
            {
                Id = id;
                From = from;
                To = to;
            }
        }

        readonly Move[] moves;

        MoveItemsCommand(Move[] moves)
        {
            this.moves = moves;
        }

        /// <summary>
        /// Creates a command from the current state of <paramref name="sequence"/>.
        /// Items on locked tracks are skipped, and the delta is clamped so no item goes before zero.
        /// Returns null if nothing would change.
        /// </summary>
        public static ICommand Create(Sequence sequence, MoveItems operation)
        {
            var items = new List<ITrackItem>();
            var seen = new HashSet<string>();
            foreach (var id in operation.Ids)
            {
                if (!seen.Add(id)) continue;
                if (!sequence.TryFindItem(id, out var track, out ITrackItem item) || track.Locked) continue;
                items.Add(item);
            }
            if (items.Count == 0) return null;

            var minTime = TimeTick.MaxValue;
            foreach (var item in items) minTime = TimeTick.Min(minTime, item.Time);

            var delta = operation.Delta;
            if (minTime + delta < TimeTick.Zero) delta = TimeTick.Min(TimeTick.Zero, -minTime);
            if (delta == TimeTick.Zero) return null;

            var moves = new Move[items.Count];
            for (var i = 0; i < items.Count; i++)
            {
                moves[i] = new Move(items[i].Id, items[i].Time, items[i].Time + delta);
            }
            return new MoveItemsCommand(moves);
        }

        public ModelChange Execute(Sequence sequence) => Apply(sequence, true);

        public ModelChange Undo(Sequence sequence) => Apply(sequence, false);

        ModelChange Apply(Sequence sequence, bool forward)
        {
            var modified = new List<string>(moves.Length);
            foreach (var move in moves)
            {
                if (!sequence.TryFindItem(move.Id, out _, out ITrackItem item)) continue;
                item.Time = forward ? move.To : move.From;
                modified.Add(move.Id);
            }
            return ModelChange.Modified(modified);
        }
    }
}
