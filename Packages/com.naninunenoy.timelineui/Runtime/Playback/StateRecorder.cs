using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace TimelineUI.Playback
{
    /// <summary>
    /// Remembers scene state before the timeline changes it, so that it can be put back.
    /// Behaviours get one in <see cref="ClipContext.State"/>, property appliers in <see cref="PropertyContext.State"/>.
    /// </summary>
    /// <remarks>
    /// Call <see cref="Record{TTarget,TValue}"/> just before changing a value, on every call: only the first call
    /// for a target and key remembers the value, later calls are a dictionary lookup. Pass lambdas that capture
    /// nothing (use their target parameter), so that nothing is allocated per call:
    /// <code>
    /// context.State.Record(transform, "localPosition", t => t.localPosition, (t, v) => t.localPosition = v);
    /// transform.localPosition = ...;
    /// </code>
    /// A recorded value is put back, in reverse order of recording:
    /// <list type="bullet">
    /// <item>when every track or clip that recorded it was removed or muted;</item>
    /// <item>on <see cref="SequenceEvaluator.Reset"/>, and so on <see cref="TimelinePlayer.Dispose"/> and when the
    /// sequence is replaced. Use this to end a preview and get the scene back as it was.</item>
    /// </list>
    /// A clip moving out of its range does not put values back: undo per clip in <see cref="ClipBehaviour"/>.OnExit.
    /// Values on destroyed Unity objects are skipped.
    /// </remarks>
    public readonly struct StateRecorder
    {
        readonly StateSnapshot snapshot;
        readonly string owner;

        internal StateRecorder(StateSnapshot snapshot, string owner)
        {
            this.snapshot = snapshot;
            this.owner = owner;
        }

        /// <summary>False when the evaluator does not record (<see cref="SequenceEvaluator.RecordState"/> is off): <see cref="Record{TTarget,TValue}"/> does nothing.</summary>
        public bool IsRecording => snapshot != null;

        /// <summary>
        /// Remembers <paramref name="getter"/>(<paramref name="target"/>) under (<paramref name="target"/>, <paramref name="key"/>)
        /// if not remembered yet; <paramref name="setter"/> puts it back later. Does nothing when <paramref name="target"/> is null.
        /// </summary>
        /// <param name="key">Names the piece of state within the target, for example "localPosition". Two calls with
        /// the same target and key mean the same state, whichever track or clip makes them.</param>
        public void Record<TTarget, TValue>(TTarget target, string key, Func<TTarget, TValue> getter, Action<TTarget, TValue> setter)
            where TTarget : class
        {
            if (snapshot == null || target == null) return;
            if (key == null) throw new ArgumentNullException(nameof(key));
            if (getter == null) throw new ArgumentNullException(nameof(getter));
            if (setter == null) throw new ArgumentNullException(nameof(setter));
            snapshot.Record(owner, target, key, getter, setter);
        }
    }

    /// <summary>The recorded values of one <see cref="SequenceEvaluator"/>, with the ids of the tracks and clips that recorded them.</summary>
    internal sealed class StateSnapshot
    {
        abstract class Entry
        {
            public readonly object Target;
            public readonly List<string> Owners = new List<string>(1);

            protected Entry(object target) => Target = target;

            public abstract void Restore();
        }

        sealed class Entry<TTarget, TValue> : Entry
        {
            readonly TValue value;
            readonly Action<TTarget, TValue> setter;

            public Entry(TTarget target, TValue value, Action<TTarget, TValue> setter) : base(target)
            {
                this.value = value;
                this.setter = setter;
            }

            public override void Restore() => setter((TTarget)Target, value);
        }

        // Targets are compared by reference: two equal but distinct objects are two pieces of state.
        readonly struct Key : IEquatable<Key>
        {
            readonly object target;
            readonly string name;

            public Key(object target, string name)
            {
                this.target = target;
                this.name = name;
            }

            public bool Equals(Key other) => ReferenceEquals(target, other.target) && string.Equals(name, other.name, StringComparison.Ordinal);
            public override bool Equals(object obj) => obj is Key other && Equals(other);
            public override int GetHashCode() => (RuntimeHelpers.GetHashCode(target) * 397) ^ StringComparer.Ordinal.GetHashCode(name);
        }

        readonly Dictionary<Key, Entry> entries = new Dictionary<Key, Entry>();
        readonly List<Entry> order = new List<Entry>();
        readonly List<Key> keys = new List<Key>();

        public int Count => order.Count;

        public void Record<TTarget, TValue>(string owner, TTarget target, string key, Func<TTarget, TValue> getter, Action<TTarget, TValue> setter)
            where TTarget : class
        {
            var k = new Key(target, key);
            if (entries.TryGetValue(k, out var existing))
            {
                if (!existing.Owners.Contains(owner)) existing.Owners.Add(owner);
                return;
            }
            var entry = new Entry<TTarget, TValue>(target, getter(target), setter);
            entry.Owners.Add(owner);
            entries.Add(k, entry);
            order.Add(entry);
            keys.Add(k);
        }

        /// <summary>Forgets the owners not in <paramref name="keep"/>, and puts back the values left without an owner.</summary>
        public void ReleaseOwnersNotIn(HashSet<string> keep, Action<Exception> onError)
        {
            for (var i = order.Count - 1; i >= 0; i--)
            {
                var owners = order[i].Owners;
                for (var j = owners.Count - 1; j >= 0; j--)
                {
                    if (!keep.Contains(owners[j])) owners.RemoveAt(j);
                }
                if (owners.Count > 0) continue;
                Restore(order[i], onError);
                entries.Remove(keys[i]);
                order.RemoveAt(i);
                keys.RemoveAt(i);
            }
        }

        /// <summary>Puts back every value and forgets them.</summary>
        public void RestoreAll(Action<Exception> onError)
        {
            for (var i = order.Count - 1; i >= 0; i--) Restore(order[i], onError);
            entries.Clear();
            order.Clear();
            keys.Clear();
        }

        static void Restore(Entry entry, Action<Exception> onError)
        {
            // A destroyed Unity object compares equal to null; setting a value on it would throw.
            if (entry.Target is UnityEngine.Object unityObject && unityObject == null) return;
            try
            {
                entry.Restore();
            }
            catch (Exception e)
            {
                onError?.Invoke(e);
            }
        }
    }
}
