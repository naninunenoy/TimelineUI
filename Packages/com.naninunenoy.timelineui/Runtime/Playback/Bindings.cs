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
    public interface IPropertyApplier
    {
        /// <param name="binding">The object the track's BindingId resolved to, or null.</param>
        void Apply(PropertyTrack track, float value, object binding);
    }
}
