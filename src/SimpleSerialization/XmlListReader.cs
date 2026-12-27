using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml;

namespace SimpleDataSerialization
{
    /// <summary>Makes the list from an <see cref="XmlNode"/>. Iterative, so deep documents do not overflow the stack.</summary>
    internal static class XmlListReader
    {
        private struct Pending
        {
            public XmlNode Node;
            public XmlEntry Parent;
            public string Segment; // "/name" or "/name[n]" for elements, else null
        }

        public static List<XmlEntry> Read(XmlNode start, XmlListOptions options)
        {
            var entries = new List<XmlEntry>();
            var pending = new Stack<Pending>();

            if (start.NodeType == XmlNodeType.Document)
            {
                Push(pending, Contents(start, options), null);
            }
            else
            {
                pending.Push(new Pending { Node = start, Segment = PathOf(start) });
            }

            while (pending.Count > 0)
            {
                Pending current = pending.Pop();
                XmlEntry entry = CreateEntry(current.Node, options);
                entry.SetParentUnchecked(current.Parent);
                entries.Add(entry);

                if (entry.Kind != XmlEntryKind.Element)
                {
                    continue;
                }

                entry.Position = new XmlEntryPosition(current.Parent?.Position, current.Segment);

                List<XmlNode> contents = Contents(current.Node, options);
                if (contents.Count == 0)
                {
                    entry.Value = ((XmlElement)current.Node).IsEmpty ? null : string.Empty;
                }
                else if (contents.All(node => IsText(node, options)))
                {
                    entry.Value = string.Concat(contents.Select(node => node.Value));
                }
                else
                {
                    if (!options.IncludeMixedText && contents.Any(node => node.NodeType == XmlNodeType.Element))
                    {
                        contents.RemoveAll(node => IsText(node, options));
                    }

                    Push(pending, contents, entry);
                }
            }

            return entries;
        }

        /// <summary>The child nodes to read, in order.</summary>
        private static List<XmlNode> Contents(XmlNode parent, XmlListOptions options)
        {
            var contents = new List<XmlNode>();
            var open = new Stack<XmlNode>();
            XmlNode node = parent.FirstChild;

            while (node != null || open.Count > 0)
            {
                if (node == null)
                {
                    node = open.Pop().NextSibling;
                    continue;
                }

                if (!options.IncludeNonElementNodes)
                {
                    if (node.NodeType == XmlNodeType.EntityReference)
                    {
                        // Its content takes the place of the reference.
                        open.Push(node);
                        node = node.FirstChild;
                        continue;
                    }

                    if (node.NodeType == XmlNodeType.Comment
                        || node.NodeType == XmlNodeType.ProcessingInstruction
                        || node.NodeType == XmlNodeType.DocumentType)
                    {
                        node = node.NextSibling;
                        continue;
                    }
                }

                contents.Add(node);
                node = node.NextSibling;
            }

            return contents;
        }

        private static bool IsText(XmlNode node, XmlListOptions options)
        {
            switch (node.NodeType)
            {
                case XmlNodeType.Text:
                case XmlNodeType.Whitespace:
                case XmlNodeType.SignificantWhitespace:
                    return true;
                case XmlNodeType.CDATA:
                    return !options.IncludeNonElementNodes;
                default:
                    return false;
            }
        }

        private static void Push(Stack<Pending> pending, List<XmlNode> nodes, XmlEntry parent)
        {
            string[] segments = PathSegments(nodes);

            // In reverse, so that the first node is taken first.
            for (int i = nodes.Count - 1; i >= 0; i--)
            {
                pending.Push(new Pending { Node = nodes[i], Parent = parent, Segment = segments[i] });
            }
        }

        private static XmlEntry CreateEntry(XmlNode node, XmlListOptions options)
        {
            if (IsText(node, options))
            {
                return XmlEntry.Text(node.Value);
            }

            switch (node.NodeType)
            {
                case XmlNodeType.Element:
                    var element = new XmlEntry(node.Name);
                    foreach (XmlAttribute attribute in node.Attributes)
                    {
                        element.Attributes.Add(attribute.Name, attribute.Value);
                    }

                    return element;
                case XmlNodeType.XmlDeclaration:
                    return XmlEntry.Declaration(node.Value);
                case XmlNodeType.CDATA:
                    return XmlEntry.CData(node.Value);
                case XmlNodeType.Comment:
                    return XmlEntry.Comment(node.Value);
                case XmlNodeType.ProcessingInstruction:
                    return XmlEntry.ProcessingInstruction(node.Name, node.Value);
                case XmlNodeType.DocumentType:
                    return new XmlEntry(XmlEntryKind.DocumentType, node.Name, DocumentTypeValue((XmlDocumentType)node));
                case XmlNodeType.EntityReference:
                    return new XmlEntry(XmlEntryKind.EntityReference, node.Name, null);
                default:
                    throw new XmlException("Unexpected node of type " + node.NodeType + ".");
            }
        }

        private static string DocumentTypeValue(XmlDocumentType documentType)
        {
            var parts = new List<string>();
            if (documentType.PublicId != null)
            {
                parts.Add("PUBLIC " + Quote(documentType.PublicId) + " " + Quote(documentType.SystemId ?? string.Empty));
            }
            else if (documentType.SystemId != null)
            {
                parts.Add("SYSTEM " + Quote(documentType.SystemId));
            }

            if (!string.IsNullOrEmpty(documentType.InternalSubset))
            {
                parts.Add("[" + documentType.InternalSubset + "]");
            }

            return parts.Count == 0 ? null : string.Join(" ", parts);
        }

        private static string Quote(string literal)
        {
            char quote = literal.IndexOf('"') >= 0 ? '\'' : '"';
            return quote + literal + quote;
        }

        /// <summary>The path segment of each element in <paramref name="siblings"/>; <c>null</c> for other nodes.</summary>
        private static string[] PathSegments(List<XmlNode> siblings)
        {
            var totals = new Dictionary<string, int>();
            foreach (XmlNode node in siblings)
            {
                if (node.NodeType == XmlNodeType.Element)
                {
                    totals.TryGetValue(node.Name, out int total);
                    totals[node.Name] = total + 1;
                }
            }

            var segments = new string[siblings.Count];
            var seen = new Dictionary<string, int>();
            for (int i = 0; i < siblings.Count; i++)
            {
                if (siblings[i].NodeType == XmlNodeType.Element)
                {
                    string name = siblings[i].Name;
                    seen.TryGetValue(name, out int position);
                    seen[name] = ++position;
                    segments[i] = Segment(name, position, totals[name]);
                }
            }

            return segments;
        }

        private static string Segment(string name, int position, int total)
        {
            return total > 1
                ? "/" + name + "[" + position.ToString(CultureInfo.InvariantCulture) + "]"
                : "/" + name;
        }

        /// <summary>The full path of an element in its document.</summary>
        private static string PathOf(XmlNode element)
        {
            var path = new List<string>();
            for (XmlNode current = element; current != null && current.NodeType == XmlNodeType.Element; current = current.ParentNode)
            {
                int position = 1;
                int total = 1;
                for (XmlNode node = current.PreviousSibling; node != null; node = node.PreviousSibling)
                {
                    if (node.NodeType == XmlNodeType.Element && node.Name == current.Name)
                    {
                        position++;
                        total++;
                    }
                }

                for (XmlNode node = current.NextSibling; node != null; node = node.NextSibling)
                {
                    if (node.NodeType == XmlNodeType.Element && node.Name == current.Name)
                    {
                        total++;
                    }
                }

                path.Add(Segment(current.Name, position, total));
            }

            path.Reverse();
            return string.Concat(path);
        }
    }
}
