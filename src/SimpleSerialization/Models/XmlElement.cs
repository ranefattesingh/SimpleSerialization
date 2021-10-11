using System.Collections.Generic;

namespace SimpleDataSerialization.Models
{
    public class XmlElement
    {
        public XmlElement(string name, string value, IDictionary<string, string> attributes, string parent, int noOfChildren, ElementType elementType)
        {
            Name = name;
            Value = value;
            Attributes = attributes;
            Parent = parent;
            NoOfChildren = noOfChildren;
            ElementType = elementType;
        }

        public string Name { get; set; }

        public string Value { get; set; }

        public IDictionary<string, string> Attributes { get; set; }

        public string Parent { get; set; }

        internal int NoOfChildren { get; set; }

        internal ElementType ElementType { get; set; }
    }
}
