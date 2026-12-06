using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace TimelineUI.View
{
    /// <summary>The track types the view can show.</summary>
    public sealed class TrackLaneRegistry
    {
        readonly Dictionary<Type, TrackLaneFactory> factories = new Dictionary<Type, TrackLaneFactory>();

        public IEnumerable<TrackLaneFactory> Factories => factories.Values;

        /// <summary>A registry with the built-in clip, property and marker tracks.</summary>
        public static TrackLaneRegistry CreateDefault()
        {
            var registry = new TrackLaneRegistry();
            registry.Register(new ClipTrackLaneFactory());
            registry.Register(new PropertyTrackLaneFactory());
            registry.Register(new MarkerTrackLaneFactory());
            return registry;
        }

        /// <summary>Adds a factory, replacing one for the same track type.</summary>
        public void Register(TrackLaneFactory factory)
        {
            if (factory == null) throw new ArgumentNullException(nameof(factory));
            factories[factory.TrackType] = factory;
        }

        /// <summary>
        /// Finds classes marked with <see cref="TrackLaneFactoryAttribute"/> and registers those whose track type
        /// is not registered yet. Returns how many were added.
        /// </summary>
        /// <remarks>
        /// Scans every loaded assembly when <paramref name="assemblies"/> is null, which is slow: call it once at startup.
        /// With IL2CPP code stripping, keep the factories with [Preserve] or link.xml.
        /// </remarks>
        public int RegisterFromAttributes(IEnumerable<Assembly> assemblies = null)
        {
            var count = 0;
            foreach (var assembly in assemblies ?? AppDomain.CurrentDomain.GetAssemblies())
            {
                foreach (var type in GetLoadableTypes(assembly))
                {
                    if (type.IsAbstract || !typeof(TrackLaneFactory).IsAssignableFrom(type)) continue;
                    if (!type.IsDefined(typeof(TrackLaneFactoryAttribute), false)) continue;
                    if (type.GetConstructor(Type.EmptyTypes) == null) continue;

                    var factory = (TrackLaneFactory)Activator.CreateInstance(type);
                    if (factories.ContainsKey(factory.TrackType)) continue;
                    Register(factory);
                    count++;
                }
            }
            return count;
        }

        public bool TryGet(Type trackType, out TrackLaneFactory factory) => factories.TryGetValue(trackType, out factory);

        static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException e)
            {
                return e.Types.Where(t => t != null);
            }
        }
    }
}
