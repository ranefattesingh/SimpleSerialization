using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml;
using SimpleDataSerialization.Models;
using XmlElement = SimpleDataSerialization.Models.XmlElement;

namespace SimpleDataSerialization
{
    /// <summary>
    /// Turns an xml document into a flat list of <see cref="XmlElement"/> entries and back.
    /// </summary>
    /// <remarks>
    /// The methods without options behave exactly as in 1.0.4, except that inputs which
    /// used to throw or crash may now work (see the change log). The overloads that take
    /// <see cref="XmlListOptions"/> or <see cref="XmlStringOptions"/> add opt-in behaviour.
    /// </remarks>
    public static partial class SerializationExtensions
    {
        /// <summary>
        /// Flattens an <see cref="XmlDocument"/> into a list of entries in document order:
        /// the xml declaration (if any), then each element followed by its descendants.
        /// </summary>
        /// <param name="xmlDocument">The document. It is not changed.</param>
        /// <returns>A new list. Text is decoded (<c>&amp;amp;</c> becomes <c>&amp;</c>).</returns>
        /// <exception cref="System.NullReferenceException"><paramref name="xmlDocument"/> is <c>null</c> (kept from 1.0.4).</exception>
        public static List<XmlElement> ToList(this XmlDocument xmlDocument)
        {
            return Flatten(xmlDocument, null);
        }

        /// <summary>
        /// Writes a list made by <see cref="ToList(XmlDocument)"/> back to xml text, on one line
        /// with a space between adjacent tags. Values are written as they are, not escaped.
        /// </summary>
        /// <param name="xmlElements">The list. It is not changed and can be written again.</param>
        /// <returns>The xml text.</returns>
        /// <exception cref="XmlException">The result is not well-formed xml.</exception>
        /// <exception cref="System.NullReferenceException"><paramref name="xmlElements"/> or one of its entries is <c>null</c> (kept from 1.0.4).</exception>
        public static string ToXmlString(this List<XmlElement> xmlElements)
        {
            string xml = Build(xmlElements, null).Replace("><", "> <");

            // Throws XmlException if the rebuilt xml is not well formed.
            new XmlDocument().LoadXml(xml);

            return xml;
        }

        /// <summary>
        /// Writes a list made by <see cref="ToList(XmlDocument)"/> back into a new <see cref="XmlDocument"/>.
        /// </summary>
        /// <param name="elements">The list. It is not changed and can be written again.</param>
        /// <returns>A new document, loaded from the text that <see cref="ToXmlString(List{XmlElement})"/> returns.</returns>
        /// <exception cref="XmlException">The result is not well-formed xml.</exception>
        /// <exception cref="System.NullReferenceException"><paramref name="elements"/> or one of its entries is <c>null</c> (kept from 1.0.4).</exception>
        public static XmlDocument ToXmlDocument(this List<XmlElement> elements)
        {
            XmlDocument xmlDocument = new XmlDocument();
            xmlDocument.LoadXml(Build(elements, null).Replace("><", "> <"));
            return xmlDocument;
        }

        // ------------------------------------------------------------------
        // Reading: XmlNode -> list
        // ------------------------------------------------------------------

        private struct PendingNode
        {
            public XmlNode Node;
            public int Depth;               // element ancestors of Node
            public XmlElement ContextEntry; // entry of the nearest element ancestor, null at document level
            public string Segment;          // "/name" or "/name[n]" when Node is an element, else null
        }

        /// <summary>
        /// Lists <paramref name="start"/> and its descendants in document order. Iterative, so
        /// deep documents do not overflow the stack. With <paramref name="options"/> <c>null</c>
        /// the entries are exactly those of 1.0.4.
        /// </summary>
        private static List<XmlElement> Flatten(XmlNode start, XmlListOptions options)
        {
            bool isDocument = start.NodeType == XmlNodeType.Document;
            var elements = new List<XmlElement>();
            var pending = new Stack<PendingNode>();
            var listed = new List<XmlNode>();

            pending.Push(new PendingNode
            {
                Node = start,
                Depth = isDocument ? 0 : ElementAncestorCount(start),
                ContextEntry = null,
                Segment = isDocument ? null : ElementPath(start),
            });

            while (pending.Count > 0)
            {
                PendingNode current = pending.Pop();
                XmlNode node = current.Node;

                listed.Clear();
                foreach (XmlNode child in node.ChildNodes)
                {
                    if (IsListed(child, node, options))
                    {
                        listed.Add(child);
                    }
                }

                int noOfChildren = 0;
                foreach (XmlNode child in listed)
                {
                    if (child.NodeType != XmlNodeType.XmlDeclaration)
                    {
                        noOfChildren++;
                    }
                }

                XmlElement entry = CreateEntry(node, noOfChildren, options);
                entry.Depth = current.Depth;
                if (current.Segment != null)
                {
                    entry.SetPath(current.ContextEntry, current.Segment);
                }

                elements.Add(entry);

                if (listed.Count == 0)
                {
                    continue;
                }

                bool nodeIsElement = node.NodeType == XmlNodeType.Element;
                XmlElement context = nodeIsElement ? entry : current.ContextEntry;
                int childDepth = nodeIsElement ? current.Depth + 1 : current.Depth;
                string[] segments = ChildElementSegments(listed);

                // Push in reverse so the first child is taken first: same order as recursion.
                for (int i = listed.Count - 1; i >= 0; i--)
                {
                    pending.Push(new PendingNode
                    {
                        Node = listed[i],
                        Depth = childDepth,
                        ContextEntry = context,
                        Segment = segments[i],
                    });
                }
            }

            elements.RemoveAll(x => x.ElementType == ElementType.Useless);
            return elements;
        }

