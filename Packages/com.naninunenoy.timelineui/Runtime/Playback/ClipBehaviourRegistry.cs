using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TimelineUI.Model;

namespace TimelineUI.Playback
{
    /// <summary>Which <see cref="ClipBehaviour"/> to create for which clip type.</summary>
    public sealed class ClipBehaviourRegistry
    {
        readonly Dictionary<Type, Func<ClipBehaviour>> factories = new Dictionary<Type, Func<ClipBehaviour>>();

        public void Register<TClip, TBehaviour>()
            where TClip : Clip
            where TBehaviour : ClipBehaviour<TClip>, new()
        {
            factories[typeof(TClip)] = () => new TBehaviour();
        }

        public void Register(Type clipType, Func<ClipBehaviour> factory)
        {
            if (clipType == null) throw new ArgumentNullException(nameof(clipType));
            if (!typeof(Clip).IsAssignableFrom(clipType)) throw new ArgumentException($"{clipType.Name} is not a Clip.", nameof(clipType));
            factories[clipType] = factory ?? throw new ArgumentNullException(nameof(factory));
        }

        /// <summary>
        /// Registers every non-abstract <see cref="ClipBehaviour{TClip}"/> subclass with a public parameterless
        /// constructor whose clip type has no behaviour yet. Returns how many were added.
        /// </summary>
        /// <remarks>
        /// Scans every loaded assembly when <paramref name="assemblies"/> is null, which is slow: call it once at startup.
        /// With IL2CPP code stripping, keep the behaviours with [Preserve] or link.xml, or register them explicitly.
        /// </remarks>
        public int RegisterFromAssemblies(IEnumerable<Assembly> assemblies = null)
        {
            var count = 0;
            foreach (var assembly in assemblies ?? AppDomain.CurrentDomain.GetAssemblies())
            {
                foreach (var type in GetLoadableTypes(assembly))
                {
                    if (type.IsAbstract || type.ContainsGenericParameters || type.GetConstructor(Type.EmptyTypes) == null) continue;
                    var clipType = FindClipType(type);
                    if (clipType == null || factories.ContainsKey(clipType)) continue;
                    var behaviourType = type;
                    factories[clipType] = () => (ClipBehaviour)Activator.CreateInstance(behaviourType);
                    count++;
                }
            }
            return count;
        }

        public bool IsRegistered(Type clipType) => factories.ContainsKey(clipType);

        /// <summary>
        /// Creates the behaviour for <paramref name="clip"/>, using the nearest registered base type.
        /// Returns null if no behaviour is registered: such clips do nothing during playback.
        /// </summary>
        public ClipBehaviour Create(Clip clip)
        {
            for (var type = clip.GetType(); type != null && type != typeof(object); type = type.BaseType)
            {
                if (factories.TryGetValue(type, out var factory)) return factory();
            }
            return null;
        }

        static Type FindClipType(Type behaviourType)
        {
            for (var type = behaviourType.BaseType; type != null; type = type.BaseType)
            {
                if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ClipBehaviour<>)) return type.GetGenericArguments()[0];
            }
            return null;
        }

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
