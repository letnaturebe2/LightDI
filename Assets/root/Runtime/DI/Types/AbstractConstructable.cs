using System;

namespace LightDI
{
    /// <summary>
    /// Utility helpers that mirror the intent of TypeScript's AbstractConstructable&lt;T&gt;.
    /// In C#, this corresponds to an abstract class type.
    /// </summary>
    public static class AbstractConstructable
    {
        /// <summary>
        /// Returns true if the type is an abstract class.
        /// </summary>
        public static bool IsAbstractConstructable(Type type)
        {
            if (type == null) return false;
            return type.IsClass && type.IsAbstract;
        }
    }
}

