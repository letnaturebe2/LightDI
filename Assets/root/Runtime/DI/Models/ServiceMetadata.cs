using System;

namespace LightDI
{
    /// <summary>
    /// Metadata for a registered service.
    /// </summary>
    public class ServiceMetadata
    {
        /// <summary>
        /// Unique identifier of the service (Type, string, Token, Delegate, etc.).
        /// </summary>
        public object Id { get; set; }

        /// <summary>
        /// Concrete implementation type to instantiate (optional when using Factory/Value).
        /// </summary>
        public Type Type { get; set; }

        /// <summary>
        /// Factory delegate to create the service. Takes the container and the Id.
        /// </summary>
        public Func<ContainerInstance, object, object> Factory { get; set; }

        /// <summary>
        /// Cached/resolved value (or EmptyValue.Value when not yet created).
        /// </summary>
        public object Value { get; set; } = EmptyValue.Value;

        /// <summary>
        /// If true, resolve immediately after registration (unless Transient scope).
        /// </summary>
        public bool Eager { get; set; }

        /// <summary>
        /// Lifetime scope. In singleton container mode, Container/Singleton behave the same.
        /// </summary>
        public ContainerScope Scope { get; set; } = ContainerScope.Singleton;

    }
}
