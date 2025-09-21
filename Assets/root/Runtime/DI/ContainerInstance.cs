using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace LightDI
{
    /// <summary>
    /// Lightweight DI container as a singleton for Unity use.
    /// Exposes a global Instance and manages registrations/resolution in-process.
    /// </summary>
    public class ContainerInstance
    {
        // Single-threaded (Unity main thread) by default; no locking to keep it lean.
        /// <summary>
        /// Backing field for the global singleton instance.
        /// </summary>
        private static ContainerInstance _instance;

        /// <summary>
        /// Global singleton instance accessor (equivalent to calling GetInstance()).
        /// </summary>
        public static ContainerInstance Instance => GetInstance();

        /// <summary>
        /// Returns the singleton instance. Creates it on first access.
        /// </summary>
        public static ContainerInstance GetInstance()
        {
            return _instance ??= new ContainerInstance();
        }
        
        /// <summary>
        /// Metadata map of all services registered in this container, keyed by object identifier.
        /// </summary>
        private readonly Dictionary<object, ServiceMetadata> _metadataMap = new();
        
        /// <summary>
        /// All registered injection handlers used for property/parameter injection.
        /// </summary>
        private readonly List<Handler> _handlers = new();

        private ContainerInstance() { }

        /// <summary>
        /// Checks whether a service with the given identifier (name/type) is registered.
        /// </summary>
        public bool Has(object identifier) => _metadataMap.ContainsKey(identifier);

        /// <summary>
        /// Retrieves a service by identifier (name/type). Creates the instance on first access if needed.
        /// </summary>
        public T Get<T>(object identifier)
        {
            var metadata = _metadataMap.GetValueOrDefault(identifier);

            if (metadata != null)
            {
                return (T)GetServiceValue(metadata);
            }

            throw new ServiceNotFoundException(identifier);
        }

        public object Get(object identifier) => Get<object>(identifier);
        public object Get(Type identifier) => Get<object>(identifier);
        
        /// <summary>
        /// Registers a service into the singleton container.
        /// Multiple registrations are masked by generated tokens and stored as single services.
        /// </summary>
        public ContainerInstance Set(ServiceMetadata options)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));

            var newMetadata = new ServiceMetadata
            {
                Id = options.Id ?? options.Type,
                Type = options.Type,
                Factory = options.Factory,
                Value = options.Value ?? EmptyValue.Value,
                Eager = options.Eager,
                Scope = options.Scope
            };

            if (newMetadata.Id is null)
            {
                throw new ArgumentException("Service registration requires either Id or Type.", nameof(options));
            }

            if (_metadataMap.TryGetValue(newMetadata.Id, out var existing))
            {
                existing.Id = newMetadata.Id;
                existing.Type = newMetadata.Type;
                existing.Factory = newMetadata.Factory;
                existing.Value = newMetadata.Value;
                existing.Eager = newMetadata.Eager;
                existing.Scope = newMetadata.Scope;
            }
            else
            {
                _metadataMap[newMetadata.Id] = newMetadata;
            }

            if (newMetadata.Eager && newMetadata.Scope != ContainerScope.Transient)
            {
                Get(newMetadata.Id);
            }

            return this;
        }

        /// <summary>
        /// Removes service(s) for the given identifier. If an array is provided, removes each.
        /// </summary>
        public ContainerInstance Remove(object identifierOrArray)
        {
            if (identifierOrArray is IEnumerable<object> many)
            {
                foreach (var id in many)
                {
                    Remove(id);
                }
            }
            else
            {
                var id = identifierOrArray;

                if (_metadataMap.TryGetValue(id, out var meta))
                {
                    DisposeServiceInstance(meta);
                    _metadataMap.Remove(id);
                }
            }

            return this;
        }

        // Note: Multi-container 'Of' functionality removed in singleton mode.

        /// <summary>
        /// Registers a new injection handler (used for property/parameter injection).
        /// </summary>
        public ContainerInstance RegisterHandler(Handler handler)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            _handlers.Add(handler);
            return this;
        }

        /// <summary>
        /// Resets the container: disposes IDisposable instances and clears all registrations.
        /// </summary>
        public ContainerInstance Reset()
        {
            foreach (var kv in _metadataMap)
            {
                DisposeServiceInstance(kv.Value);
            }
            _metadataMap.Clear();

            return this;
        }

        /// <summary>
        /// Disposes the container by delegating to Reset(). Subsequent calls are allowed.
        /// </summary>
        public void Dispose()
        {
            Reset();
        }

        /// <summary>
        /// Clears the singleton instance so it will be recreated on next access.
        /// </summary>
        public static void Clear()
        {
            var inst = _instance;
            if (inst != null)
            {
                try { inst.Reset(); } catch { /* ignore */ }
            }
            _instance = null;
        }

        /// <summary>
        /// Resolves the concrete value for the given metadata.
        /// - returns existing value if present
        /// - otherwise creates via factory, or by invoking the selected constructor
        /// - caches the value if scope is not transient
        /// - applies property handlers if any
        /// </summary>
        private object GetServiceValue(ServiceMetadata metadata)
        {
            var value = EmptyValue.Value;

            if (!ReferenceEquals(metadata.Value, EmptyValue.Value))
            {
                return metadata.Value;
            }

            if (metadata.Factory == null && metadata.Type == null)
            {
                throw new CannotInstantiateValueException(metadata.Id);
            }

            // If a factory is provided, it takes precedence.
            if (metadata.Factory != null)
            {
                value = metadata.Factory(this, metadata.Id);
            }

            // If no factory but a Type is present, create via ctor.
            if (metadata.Factory == null && metadata.Type != null)
            {
                var ctor = SelectConstructor(metadata.Type);
                var parameters = InitializeParams(metadata.Type, ctor);
                value = ctor.Invoke(parameters);
            }

            // Cache the value when scope is not Transient.
            if (metadata.Scope != ContainerScope.Transient && !ReferenceEquals(value, EmptyValue.Value))
            {
                metadata.Value = value;
            }

            if (ReferenceEquals(value, EmptyValue.Value))
            {
                throw new CannotInstantiateValueException(metadata.Id);
            }

            if (metadata.Type != null)
            {
                ApplyPropertyHandlers(metadata.Type, value);
            }

            return value;
        }

        /// <summary>
        /// Selects the public constructor with the most parameters.
        /// </summary>
        private ConstructorInfo SelectConstructor(Type type)
        {
            // Choose the public constructor with the most parameters
            var ctors = type.GetConstructors(BindingFlags.Public | BindingFlags.Instance);
            if (ctors.Length == 0)
            {
                throw new CannotInstantiateValueException(type);
            }
            return ctors.OrderByDescending(c => c.GetParameters().Length).First();
        }

        /// <summary>
        /// Initializes constructor parameters: handler > primitive default > type-based resolve.
        /// </summary>
        private object[] InitializeParams(Type target, ConstructorInfo ctor)
        {
            var paramInfos = ctor.GetParameters();
            var args = new object[paramInfos.Length];

            for (int i = 0; i < paramInfos.Length; i++)
            {
                var p = paramInfos[i];

                var handler = _handlers.FirstOrDefault(h => h.Object == target && h.Index == i)
                              ?? _handlers.FirstOrDefault(h => h.Object == target.BaseType && h.Index == i);

                if (handler != null)
                {
                    args[i] = handler.ValueProvider(this);
                    continue;
                }

                var pType = p.ParameterType;
                if (IsPrimitiveParamType(pType))
                {
                    args[i] = p.HasDefaultValue ? p.DefaultValue : GetDefault(pType);
                    continue;
                }

                args[i] = Get(pType);
            }

            return args;
        }

        /// <summary>
        /// Returns true if the type is primitive/string/decimal/object.
        /// </summary>
        private static bool IsPrimitiveParamType(Type type)
        {
            return type.IsPrimitive || type == typeof(string) || type == typeof(decimal) || type == typeof(object);
        }

        /// <summary>
        /// Returns the default value for a given type.
        /// </summary>
        private static object GetDefault(Type type)
        {
            return type.IsValueType ? Activator.CreateInstance(type) : null;
        }

        /// <summary>
        /// Applies registered property handlers to the created instance.
        /// </summary>
        private void ApplyPropertyHandlers(Type target, object instance)
        {
            foreach (var handler in _handlers)
            {
                if (handler.Index.HasValue) continue;
                if (handler.Object != target && !(target.BaseType != null && handler.Object == target.BaseType)) continue;
                if (string.IsNullOrEmpty(handler.PropertyName)) continue;

                var prop = instance.GetType().GetProperty(handler.PropertyName, BindingFlags.Public | BindingFlags.Instance);
                if (prop != null && prop.CanWrite)
                {
                    prop.SetValue(instance, handler.ValueProvider(this));
                }
            }
        }

        /// <summary>
        /// Disposes a destroyable service instance (if IDisposable) and resets its cached value.
        /// If force=true, resets even when it cannot be recreated.
        /// </summary>
        private void DisposeServiceInstance(ServiceMetadata metadata, bool force = false)
        {
            var shouldReset = force || metadata.Type != null || metadata.Factory != null;
            if (!shouldReset) return;

            var value = metadata.Value;
            try
            {
                if (value is IDisposable d) d.Dispose();
            }
            catch
            {
                // ignore disposal errors to keep reset robust
            }
            finally
            {
                metadata.Value = EmptyValue.Value;
            }
        }

        /// <summary>
        /// Clones the metadata (shallow copy). Value will be re-evaluated.
        /// </summary>
        private static ServiceMetadata CloneMetadata(ServiceMetadata src)
        {
            return new ServiceMetadata
            {
                Id = src.Id,
                Type = src.Type,
                Factory = src.Factory,
                Value = src.Value,
                Eager = src.Eager,
                Scope = src.Scope
            };
        }
    }
}
