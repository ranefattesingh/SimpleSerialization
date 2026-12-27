using System;
using System.Collections.Generic;

namespace SimpleDataSerialization
{
    public static partial class SerializationExtensions
    {
        /// <summary>
        /// Adds <paramref name="child"/> as the last child of <paramref name="parent"/>, and places it
        /// in the list after the parent's other descendants.
        /// </summary>
        /// <remarks>
        /// Takes time proportional to the list. To add many entries, set <see cref="XmlEntry.Parent"/>
        /// and use <see cref="List{T}.Add"/>: the xml is the same.
        /// </remarks>
        /// <param name="list">The list.</param>
        /// <param name="parent">An element in the list.</param>
        /// <param name="child">An entry that is not in the list yet.</param>
        /// <returns><paramref name="child"/>.</returns>
        /// <exception cref="ArgumentNullException">An argument is <c>null</c>.</exception>
        /// <exception cref="ArgumentException"><paramref name="parent"/> is not in the list or not an element, or <paramref name="child"/> is already in the list.</exception>
        public static XmlEntry AppendChild(this List<XmlEntry> list, XmlEntry parent, XmlEntry child)
        {
            XmlListTree tree = CheckNew(list, parent, nameof(parent), child, nameof(child));
            var family = new HashSet<XmlEntry>(tree.SubtreeOf(parent));

            child.Parent = parent;
            list.Insert(list.FindLastIndex(family.Contains) + 1, child);
            return child;
        }

        /// <summary>Inserts <paramref name="entry"/> just before <paramref name="sibling"/>, under the same parent.</summary>
        /// <param name="list">The list.</param>
        /// <param name="sibling">An entry in the list.</param>
        /// <param name="entry">An entry that is not in the list yet.</param>
        /// <returns><paramref name="entry"/>.</returns>
        /// <exception cref="ArgumentNullException">An argument is <c>null</c>.</exception>
        /// <exception cref="ArgumentException"><paramref name="sibling"/> is not in the list, or <paramref name="entry"/> is already in it.</exception>
        public static XmlEntry InsertSibling(this List<XmlEntry> list, XmlEntry sibling, XmlEntry entry)
        {
            CheckNew(list, sibling, nameof(sibling), entry, nameof(entry));

            entry.Parent = sibling.Parent;
            list.Insert(list.IndexOf(sibling), entry);
            return entry;
        }

        /// <summary>
        /// Removes an entry and all its descendants from the list. (<see cref="List{T}.Remove"/> gives the
        /// same xml, but leaves the descendants in the list.)
        /// </summary>
        /// <param name="list">The list.</param>
        /// <param name="entry">An entry in the list.</param>
        /// <returns>The number of entries removed.</returns>
        /// <exception cref="ArgumentNullException">An argument is <c>null</c>.</exception>
        /// <exception cref="ArgumentException"><paramref name="entry"/> is not in the list.</exception>
        public static int RemoveSubtree(this List<XmlEntry> list, XmlEntry entry)
        {
            var subtree = new HashSet<XmlEntry>(list.GetSubtree(entry));
            return list.RemoveAll(subtree.Contains);
        }

        /// <summary>The direct children of an entry, in order.</summary>
        /// <param name="list">The list.</param>
        /// <param name="entry">An entry in the list.</param>
        /// <returns>A new list with the same entry objects.</returns>
        /// <exception cref="ArgumentNullException">An argument is <c>null</c>.</exception>
        /// <exception cref="ArgumentException"><paramref name="entry"/> is not in the list.</exception>
        public static List<XmlEntry> GetChildren(this List<XmlEntry> list, XmlEntry entry)
        {
            return new List<XmlEntry>(CheckContains(list, entry, nameof(entry)).ChildrenOf(entry));
        }

        /// <summary>
        /// An entry and all its descendants, in document order. To write them as a document of their
        /// own, call <see cref="Clone"/> on the result first.
        /// </summary>
        /// <param name="list">The list.</param>
        /// <param name="entry">An entry in the list.</param>
        /// <returns>A new list with the same entry objects.</returns>
        /// <exception cref="ArgumentNullException">An argument is <c>null</c>.</exception>
        /// <exception cref="ArgumentException"><paramref name="entry"/> is not in the list.</exception>
        public static List<XmlEntry> GetSubtree(this List<XmlEntry> list, XmlEntry entry)
        {
            return CheckContains(list, entry, nameof(entry)).SubtreeOf(entry);
        }

        /// <summary>
        /// A deep copy of the entries. Copies refer to each other as parents; an entry whose parent is
        /// not among <paramref name="entries"/> becomes a top-level entry in the copy.
        /// </summary>
        /// <param name="entries">The entries to copy.</param>
        /// <returns>A new list with new entries.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="entries"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentException"><paramref name="entries"/> contains <c>null</c>, or the same entry twice.</exception>
        public static List<XmlEntry> Clone(this IEnumerable<XmlEntry> entries)
        {
            if (entries == null)
            {
                throw new ArgumentNullException(nameof(entries));
            }

            var originals = new List<XmlEntry>(entries);
            _ = new XmlListTree(originals); // checks for null and duplicates

            var copies = new Dictionary<XmlEntry, XmlEntry>();
            foreach (XmlEntry original in originals)
            {
                var copy = new XmlEntry(original.Kind, original.Name, original.Value) { Position = original.Position };
                if (original.AttributesOrNull != null)
                {
                    copy.Attributes = new Dictionary<string, string>(original.AttributesOrNull);
                }

                copies.Add(original, copy);
            }

            return originals.ConvertAll(original =>
            {
                XmlEntry copy = copies[original];
                if (original.Parent != null && copies.TryGetValue(original.Parent, out XmlEntry parent))
                {
                    copy.SetParentUnchecked(parent);
                }

                return copy;
            });
        }

        private static XmlListTree CheckContains(List<XmlEntry> list, XmlEntry entry, string entryName)
        {
            if (list == null)
            {
                throw new ArgumentNullException(nameof(list));
            }

            if (entry == null)
            {
                throw new ArgumentNullException(entryName);
            }

            var tree = new XmlListTree(list);
            if (!tree.Contains(entry))
            {
                throw new ArgumentException("The entry is not in the list.", entryName);
            }

            return tree;
        }

        private static XmlListTree CheckNew(List<XmlEntry> list, XmlEntry existing, string existingName, XmlEntry added, string addedName)
        {
            XmlListTree tree = CheckContains(list, existing, existingName);
            if (added == null)
            {
                throw new ArgumentNullException(addedName);
            }

            if (tree.Contains(added))
            {
                throw new ArgumentException("The entry is already in the list. To move it, set its Parent.", addedName);
            }

            return tree;
        }
    }
}
