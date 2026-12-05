using System;
using System.Collections.Generic;
using TimelineUI.Model;

namespace TimelineUI.Editing
{
    /// <summary>Removes items. Undo puts the same objects back at their original indices.</summary>
    public sealed class RemoveItemsCommand : ICommand
    {
        readonly struct Entry
        {
            public readonly string TrackId;
            public readonly int Index;
            public readonly ITrackItem Item;

            public Entry(string trackId, int index, ITrackItem item)
            {
                TrackId = trackId;
                Index = index;
                Item = item;
            }
        }

        // Sorted by track, then by index, so undo can insert in ascending order.
        readonly Entry[] entries;

        RemoveItemsCommand(Entry[] entries)
        {
            this.entries = entries;
        }

        /// <summary>Items on locked tracks are skipped. Returns null if nothing would be removed.</summary>
        public static ICommand Create(Sequence sequence, DeleteItems operation)
        {
            var targets = new HashSet<string>(operation.Ids);
            var list = new List<Entry>();
            foreach (var track in sequence.Tracks)
            {
                if (track.Locked) continue;
                var items = track.Items;
                for (var i = 0; i < items.Count; i++)
                {
                    if (targets.Contains(items[i].Id)) list.Add(new Entry(track.Id, i, items[i]));
                }
            }
            return list.Count == 0 ? null : new RemoveItemsCommand(list.ToArray());
        }

        public ModelChange Execute(Sequence sequence)
        {
            var removed = new List<string>(entries.Length);
            foreach (var entry in entries)
            {
                var track = sequence.FindTrack(entry.TrackId);
                var index = track?.IndexOf(entry.Item.Id) ?? -1;
                if (index < 0) continue;
                track.RemoveItemAt(index);
                removed.Add(entry.Item.Id);
            }
            return new ModelChange(Array.Empty<string>(), removed, Array.Empty<string>());
        }

        public ModelChange Undo(Sequence sequence)
        {
            var added = new List<string>(entries.Length);
            foreach (var entry in entries)
            {
                var track = sequence.FindTrack(entry.TrackId);
                if (track == null) continue;
                track.InsertItem(Math.Min(entry.Index, track.Items.Count), entry.Item);
                added.Add(entry.Item.Id);
            }
            return new ModelChange(added, Array.Empty<string>(), Array.Empty<string>());
        }
    }
}
