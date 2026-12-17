using System;
using System.Collections.Generic;
using System.Globalization;
using SimpleDataSerialization.Models;
using XmlElement = SimpleDataSerialization.Models.XmlElement;

namespace SimpleDataSerialization
{
    public static partial class SerializationExtensions
    {
        /// <summary>
        /// Adds <paramref name="child"/> as the last child of the entry at <paramref name="parentIndex"/>,
        /// after the parent's existing descendants, and updates the parent's child count. An
        /// <see cref="ElementType.Empty"/> parent becomes <see cref="ElementType.NotEmpty"/>.
        /// </summary>
        /// <param name="list">The list to change.</param>
        /// <param name="parentIndex">Index of the parent entry.</param>
        /// <param name="child">A new entry with no children of its own, for example <c>new XmlElement("title", "Dune")</c>.
        /// Its <see cref="XmlElement.Parent"/> and <see cref="XmlElement.Depth"/> are set.</param>
        /// <returns>The index at which <paramref name="child"/> was inserted.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="list"/> or <paramref name="child"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="parentIndex"/> is not an index of the list.</exception>
        /// <exception cref="ArgumentException"><paramref name="child"/> is already in the list or has children.</exception>
        /// <exception cref="InvalidOperationException">The parent cannot have children, or the list's child counts do not match its entries.</exception>
        public static int AppendChild(this List<XmlElement> list, int parentIndex, XmlElement child)
        {
            CheckEdit(list, parentIndex, child, nameof(parentIndex));

            XmlElement parent = list[parentIndex];
            if (IsDeclaration(parent) || (IsLeaf(parent.ElementType) && parent.ElementType != ElementType.Empty))
            {
                throw new InvalidOperationException("The entry at index " + parentIndex.ToString(CultureInfo.InvariantCulture) + " (" + parent.ElementType + ") cannot have children.");
            }

            ListStructure structure = Analyze(list);
            int index = structure.End[parentIndex];
            list.Insert(index, child);

            parent.NoOfChildren++;
            if (parent.ElementType == ElementType.Empty)
            {
                parent.ElementType = ElementType.NotEmpty;
            }

            child.Parent = parent.Name;
            child.Depth = parent.Depth + 1;
            return index;
        }

        /// <summary>
        /// Inserts <paramref name="element"/> just before the entry at <paramref name="index"/>, as
        /// its sibling, and updates the parent's child count.
        /// </summary>
        /// <param name="list">The list to change.</param>
        /// <param name="index">Index of the entry to insert before.</param>
        /// <param name="element">A new entry with no children of its own. Its <see cref="XmlElement.Parent"/> and <see cref="XmlElement.Depth"/> are set.</param>
        /// <returns><paramref name="index"/>, where <paramref name="element"/> now is.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="list"/> or <paramref name="element"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is not an index of the list.</exception>
        /// <exception cref="ArgumentException"><paramref name="element"/> is already in the list or has children.</exception>
        /// <exception cref="InvalidOperationException">The list's child counts do not match its entries.</exception>
        public static int InsertSibling(this List<XmlElement> list, int index, XmlElement element)
        {
            CheckEdit(list, index, element, nameof(index));

            ListStructure structure = Analyze(list);
            int parentIndex = structure.Parent[index];
            XmlElement sibling = list[index];
            list.Insert(index, element);

            if (parentIndex >= 0)
            {
                XmlElement parent = list[parentIndex];
                if (!IsDeclaration(element))
                {
                    parent.NoOfChildren++;
                }

                element.Parent = parent.Name;
            }
            else
            {
                element.Parent = sibling.Parent; // top level: "#document" for lists made by ToList
            }

            element.Depth = sibling.Depth;
            return index;
        }

        /// <summary>
        /// Removes the entry at <paramref name="index"/> and all its descendants, and updates the
        /// parent's child count.
        /// </summary>
        /// <param name="list">The list to change.</param>
        /// <param name="index">Index of the entry to remove.</param>
        /// <returns>The number of entries removed.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="list"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is not an index of the list.</exception>
        /// <exception cref="InvalidOperationException">The list's child counts do not match its entries.</exception>
        public static int RemoveSubtree(this List<XmlElement> list, int index)
        {
            CheckIndex(list, index, nameof(index));

            ListStructure structure = Analyze(list);
            int parentIndex = structure.Parent[index];
            if (parentIndex >= 0 && structure.Counted[index])
            {
                list[parentIndex].NoOfChildren--;
            }

            int count = structure.End[index] - index;
            list.RemoveRange(index, count);
            return count;
        }

        /// <summary>Returns the direct children of the entry at <paramref name="index"/>, in order.</summary>
        /// <param name="list">The list.</param>
        /// <param name="index">Index of the parent entry.</param>
        /// <returns>A new list holding the same entry instances.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="list"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is not an index of the list.</exception>
        /// <exception cref="InvalidOperationException">The list's child counts do not match its entries.</exception>
        public static List<XmlElement> GetChildren(this List<XmlElement> list, int index)
        {
            CheckIndex(list, index, nameof(index));

            ListStructure structure = Analyze(list);
            var children = new List<XmlElement>();
            for (int i = index + 1; i < structure.End[index]; i++)
            {
                if (structure.Parent[i] == index)
                {
                    children.Add(list[i]);
                }
            }

            return children;
        }

        /// <summary>Returns the entry at <paramref name="index"/> followed by all its descendants.</summary>
        /// <param name="list">The list.</param>
        /// <param name="index">Index of the first entry.</param>
        /// <returns>A new list holding the same entry instances. Use <see cref="Clone"/> for copies.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="list"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is not an index of the list.</exception>
        /// <exception cref="InvalidOperationException">The list's child counts do not match its entries.</exception>
        public static List<XmlElement> GetSubtree(this List<XmlElement> list, int index)
        {
            CheckIndex(list, index, nameof(index));

            ListStructure structure = Analyze(list);
            return list.GetRange(index, structure.End[index] - index);
        }

