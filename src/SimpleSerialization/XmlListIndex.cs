using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml;

namespace SimpleDataSerialization
{
    /// <summary>
    /// Looks up entries of a list quickly. Made by <c>list.CreateIndex()</c>; use it to search the same
    /// list many times.
    /// </summary>
    /// <remarks>
    /// The index holds the structure from when it was made. It does not see entries that are added, removed,
    /// moved or renamed later: make a new one after such edits. Values and attributes can be changed freely.
    /// One index must not be used by several threads at once.
    /// </remarks>
    public sealed class XmlListIndex
    {
        private readonly XmlListTree tree;
        private readonly Dictionary<XmlEntry, ILookup<string, XmlEntry>> byName = new Dictionary<XmlEntry, ILookup<string, XmlEntry>>();
        private ILookup<string, XmlEntry> rootsByName;

        internal XmlListIndex(XmlListTree tree)
        {
            this.tree = tree;
        }

        /// <summary>The first element at a path such as <c>/books/book[2]/title</c>, or <c>null</c>.</summary>
        /// <param name="path">The path. See <see cref="FindAllByPath"/>.</param>
        /// <returns>The entry, or <c>null</c> if there is none.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="path"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentException"><paramref name="path"/> is not a valid path.</exception>
        public XmlEntry FindByPath(string path) => FindAllByPath(path).FirstOrDefault();

        /// <summary>All elements at a path such as <c>/books/book[2]/title</c>, in document order.</summary>
        /// <param name="path">
        /// Element names, each after a <c>/</c>, starting at the root. <c>[n]</c> selects the n-th child
        /// with that name, counting from 1; without it all of them match.
        /// </param>
        /// <returns>A new list with the same entry objects.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="path"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentException"><paramref name="path"/> is not a valid path.</exception>
        public List<XmlEntry> FindAllByPath(string path)
        {
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            string[] steps = path.Split('/');
            if (steps.Length < 2 || steps[0].Length > 0)
            {
                throw InvalidPath(path);
            }

            var found = new List<XmlEntry> { null }; // stands for the document
            foreach (string step in steps.Skip(1))
            {
                ParseStep(step, path, out string name, out int? position);
                var next = new List<XmlEntry>();
                foreach (XmlEntry parent in found)
                {
                    IEnumerable<XmlEntry> matches = ElementsByName(parent)[name];
                    if (position == null)
                    {
                        next.AddRange(matches);
                    }
                    else if (matches.ElementAtOrDefault(position.Value - 1) is XmlEntry match)
                    {
                        next.Add(match);
                    }
                }

                found = next;
            }

            return found;
        }

        /// <summary>The direct children of an entry, in order.</summary>
        /// <param name="entry">An entry of the list.</param>
        /// <returns>A new list with the same entry objects.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="entry"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentException"><paramref name="entry"/> was not in the list.</exception>
        public List<XmlEntry> GetChildren(XmlEntry entry)
        {
            Check(entry);
            return new List<XmlEntry>(tree.ChildrenOf(entry));
        }

        /// <summary>An entry and all its descendants, in document order.</summary>
        /// <param name="entry">An entry of the list.</param>
        /// <returns>A new list with the same entry objects.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="entry"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentException"><paramref name="entry"/> was not in the list.</exception>
        public List<XmlEntry> GetSubtree(XmlEntry entry)
        {
            Check(entry);
            return tree.SubtreeOf(entry);
        }

        private void Check(XmlEntry entry)
        {
            if (entry == null)
            {
                throw new ArgumentNullException(nameof(entry));
            }

            if (!tree.Contains(entry))
            {
                throw new ArgumentException("The entry was not in the list when the index was made.", nameof(entry));
            }
        }

        private ILookup<string, XmlEntry> ElementsByName(XmlEntry parent)
        {
            ILookup<string, XmlEntry> lookup = rootsByName;
            if (parent == null ? lookup == null : !byName.TryGetValue(parent, out lookup))
            {
                lookup = tree.ChildrenOf(parent).Where(e => e.Kind == XmlEntryKind.Element).ToLookup(e => e.Name);
                if (parent == null)
                {
                    rootsByName = lookup;
                }
                else
                {
                    byName.Add(parent, lookup);
                }
            }

            return lookup;
        }

        private static void ParseStep(string step, string path, out string name, out int? position)
        {
            name = step;
            position = null;

            int bracket = step.IndexOf('[');
            if (bracket >= 0)
            {
                name = step.Substring(0, bracket);
                if (!step.EndsWith("]", StringComparison.Ordinal)
                    || !int.TryParse(step.Substring(bracket + 1, step.Length - bracket - 2), NumberStyles.None, CultureInfo.InvariantCulture, out int number)
                    || number < 1)
                {
                    throw InvalidPath(path);
                }

                position = number;
            }

            try
            {
                XmlConvert.VerifyName(name);
            }
            catch (Exception e) when (e is XmlException || e is ArgumentNullException)
            {
                throw InvalidPath(path);
            }
        }

        private static ArgumentException InvalidPath(string path) =>
            new ArgumentException("'" + path + "' is not a valid path. Use element names and positions, such as /books/book[2]/title, or SelectByXPath for XPath.", nameof(path));
    }
}
