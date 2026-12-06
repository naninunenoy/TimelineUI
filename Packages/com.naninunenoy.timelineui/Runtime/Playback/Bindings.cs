using System.Collections.Generic;
using TimelineUI.Model;

namespace TimelineUI.Playback
{
    /// <summary>Resolves a track's BindingId to a scene object at playback.</summary>
    public interface IBindingResolver
    {
        /// <summary>The object for <paramref name="bindingId"/>, or null if it cannot be resolved.</summary>
        object Resolve(string bindingId);
    }

    /// <summary>A simple <see cref="IBindingResolver"/> backed by a dictionary.</summary>
    public sealed class BindingTable : IBindingResolver
    {
        readonly Dictionary<string, object> objects = new Dictionary<string, object>();

        public void Set(string bindingId, object target) => objects[bindingId] = target;

        public bool Remove(string bindingId) => objects.Remove(bindingId);

        public object Resolve(string bindingId) =>
            bindingId != null && objects.TryGetValue(bindingId, out var target) ? target : null;
    }

    /// <summary>Writes a sampled property track value to the bound object.</summary>
    /// <remarks>Record the state before changing it (<see cref="PropertyContext.State"/>), so that it can be put back.</remarks>
    public interface IPropertyApplier
    {
        void Apply(PropertyContext context);
    }

    /// <summary>What an <see cref="IPropertyApplier"/> gets on each call.</summary>
    public readonly struct PropertyContext
    {
        public PropertyTrack Track { get; }

        /// <summary>The sequence time.</summary>
        public TimeTick Time { get; }

        /// <summary>The track sampled at <see cref="Time"/>.</summary>
        public float Value { get; }

        /// <summary>The object the track's BindingId resolved to, or null if it did not resolve.</summary>
        public object Binding { get; }

        /// <summary>True during playback; false while seeking or scrubbing.</summary>
        public bool IsPlaying { get; }

        /// <summary>Records state before it is changed, to put it back when the track goes away or the evaluator is reset.</summary>
        public StateRecorder State { get; }

        public PropertyContext(PropertyTrack track, TimeTick time, float value, object binding, bool isPlaying, StateRecorder state = default)
        {
            Track = track;
            Time = time;
            Value = value;
            Binding = binding;
            IsPlaying = isPlaying;
            State = state;
        }

        public T GetBinding<T>() where T : class => Binding as T;
    }
}
