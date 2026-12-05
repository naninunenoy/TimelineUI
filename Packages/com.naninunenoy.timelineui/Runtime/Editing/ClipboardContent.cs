using System.Collections.Generic;
using TimelineUI.Model;

namespace TimelineUI.Editing
{
    /// <summary>Detached copies of items, with the tracks they came from.</summary>
    public sealed class ClipboardContent
    {
        public readonly struct Entry
        {
            public readonly string TrackId;
            public readonly ITrackItem Item;

            public Entry(string trackId, ITrackItem item)
            {
                TrackId = trackId;
                Item = item;
            }
        }

        public IReadOnlyList<Entry> Entries { get; }

        /// <summary>The earliest item time.</summary>
        public TimeTick Origin { get; }

        public bool IsEmpty => Entries.Count == 0;

        ClipboardContent(IReadOnlyList<Entry> entries, TimeTick origin)
        {
            Entries = entries;
            Origin = origin;
        }

        public static ClipboardContent Copy(Sequence sequence, IEnumerable<string> ids)
        {
            var entries = new List<Entry>();
            var origin = TimeTick.MaxValue;
            var seen = new HashSet<string>();
            foreach (var id in ids)
            {
                if (!seen.Add(id) || !sequence.TryFindItem(id, out var track, out ITrackItem item)) continue;
                entries.Add(new Entry(track.Id, item.Clone(item.Id)));
                origin = TimeTick.Min(origin, item.Time);
            }
            return new ClipboardContent(entries, entries.Count == 0 ? TimeTick.Zero : origin);
        }
    }
}
