using System;

namespace HumHum.Backend.Attributes
{
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public class CollectionAttribute : Attribute
    {
        public string Name { get; }

        public CollectionAttribute(string name)
        {
            Name = name;
        }
    }
}
