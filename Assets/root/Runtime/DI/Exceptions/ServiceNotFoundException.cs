using System;

namespace LightDI
{
    public class ServiceNotFoundException : Exception
    {
        public object Identifier { get; }

        public ServiceNotFoundException(object identifier)
            : base($"Service not found: {identifier}")
        {
            Identifier = identifier;
        }
    }
}

