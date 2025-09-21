using System;

namespace LightDI
{
    public class CannotInstantiateValueException : Exception
    {
        public object Identifier { get; }

        public CannotInstantiateValueException(object identifier)
            : base($"Cannot instantiate value for: {identifier}")
        {
            Identifier = identifier;
        }
    }
}

