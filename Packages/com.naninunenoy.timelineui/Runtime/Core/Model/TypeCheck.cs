using System;

namespace TimelineUI.Model
{
    static class TypeCheck
    {
        /// <summary>Checks that <paramref name="type"/> can be created as a <typeparamref name="TBase"/>.</summary>
        public static Type Require<TBase>(Type type, string parameterName)
        {
            if (type == null) throw new ArgumentNullException(parameterName);
            if (!typeof(TBase).IsAssignableFrom(type) || type.IsAbstract || type.GetConstructor(Type.EmptyTypes) == null)
            {
                throw new ArgumentException(
                    $"{type.Name} must derive from {typeof(TBase).Name}, not be abstract and have a public parameterless constructor.",
                    parameterName);
            }
            return type;
        }
    }
}
