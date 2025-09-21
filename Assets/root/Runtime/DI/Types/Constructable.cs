using System;
using System.Linq;
using System.Reflection;

namespace LightDI
{
    /// <summary>
    /// Utility helpers that mirror the intent of TypeScript's Constructable&lt;T&gt;.
    /// In C#, the closest representation is a <see cref="Type"/> that is a non-abstract class
    /// with an accessible constructor.
    /// </summary>
    public static class Constructable
    {
        /// <summary>
        /// Returns true if the type is a non-abstract class with any public constructor.
        /// </summary>
        public static bool IsConstructable(Type type)
        {
            if (type == null) return false;
            return type.IsClass && !type.IsAbstract && type.GetConstructors(BindingFlags.Public | BindingFlags.Instance).Any();
        }

        /// <summary>
        /// Creates an instance by invoking the public constructor with the most parameters.
        /// Throws if the type is not constructable.
        /// </summary>
        public static object CreateInstance(Type type, params object[] args)
        {
            if (!IsConstructable(type)) throw new ArgumentException($"Type is not constructable: {type}");
            var ctor = type.GetConstructors(BindingFlags.Public | BindingFlags.Instance)
                           .OrderByDescending(c => c.GetParameters().Length).First();
            return ctor.Invoke(args ?? Array.Empty<object>());
        }
    }
}

