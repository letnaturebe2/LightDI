using System;
using System.Collections.Generic;

namespace LightDI
{
    // Minimal container for demonstration and testing
    public class Container
    {
        private readonly Dictionary<Type, object> _instances = new Dictionary<Type, object>();

        public void Register<T>(T instance) where T : class
        {
            if (instance == null) throw new ArgumentNullException(nameof(instance));
            _instances[typeof(T)] = instance;
        }

        public T Resolve<T>() where T : class
        {
            if (_instances.TryGetValue(typeof(T), out var value))
            {
                return (T)value;
            }
            throw new KeyNotFoundException($"Type not registered: {typeof(T).FullName}");
        }

        public bool TryResolve<T>(out T value) where T : class
        {
            if (_instances.TryGetValue(typeof(T), out var obj))
            {
                value = (T)obj;
                return true;
            }
            value = null;
            return false;
        }
    }
}