        /// <summary>Whether <paramref name="child"/> gets its own entry.</summary>
        private static bool IsListed(XmlNode child, XmlNode parent, XmlListOptions options)
        {
            if (child.NodeType != XmlNodeType.Text)
            {
                return true; // 1.0.4: every node except text
            }

            // A single text child becomes the parent's Value. Text next to other nodes
            // is dropped in 1.0.4, and kept as a Text entry with IncludeMixedText.
            return options != null && options.IncludeMixedText && parent.ChildNodes.Count != 1;
        }

        private static XmlElement CreateEntry(XmlNode node, int noOfChildren, XmlListOptions options)
        {
            if (options != null)
            {
                string parent = node.ParentNode?.Name;
                if (options.IncludeNonElementNodes)
                {
                    switch (node.NodeType)
                    {
                        case XmlNodeType.Comment:
                            return new XmlElement(node.Name, node.Value, null, parent, 0, ElementType.Comment);
                        case XmlNodeType.CDATA:
                            return new XmlElement(node.Name, node.Value, null, parent, 0, ElementType.CData);
                        case XmlNodeType.ProcessingInstruction:
                            return new XmlElement(node.Name, node.Value, null, parent, 0, ElementType.ProcessingInstruction);
                        case XmlNodeType.DocumentType:
                            return new XmlElement(node.Name, DocumentTypeValue((XmlDocumentType)node), null, parent, 0, ElementType.DocumentType);
                    }
                }

                if (options.IncludeMixedText)
                {
                    switch (node.NodeType)
                    {
                        case XmlNodeType.Text:
                        case XmlNodeType.Whitespace:
                        case XmlNodeType.SignificantWhitespace:
                            return new XmlElement(node.Name, node.Value, null, parent, 0, ElementType.Text);
                    }
                }
            }

            return ProcessNode(node, noOfChildren);
        }

        /// <summary>The 1.0.4 entry for a node.</summary>
        private static XmlElement ProcessNode(XmlNode node, int noOfChildren)
        {
            IDictionary<string, string> attributes = null;
            if (node.Attributes != null && node.Attributes.Count > 0)
            {
                attributes = new Dictionary<string, string>();
                foreach (XmlAttribute attribute in node.Attributes)
                {
                    attributes.Add(attribute.Name, attribute.Value);
                }
            }

            string value = null;
            if (node.ChildNodes.Count == 1 && node.ChildNodes[0].NodeType == XmlNodeType.Text)
            {
                value = node.ChildNodes[0].InnerText;
            }

            ElementType elementType = ElementType.NotEmpty;
            if (node.NodeType == XmlNodeType.XmlDeclaration)
            {
                elementType = ElementType.Document;
                value = node.Value;
            }
            else if (!node.HasChildNodes && node.Value == null)
            {
                elementType = ElementType.Empty;
            }

            if (node.Name == "#document")
            {
                elementType = ElementType.Useless;
            }

            return new XmlElement(node.Name, value, attributes, node.ParentNode?.Name, noOfChildren, elementType);
        }

        private static string DocumentTypeValue(XmlDocumentType documentType)
        {
            var sb = new StringBuilder();
            if (documentType.PublicId != null)
            {
                sb.Append("PUBLIC ").Append(Quote(documentType.PublicId)).Append(' ').Append(Quote(documentType.SystemId ?? string.Empty));
            }
            else if (documentType.SystemId != null)
            {
                sb.Append("SYSTEM ").Append(Quote(documentType.SystemId));
            }

            if (!string.IsNullOrEmpty(documentType.InternalSubset))
            {
                if (sb.Length > 0)
                {
                    sb.Append(' ');
                }

                sb.Append('[').Append(documentType.InternalSubset).Append(']');
            }

            return sb.ToString();
        }

