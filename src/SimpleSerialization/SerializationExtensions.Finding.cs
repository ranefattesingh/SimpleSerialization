using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace SimpleDataSerialization
{
    public static partial class SerializationExtensions
    {
        /// <summary>
        /// Makes an index for searching the list many times. Each search on the list itself goes through
        /// the whole list; the index does that only once.
        /// </summary>
        /// <param name="list">The list.</param>
        /// <returns>An index of the list as it is now.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="list"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentException"><paramref name="list"/> contains <c>null</c>, or the same entry twice.</exception>
        public static XmlListIndex CreateIndex(this List<XmlEntry> list)
        {
            if (list == null)
            {
                throw new ArgumentNullException(nameof(list));
            }

            return new XmlListIndex(new XmlListTree(list));
        }

        /// <summary>
        /// The first element at a path such as <c>/books/book[2]/title</c>, or <c>null</c>.
        /// See <see cref="FindAllByPath"/>.
        /// </summary>
        /// <param name="list">The list.</param>
        /// <param name="path">The path.</param>
        /// <returns>The entry, or <c>null</c> if there is none.</returns>
        /// <exception cref="ArgumentNullException">An argument is <c>null</c>.</exception>
        /// <exception cref="ArgumentException"><paramref name="path"/> is not a valid path.</exception>
        public static XmlEntry FindByPath(this List<XmlEntry> list, string path) => list.CreateIndex().FindByPath(path);

        /// <summary>
        /// All elements at a path such as <c>/books/book[2]/title</c>, in document order. The path is
        /// compared with where the elements are now, not with <see cref="XmlEntry.Path"/>.
        /// </summary>
        /// <param name="list">The list. To search it many times, use <see cref="CreateIndex"/>.</param>
        /// <param name="path">
        /// Element names, each after a <c>/</c>, starting at the root. <c>[n]</c> selects the n-th child
        /// with that name, counting from 1; without it all of them match. For anything else, use
        /// <see cref="SelectByXPath"/>.
        /// </param>
        /// <returns>A new list with the same entry objects.</returns>
        /// <exception cref="ArgumentNullException">An argument is <c>null</c>.</exception>
        /// <exception cref="ArgumentException"><paramref name="path"/> is not a valid path.</exception>
        public static List<XmlEntry> FindAllByPath(this List<XmlEntry> list, string path) => list.CreateIndex().FindAllByPath(path);

        /// <summary>
        /// All elements that an XPath 1.0 expression selects, in document order, for example
        /// <c>//book[@id='2' and price &gt; 10]/title</c>.
        /// </summary>
        /// <remarks>Builds a temporary <see cref="XmlDocument"/> on each call, so the list must form a well-formed document.</remarks>
        /// <param name="list">The list.</param>
        /// <param name="xpath">An expression that selects elements.</param>
        /// <param name="namespaces">
        /// The namespace prefixes used in <paramref name="xpath"/>, or <c>null</c> for those declared on the
        /// root element. As always in XPath, elements in a default namespace need a prefix.
        /// </param>
        /// <returns>A new list with the same entry objects.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="list"/> or <paramref name="xpath"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentException"><paramref name="xpath"/> selects something other than elements, such as attributes or text.</exception>
        /// <exception cref="System.Xml.XPath.XPathException"><paramref name="xpath"/> is not valid.</exception>
        /// <exception cref="XmlException">The list does not form a well-formed document.</exception>
        public static List<XmlEntry> SelectByXPath(this List<XmlEntry> list, string xpath, XmlNamespaceManager namespaces = null)
        {
            if (list == null)
            {
                throw new ArgumentNullException(nameof(list));
            }

            if (xpath == null)
            {
                throw new ArgumentNullException(nameof(xpath));
            }

            XmlDocument document = list.ToXmlDocument();

            // Element n of the document was written from element n of the tree.
            var tree = new XmlListTree(list);
            var entries = new Dictionary<XmlNode, XmlEntry>();
            using (IEnumerator<XmlNode> nodes = Elements(document).GetEnumerator())
            {
                foreach (XmlEntry entry in tree.ChildrenOf(null).SelectMany(tree.SubtreeOf).Where(e => e.Kind == XmlEntryKind.Element))
                {
                    nodes.MoveNext();
                    entries.Add(nodes.Current, entry);
                }
            }

            var found = new List<XmlEntry>();
            foreach (XmlNode node in document.SelectNodes(xpath, namespaces ?? RootNamespaces(document)))
            {
                if (node.NodeType != XmlNodeType.Element)
                {
                    throw new ArgumentException("The expression selects a node of type " + node.NodeType + ". Only elements can be selected.", nameof(xpath));
                }

                if (entries.TryGetValue(node, out XmlEntry entry)) // not if it comes from an entity
                {
                    found.Add(entry);
                }
            }

            return found;
        }

        /// <summary>The elements in document order, without those inside entity references. Iterative.</summary>
        private static IEnumerable<XmlNode> Elements(XmlDocument document)
        {
            XmlNode node = document.DocumentElement;
            while (node != null)
            {
                bool isElement = node.NodeType == XmlNodeType.Element;
                if (isElement)
                {
                    yield return node;
                }

                if (isElement && node.FirstChild != null)
                {
                    node = node.FirstChild;
                    continue;
                }

                while (node != document.DocumentElement && node.NextSibling == null)
                {
                    node = node.ParentNode;
                }

                node = node == document.DocumentElement ? null : node.NextSibling;
            }
        }

        private static XmlNamespaceManager RootNamespaces(XmlDocument document)
        {
            var namespaces = new XmlNamespaceManager(document.NameTable);
            foreach (XmlAttribute attribute in document.DocumentElement.Attributes)
            {
                if (attribute.Prefix == "xmlns")
                {
                    namespaces.AddNamespace(attribute.LocalName, attribute.Value);
                }
            }

            return namespaces;
        }
    }
}
