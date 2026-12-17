using System.Collections.Generic;

namespace SimpleDataSerialization.Models
{
    /// <summary>
    /// One entry of the flat list made by <c>ToList</c>: an element (or, with options,
    /// another kind of node) with its text, attributes and parent name.
    /// </summary>
    /// <remarks>
    /// The list keeps the document order. The tree is rebuilt from
    /// <see cref="NoOfChildren"/>: each entry is followed by its children and their
    /// descendants. Change the structure with the editing helpers such as
    /// <c>AppendChild</c> and <c>RemoveSubtree</c>, which keep the counts right.
    /// </remarks>
    public class XmlElement
    {
        /// <summary>
        /// Creates an entry with every field given. Used to build a list by hand.
        /// </summary>
        /// <param name="name">Element name, including any prefix (<c>p:item</c>).</param>
        /// <param name="value">Text content, or <c>null</c>.</param>
        /// <param name="attributes">Attributes (name → value), or <c>null</c> for none.</param>
        /// <param name="parent">Name of the parent node (<c>#document</c> for top-level entries). For information only.</param>
        /// <param name="noOfChildren">Number of child entries that follow this one in the list.</param>
        /// <param name="elementType">How the entry is written back.</param>
        public XmlElement(string name, string value, IDictionary<string, string> attributes, string parent, int noOfChildren, ElementType elementType)
        {
            Name = name;
            Value = value;
            Attributes = attributes;
            Parent = parent;
            NoOfChildren = noOfChildren;
            ElementType = elementType;
        }

        /// <summary>
        /// Creates an element with no content and no attributes, written as
        /// <c>&lt;name /&gt;</c>. Add it to a list with <c>AppendChild</c> or <c>InsertSibling</c>.
        /// </summary>
        /// <param name="name">Element name.</param>
        public XmlElement(string name)
            : this(name, null, null, null, 0, ElementType.Empty)
        {
        }

        /// <summary>
        /// Creates an element with text and no attributes, written as
        /// <c>&lt;name&gt;value&lt;/name&gt;</c>. Add it to a list with <c>AppendChild</c>
        /// or <c>InsertSibling</c>.
        /// </summary>
        /// <param name="name">Element name.</param>
        /// <param name="value">Text content.</param>
        public XmlElement(string name, string value)
            : this(name, value, null, null, 0, ElementType.NotEmpty)
        {
        }

        /// <summary>Element name, including any prefix (<c>p:item</c>). For the xml declaration: <c>xml</c>.</summary>
        public string Name { get; set; }

        /// <summary>
        /// Text content. Set only when the element holds exactly one text node; otherwise <c>null</c>.
        /// For the xml declaration: its content, such as <c>version="1.0"</c>.
        /// </summary>
        public string Value { get; set; }

        /// <summary>Attributes, name → value. <c>null</c> when the element has none (see <c>SetAttribute</c>).</summary>
        public IDictionary<string, string> Attributes { get; set; }

        /// <summary>Name of the parent node (<c>#document</c> for top-level entries), for information. Changing it does not move the entry.</summary>
        public string Parent { get; set; }

        /// <summary>
        /// Number of child entries that follow this one in the list. Used to rebuild the tree.
        /// Kept up to date by the editing helpers.
        /// </summary>
        public int NoOfChildren { get; internal set; }

        /// <summary>What kind of node the entry stands for.</summary>
        public ElementType ElementType { get; internal set; }

        /// <summary>
        /// Number of element ancestors when the list was made: 0 for the root element and
        /// the xml declaration, 1 for the root's children, and so on.
        /// </summary>
        public int Depth { get; internal set; }

        /// <summary>
        /// Position of the element when the list was made, for example <c>/books/book[2]/title</c>.
        /// A <c>[n]</c> index is added only when siblings share the name. <c>null</c> for entries
        /// that are not elements and for entries added by hand. Not updated by edits.
        /// </summary>
        public string Path
        {
            get
            {
                if (pathSegment == null)
                {
                    return null;
                }

                if (pathParent == null)
                {
                    return pathSegment;
                }

                // Built on demand: storing every path in full would cost O(depth²) memory.
                var segments = new List<string>();
                for (XmlElement current = this; current != null && current.pathSegment != null; current = current.pathParent)
                {
                    segments.Add(current.pathSegment);
                }

                segments.Reverse();
                return string.Concat(segments);
            }
        }

        private XmlElement pathParent;
        private string pathSegment;

        /// <summary>Path = parent's path + segment (segment starts with "/").</summary>
        internal void SetPath(XmlElement parent, string segment)
        {
            pathParent = parent;
            pathSegment = segment;
        }

        internal void CopyPathFrom(XmlElement source, XmlElement parentCopy)
        {
            pathParent = parentCopy ?? source.pathParent;
            pathSegment = source.pathSegment;
        }

        internal XmlElement PathParent => pathParent;
    }
}
