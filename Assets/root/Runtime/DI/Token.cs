using System;

namespace LightDI
{
    public sealed class Token<T>
    {
        public string Name { get; }

        public Token(string name)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
        }

        public override string ToString()
        {
            return Name;
        }
    }

    public sealed class Token
    {
        public string Name { get; }

        public Token(string name)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
        }

        public override string ToString()
        {
            return Name;
        }

        // Equality is by reference to avoid accidental collisions on name.
    }
}