        /// <summary>
        /// Makes a deep copy of a list: new entries with copied attribute dictionaries. Handy before
        /// trying out changes.
        /// </summary>
        /// <param name="list">The list to copy.</param>
        /// <returns>A new list of new <see cref="XmlElement"/> instances (subclasses are copied as <see cref="XmlElement"/>).</returns>
        /// <exception cref="ArgumentNullException"><paramref name="list"/> is <c>null</c>.</exception>
        public static List<XmlElement> Clone(this List<XmlElement> list)
        {
            if (list == null)
            {
                throw new ArgumentNullException(nameof(list));
            }

            var copies = new Dictionary<XmlElement, XmlElement>(ReferenceComparer.Instance);
            var result = new List<XmlElement>(list.Count);
            foreach (XmlElement element in list)
            {
                if (element == null)
                {
                    result.Add(null);
                    continue;
                }

                if (!copies.TryGetValue(element, out XmlElement copy))
                {
                    copy = new XmlElement(element.Name, element.Value, CopyAttributes(element.Attributes), element.Parent, element.NoOfChildren, element.ElementType)
                    {
                        Depth = element.Depth,
                    };

                    XmlElement parentCopy = null;
                    if (element.PathParent != null)
                    {
                        copies.TryGetValue(element.PathParent, out parentCopy);
                    }

                    copy.CopyPathFrom(element, parentCopy);
                    copies.Add(element, copy);
                }

                result.Add(copy);
            }

            return result;
        }

        /// <summary>
        /// Sets an attribute, creating the <see cref="XmlElement.Attributes"/> dictionary first when it is <c>null</c>.
        /// </summary>
        /// <param name="element">The entry to change.</param>
        /// <param name="name">Attribute name.</param>
        /// <param name="value">Attribute value.</param>
        /// <returns><paramref name="element"/>, to chain calls.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="element"/> or <paramref name="name"/> is <c>null</c>.</exception>
        public static XmlElement SetAttribute(this XmlElement element, string name, string value)
        {
            if (element == null)
            {
                throw new ArgumentNullException(nameof(element));
            }

            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }

            if (element.Attributes == null)
            {
                element.Attributes = new Dictionary<string, string>();
            }

            element.Attributes[name] = value;
            return element;
        }

        private static IDictionary<string, string> CopyAttributes(IDictionary<string, string> attributes)
        {
            if (attributes == null)
            {
                return null;
            }

            return attributes is Dictionary<string, string> dictionary
                ? new Dictionary<string, string>(dictionary, dictionary.Comparer)
                : new Dictionary<string, string>(attributes);
        }

        private static void CheckIndex(List<XmlElement> list, int index, string parameterName)
        {
            if (list == null)
            {
                throw new ArgumentNullException(nameof(list));
            }

            if (index < 0 || index >= list.Count)
            {
                throw new ArgumentOutOfRangeException(parameterName, index, "Must be an index of the list.");
            }
        }

        private static void CheckEdit(List<XmlElement> list, int index, XmlElement element, string indexName)
        {
            CheckIndex(list, index, indexName);
            if (element == null)
            {
                throw new ArgumentNullException(nameof(element));
            }

            if (element.NoOfChildren != 0 && !IsLeaf(element.ElementType))
            {
                throw new ArgumentException("The new entry must not have children of its own. Add it first, then add its children with AppendChild.", nameof(element));
            }

            foreach (XmlElement existing in list)
            {
                if (ReferenceEquals(existing, element))
                {
                    throw new ArgumentException("The entry is already in the list. Use Clone or create a new entry.", nameof(element));
                }
            }
        }

        private sealed class ListStructure
        {
            public int[] Parent;   // index of the parent entry, or -1 at the top level
            public int[] End;      // index after the entry's last descendant
            public bool[] Counted; // whether the entry counts as one of its parent's children
        }

        /// <summary>
        /// Works out the tree the writer would build from the list, using the same rules.
        /// </summary>
        private static ListStructure Analyze(List<XmlElement> list)
        {
            int n = list.Count;
            var structure = new ListStructure { Parent = new int[n], End = new int[n], Counted = new bool[n] };
            var remaining = new int[n];
            var open = new Stack<int>();

            for (int i = 0; i < n; i++)
            {
                XmlElement element = list[i];
                if (element == null)
                {
                    throw new InvalidOperationException("The list contains null at index " + i.ToString(CultureInfo.InvariantCulture) + ".");
                }

                structure.Parent[i] = open.Count > 0 ? open.Peek() : -1;
                if (IsDeclaration(element))
                {
                    structure.End[i] = i + 1;
                    continue;
                }

                if (open.Count > 0)
                {
                    remaining[open.Peek()]--;
                    structure.Counted[i] = true;
                }

                remaining[i] = element.NoOfChildren;
                open.Push(i);
                if (IsLeaf(element.ElementType))
                {
                    structure.End[open.Pop()] = i + 1;
                }

                while (open.Count > 0 && remaining[open.Peek()] == 0)
                {
                    structure.End[open.Pop()] = i + 1;
                }
            }

            if (open.Count > 0)
            {
                int unclosed = open.Peek();
                throw new InvalidOperationException(
                    "The list's child counts do not match its entries: the entry at index " + unclosed.ToString(CultureInfo.InvariantCulture)
                    + " ('" + list[unclosed].Name + "') expects more children than follow it.");
            }

            return structure;
        }
    }
}