        private static string Quote(string literal)
        {
            char quote = literal.IndexOf('"') >= 0 ? '\'' : '"';
            return quote + literal + quote;
        }

        /// <summary>Path segments for the listed children: element children get one, others <c>null</c>.</summary>
        private static string[] ChildElementSegments(List<XmlNode> children)
        {
            var paths = new string[children.Count];
            Dictionary<string, int> totals = null;
            foreach (XmlNode child in children)
            {
                if (child.NodeType == XmlNodeType.Element)
                {
                    totals = totals ?? new Dictionary<string, int>();
                    totals.TryGetValue(child.Name, out int total);
                    totals[child.Name] = total + 1;
                }
            }

            if (totals == null)
            {
                return paths;
            }

            var seen = new Dictionary<string, int>();
            for (int i = 0; i < children.Count; i++)
            {
                XmlNode child = children[i];
                if (child.NodeType != XmlNodeType.Element)
                {
                    continue;
                }

                seen.TryGetValue(child.Name, out int position);
                seen[child.Name] = ++position;
                paths[i] = totals[child.Name] > 1
                    ? "/" + child.Name + "[" + position.ToString(CultureInfo.InvariantCulture) + "]"
                    : "/" + child.Name;
            }

            return paths;
        }

        /// <summary>Absolute path of an element that is not reached from the document node.</summary>
        private static string ElementPath(XmlNode node)
        {
            var parts = new List<string>();
            for (XmlNode current = node; current != null && current.NodeType == XmlNodeType.Element; current = current.ParentNode)
            {
                XmlNode parent = current.ParentNode;
                int position = 0;
                int total = 0;
                if (parent != null)
                {
                    foreach (XmlNode sibling in parent.ChildNodes)
                    {
                        if (sibling.NodeType == XmlNodeType.Element && sibling.Name == current.Name)
                        {
                            total++;
                            if (sibling == current)
                            {
                                position = total;
                            }
                        }
                    }
                }

                parts.Add(total > 1
                    ? current.Name + "[" + position.ToString(CultureInfo.InvariantCulture) + "]"
                    : current.Name);
            }

            parts.Reverse();
            return "/" + string.Join("/", parts);
        }

        private static int ElementAncestorCount(XmlNode node)
        {
            int count = 0;
            for (XmlNode parent = node.ParentNode; parent != null; parent = parent.ParentNode)
            {
                if (parent.NodeType == XmlNodeType.Element)
                {
                    count++;
                }
            }

            return count;
        }

        // ------------------------------------------------------------------
        // Writing: list -> xml text
        // ------------------------------------------------------------------

        /// <summary>
        /// Builds the xml text without formatting. With <paramref name="options"/> <c>null</c>
        /// this is exactly the 1.0.4 algorithm before its <c>"&gt;&lt;"</c> replacement.
        /// </summary>
        private static string Build(IEnumerable<XmlElement> xmlElements, XmlStringOptions options)
        {
            using (var writer = new StringWriter(CultureInfo.InvariantCulture))
            {
                Write(xmlElements, writer, options);
                return writer.ToString();
            }
        }

        /// <summary>
        /// The 1.0.4 writer. 1.0.4 counted down <c>NoOfChildren</c> on the entries themselves,
        /// which used up the list (known issue 1). Here the counts are kept in a local table,
        /// keyed by entry instance so that a list holding the same instance twice behaves as before.
        /// </summary>
        private static void Write(IEnumerable<XmlElement> xmlElements, TextWriter writer, XmlStringOptions options)
        {
            bool escape = options != null && options.EscapeValues;
            bool writeValueOfEmpty = options != null && options.WriteValueOfEmptyElements;

            var stack = new Stack<XmlElement>();
            var remaining = new Dictionary<XmlElement, int>(ReferenceComparer.Instance);
            int index = 0;

            foreach (XmlElement element in xmlElements)
            {
                if (element == null && options != null)
                {
                    throw new System.ArgumentException("The list contains null at index " + index.ToString(CultureInfo.InvariantCulture) + ".", nameof(xmlElements));
                }

                index++;

                if (element.ElementType == ElementType.Document
                    && !string.IsNullOrWhiteSpace(element.Value)
                    && element.Name.Equals("xml"))
                {
                    writer.Write("<?xml ");
                    writer.Write(element.Value);
                    writer.Write("?>");
                    continue;
                }

                if (stack.Count > 0)
                {
                    XmlElement parent = stack.Peek();
                    remaining[parent] = remaining[parent] - 1;
                }

                stack.Push(element);
                if (!remaining.ContainsKey(element))
                {
                    remaining[element] = element.NoOfChildren;
                }

                WriteStart(writer, element, escape, writeValueOfEmpty);

                if (IsLeaf(element.ElementType))
                {
                    stack.Pop();
                }

                while (stack.Count > 0 && remaining[stack.Peek()] == 0)
                {
                    XmlElement closing = stack.Pop();
                    writer.Write(escape ? EscapeText(closing.Value) : closing.Value ?? string.Empty);
                    writer.Write("</");
                    writer.Write(closing.Name);
                    writer.Write(">");
                }
            }
        }

