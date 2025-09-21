using System;

namespace LightDI
{
    public class Handler
    {
        public Type Object { get; set; }
        public int? Index { get; set; }
        public string PropertyName { get; set; }
        public Func<ContainerInstance, object> ValueProvider { get; set; }
    }
}

