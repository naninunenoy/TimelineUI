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
        /// Clips on locked tracks are skipped, and the delta is clamped so no clip starts before zero.
        /// Returns null if nothing would change.
        /// </summary>
        public static ICommand Create(Sequence sequence, MoveItems operation)
        {
            var clips = new List<Clip>();
            var seen = new HashSet<string>();
            foreach (var id in operation.Ids)
            {
                if (!seen.Add(id)) continue;
                if (!sequence.TryFindClip(id, out var track, out var clip) || track.Locked) continue;
                clips.Add(clip);
            }
            if (clips.Count == 0) return null;

            var minStart = TimeTick.MaxValue;
            foreach (var clip in clips) minStart = TimeTick.Min(minStart, clip.Start);

            var delta = operation.Delta;
            if (minStart + delta < TimeTick.Zero) delta = TimeTick.Min(TimeTick.Zero, -minStart);
            if (delta == TimeTick.Zero) return null;

            var moves = new Move[clips.Count];
            for (var i = 0; i < clips.Count; i++)
            {
                moves[i] = new Move(clips[i].Id, clips[i].Start, clips[i].Start + delta);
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
                if (!sequence.TryFindClip(move.Id, out _, out var clip)) continue;
                clip.Start = forward ? move.To : move.From;
                modified.Add(move.Id);
            }
            return ModelChange.Modified(modified);
        }
    }
}
