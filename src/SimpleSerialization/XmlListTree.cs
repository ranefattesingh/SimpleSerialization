using System;
using System.Collections.Generic;
using System.Globalization;

namespace SimpleDataSerialization
{
    /// <summary>The tree that a list stands for: siblings in list order, under their <see cref="XmlEntry.Parent"/>.</summary>
    internal sealed class XmlListTree
    {
        private static readonly List<XmlEntry> None = new List<XmlEntry>();

        private readonly List<XmlEntry> roots = new List<XmlEntry>();
        private readonly Dictionary<XmlEntry, List<XmlEntry>> children = new Dictionary<XmlEntry, List<XmlEntry>>();
        private readonly HashSet<XmlEntry> all = new HashSet<XmlEntry>();

        public XmlListTree(IEnumerable<XmlEntry> entries)
        {
            if (entries == null)
            {
                throw new ArgumentNullException(nameof(entries));
            }

            int index = 0;
            foreach (XmlEntry entry in entries)
            {
                if (entry == null)
                {
                    throw new ArgumentException("The list contains null at index " + index.ToString(CultureInfo.InvariantCulture) + ".", nameof(entries));
                }

                if (!all.Add(entry))
                {
                    throw new ArgumentException("The list contains the same entry twice, the second time at index " + index.ToString(CultureInfo.InvariantCulture) + " ('" + entry.Name + "').", nameof(entries));
                }

                List<XmlEntry> siblings = roots;
                if (entry.Parent != null && !children.TryGetValue(entry.Parent, out siblings))
                {
                    siblings = new List<XmlEntry>();
                    children.Add(entry.Parent, siblings);
                }

                siblings.Add(entry);
                index++;
            }
        }

        public bool Contains(XmlEntry entry) => all.Contains(entry);

        /// <summary>The children in order; the top-level entries for <c>null</c>.</summary>
        public List<XmlEntry> ChildrenOf(XmlEntry entry)
        {
            if (entry == null)
            {
                return roots;
            }

            return children.TryGetValue(entry, out List<XmlEntry> found) ? found : None;
        }

        /// <summary>The entry and its descendants, in document order.</summary>
        public List<XmlEntry> SubtreeOf(XmlEntry entry)
        {
            var subtree = new List<XmlEntry>();
            var pending = new Stack<XmlEntry>();
            pending.Push(entry);
            while (pending.Count > 0)
            {
                XmlEntry current = pending.Pop();
                subtree.Add(current);
                List<XmlEntry> found = ChildrenOf(current);
                for (int i = found.Count - 1; i >= 0; i--)
                {
                    pending.Push(found[i]);
                }
            }

            return subtree;
        }
    }
}