        private static void WriteStart(TextWriter writer, XmlElement element, bool escape, bool writeValueOfEmpty)
        {
            switch (element.ElementType)
            {
                case ElementType.Comment:
                    writer.Write("<!--");
                    writer.Write(element.Value);
                    writer.Write("-->");
                    return;
                case ElementType.CData:
                    writer.Write("<![CDATA[");
                    writer.Write(element.Value);
                    writer.Write("]]>");
                    return;
                case ElementType.ProcessingInstruction:
                    writer.Write("<?");
                    writer.Write(element.Name);
                    if (!string.IsNullOrEmpty(element.Value))
                    {
                        writer.Write(" ");
                        writer.Write(element.Value);
                    }

                    writer.Write("?>");
                    return;
                case ElementType.DocumentType:
                    writer.Write("<!DOCTYPE ");
                    writer.Write(element.Name);
                    if (!string.IsNullOrEmpty(element.Value))
                    {
                        writer.Write(" ");
                        writer.Write(element.Value);
                    }

                    writer.Write(">");
                    return;
                case ElementType.Text:
                    writer.Write(escape ? EscapeText(element.Value) : element.Value);
                    return;
            }

            writer.Write("<");
            writer.Write(element.Name);

            if (element.Attributes != null && element.Attributes.Count > 0)
            {
                foreach (KeyValuePair<string, string> attribute in element.Attributes)
                {
                    writer.Write(" ");
                    writer.Write(attribute.Key);
                    writer.Write("=");
                    writer.Write("\"");
                    writer.Write(escape ? EscapeAttribute(attribute.Value) : attribute.Value);
                    writer.Write("\"");
                }
            }

            if (element.ElementType != ElementType.Empty)
            {
                writer.Write(">");
            }
            else if (writeValueOfEmpty && !string.IsNullOrEmpty(element.Value))
            {
                writer.Write(">");
                writer.Write(escape ? EscapeText(element.Value) : element.Value);
                writer.Write("</");
                writer.Write(element.Name);
                writer.Write(">");
            }
            else
            {
                writer.Write(" />");
            }
        }

        /// <summary>Entries that never have children in the written xml.</summary>
        private static bool IsLeaf(ElementType elementType)
        {
            switch (elementType)
            {
                case ElementType.Empty:
                case ElementType.Comment:
                case ElementType.CData:
                case ElementType.ProcessingInstruction:
                case ElementType.DocumentType:
                case ElementType.Text:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Whether the writer treats the entry as the xml declaration (same test as 1.0.4, without its NullReferenceException).</summary>
        private static bool IsDeclaration(XmlElement element)
        {
            return element.ElementType == ElementType.Document
                && !string.IsNullOrWhiteSpace(element.Value)
                && string.Equals(element.Name, "xml");
        }

        private static string EscapeText(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return value ?? string.Empty;
            }

            var sb = new StringBuilder(value.Length + 16);
            foreach (char c in value)
            {
                switch (c)
                {
                    case '&': sb.Append("&amp;"); break;
                    case '<': sb.Append("&lt;"); break;
                    case '>': sb.Append("&gt;"); break;
                    case '\r': sb.Append("&#xD;"); break;
                    default: sb.Append(c); break;
                }
            }

            return sb.ToString();
        }

        private static string EscapeAttribute(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return value ?? string.Empty;
            }

            var sb = new StringBuilder(value.Length + 16);
            foreach (char c in value)
            {
                switch (c)
                {
                    case '&': sb.Append("&amp;"); break;
                    case '<': sb.Append("&lt;"); break;
                    case '>': sb.Append("&gt;"); break;
                    case '"': sb.Append("&quot;"); break;
                    case '\r': sb.Append("&#xD;"); break;
                    case '\n': sb.Append("&#xA;"); break;
                    case '\t': sb.Append("&#x9;"); break;
                    default: sb.Append(c); break;
                }
            }

            return sb.ToString();
        }

        private sealed class ReferenceComparer : IEqualityComparer<XmlElement>
        {
            public static readonly ReferenceComparer Instance = new ReferenceComparer();

            public bool Equals(XmlElement x, XmlElement y) => ReferenceEquals(x, y);

            public int GetHashCode(XmlElement obj) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj);
        }
    }
}
