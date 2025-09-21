using System;

namespace LightDI
{
    /// <summary>
    /// C# equivalent of the TypeScript @Service decorator.
    /// Attach to a class to mark it for container registration.
    /// Registration is performed by <see cref="ServiceRegistrar"/> via reflection.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class ServiceAttribute : Attribute
    {
        /// <summary>
        /// Optional string identifier. If not set, the class type is used as the id.
        /// </summary>
        public string Id { get; set; }

        /// <summary>
        /// Optional token name. If set, a <see cref="Token"/> will be created for registration.
        /// Ignored if <see cref="Id"/> is also set.
        /// </summary>
        public string Token { get; set; }

        /// <summary>
        /// When true, the service is eagerly resolved at registration (unless Transient scope).
        /// </summary>
        public bool Eager { get; set; }

        /// <summary>
        /// Lifetime scope. In this container implementation, Singleton is the default.
        /// </summary>
        public ContainerScope Scope { get; set; } = ContainerScope.Singleton;

        /// <summary>
        /// Optional factory class to create the service. If set, the registrar will resolve or
        /// construct this type and invoke the method named in <see cref="FactoryMethod"/>.
        /// </summary>
        public Type FactoryType { get; set; }

        /// <summary>
        /// The instance or static method name on <see cref="FactoryType"/> to call.
        /// Defaults to "Create" if <see cref="FactoryType"/> is provided but this is not set.
        /// </summary>
        public string FactoryMethod { get; set; }
    }
}

