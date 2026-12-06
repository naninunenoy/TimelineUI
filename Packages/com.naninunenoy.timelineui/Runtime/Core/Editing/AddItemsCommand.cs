using System;
using System.Collections.Generic;
using TimelineUI.Model;

namespace TimelineUI.Editing
{
    /// <summary>Appends new items to tracks. Undo removes them again.</summary>
    public sealed class AddItemsCommand : ICommand
    {
        public readonly struct Entry
        {
            public readonly string TrackId;
            public readonly TrackItem Item;

            public Entry(string trackId, TrackItem item)
            {
                TrackId = trackId;
                Item = item;
            }
        }

        readonly Entry[] entries;

        AddItemsCommand(Entry[] entries)
        {
            this.entries = entries;
        }

        /// <summary>
        /// Keeps only the entries whose track exists, is unlocked and accepts the item.
        /// Returns null if none is left.
        /// </summary>
        public static ICommand Create(Sequence sequence, IEnumerable<Entry> entries)
        {
            var valid = new List<Entry>();
            foreach (var entry in entries)
            {
                var track = sequence.FindTrack(entry.TrackId);
                if (track == null || track.Locked || !track.Accepts(entry.Item)) continue;
                valid.Add(entry);
            }
            return valid.Count == 0 ? null : new AddItemsCommand(valid.ToArray());
        }

        public static ICommand CreateClip(Sequence sequence, AddClip operation)
        {
            var clip = (Clip)Activator.CreateInstance(operation.ClipType);
            clip.Id = operation.NewId;
            clip.Name = operation.Name;
            clip.Start = TimeTick.Max(TimeTick.Zero, operation.Time);
            clip.Length = operation.Length;
            return Create(sequence, new[] { new Entry(operation.TrackId, clip) });
        }

        public static ICommand CreateKey(Sequence sequence, AddKey operation) =>
            Create(sequence, new[]
            {
                new Entry(operation.TrackId, new Keyframe(operation.NewId)
                {
                    Time = TimeTick.Max(TimeTick.Zero, operation.Time),
                    Value = operation.Value,
                }),
            });

        public static ICommand CreateMarker(Sequence sequence, AddMarker operation)
        {
            var marker = (Marker)Activator.CreateInstance(operation.MarkerType);
            marker.Id = operation.NewId;
            marker.Time = TimeTick.Max(TimeTick.Zero, operation.Time);
            marker.EventName = operation.EventName;
            return Create(sequence, new[] { new Entry(operation.TrackId, marker) });
        }

        public static ICommand CreatePaste(Sequence sequence, PasteItems operation)
        {
            var content = operation.Content;
            var list = new List<Entry>(content.Entries.Count);
            for (var i = 0; i < content.Entries.Count; i++)
            {
                var source = content.Entries[i];
                var item = source.Item.Clone(operation.NewIds[i]);
                item.Time = TimeTick.Max(TimeTick.Zero, source.Item.Time - content.Origin + operation.Time);
                list.Add(new Entry(source.TrackId, item));
            }
            return Create(sequence, list);
        }

        public ModelChange Execute(Sequence sequence)
        {
            var added = new List<string>(entries.Length);
            foreach (var entry in entries)
            {
                var track = sequence.FindTrack(entry.TrackId);
                if (track == null) continue;
                track.InsertItem(track.Items.Count, entry.Item);
                added.Add(entry.Item.Id);
            }
            return new ModelChange(added, Array.Empty<string>(), Array.Empty<string>());
        }

        public ModelChange Undo(Sequence sequence)
        {
            var removed = new List<string>(entries.Length);
            for (var i = entries.Length - 1; i >= 0; i--)
            {
                var track = sequence.FindTrack(entries[i].TrackId);
                var index = track?.IndexOf(entries[i].Item.Id) ?? -1;
                if (index < 0) continue;
                track.RemoveItemAt(index);
                removed.Add(entries[i].Item.Id);
            }
            return new ModelChange(Array.Empty<string>(), removed, Array.Empty<string>());
        }
    }
}
