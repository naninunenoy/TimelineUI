using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace TimelineUI.Tracks
{
    /// <summary>The track types the serializer and the view know about.</summary>
    public sealed class TrackRegistry
    {
        readonly Dictionary<Type, TrackDefinition> byType = new Dictionary<Type, TrackDefinition>();
        readonly Dictionary<string, TrackDefinition> byName = new Dictionary<string, TrackDefinition>();

        public IEnumerable<TrackDefinition> Definitions => byType.Values;

        /// <summary>A registry with the built-in clip, property and marker tracks.</summary>
        public static TrackRegistry CreateDefault()
        {
            var registry = new TrackRegistry();
            registry.Register(new ClipTrackDefinition());
            registry.Register(new PropertyTrackDefinition());
            registry.Register(new MarkerTrackDefinition());
            return registry;
        }

        /// <summary>Adds a definition, replacing one for the same track type.</summary>
        public void Register(TrackDefinition definition)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            if (string.IsNullOrEmpty(definition.TypeName)) throw new ArgumentException("TypeName is empty.", nameof(definition));
            if (byName.TryGetValue(definition.TypeName, out var existing) && existing.TrackType != definition.TrackType)
            {
                throw new ArgumentException(
                    $"Type name '{definition.TypeName}' is already used by {existing.TrackType.Name}.", nameof(definition));
            }
            if (byType.TryGetValue(definition.TrackType, out var previous)) byName.Remove(previous.TypeName);
            byType[definition.TrackType] = definition;
            byName[definition.TypeName] = definition;
        }

        /// <summary>
        /// Finds classes marked with <see cref="TrackDefinitionAttribute"/> and registers those whose track type
        /// is not registered yet. Returns how many were added.
        /// </summary>
        /// <remarks>
        /// Scans every loaded assembly when <paramref name="assemblies"/> is null, which is slow: call it once at startup.
        /// With IL2CPP code stripping, keep the definitions with [Preserve] or link.xml.
        /// </remarks>
        public int RegisterFromAttributes(IEnumerable<Assembly> assemblies = null)
        {
            var count = 0;
            foreach (var assembly in assemblies ?? AppDomain.CurrentDomain.GetAssemblies())
            {
                foreach (var type in GetLoadableTypes(assembly))
                {
                    if (type.IsAbstract || !typeof(TrackDefinition).IsAssignableFrom(type)) continue;
                    if (!type.IsDefined(typeof(TrackDefinitionAttribute), false)) continue;
                    if (type.GetConstructor(Type.EmptyTypes) == null) continue;

                    var definition = (TrackDefinition)Activator.CreateInstance(type);
                    if (byType.ContainsKey(definition.TrackType)) continue;
                    Register(definition);
                    count++;
                }
            }
            return count;
        }

        public bool TryGet(Type trackType, out TrackDefinition definition) => byType.TryGetValue(trackType, out definition);

        public bool TryGet(string typeName, out TrackDefinition definition) => byName.TryGetValue(typeName, out definition);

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
