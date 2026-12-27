using System;
using System.Collections.Generic;
using System.Linq;
using SimpleDataSerialization;
using Xunit;
using static SimpleDataSerialization.SerializationExtensions;

namespace SimpleSerialization.Tests
{
    public class EditingTests
    {
        private readonly List<XmlEntry> list = Parse("<r><a><x>1</x></a><b><y>2</y></b><c/></r>");

        private XmlEntry this[string name] => list.Single(e => e.Name == name);

        // --- plain List<T> methods ---

        [Fact]
        public void Remove_leaves_out_the_entry_and_its_descendants()
        {
            list.Remove(this["a"]);

            Assert.Equal("<r><b><y>2</y></b><c /></r>", list.ToXmlString());
        }

        [Fact]
        public void Removing_the_last_child_gives_an_empty_element()
        {
            list.RemoveAll(e => e.Name == "x" || e.Name == "y");

            Assert.Equal("<r><a /><b /><c /></r>", list.ToXmlString());
        }

        [Fact]
        public void Linq_filters_can_be_written()
        {
            Assert.Equal("<r><a><x>1</x></a><c /></r>", list.Where(e => e.Name != "b").ToXmlString());
        }

        [Fact]
        public void Add_puts_the_entry_last_in_its_parent()
        {
            list.Add(new XmlEntry("z") { Parent = this["a"] });

            Assert.Equal("<r><a><x>1</x><z /></a><b><y>2</y></b><c /></r>", list.ToXmlString());
        }

        [Fact]
        public void List_order_is_sibling_order()
        {
            list.Reverse();

            Assert.Equal("<r><c /><b><y>2</y></b><a><x>1</x></a></r>", list.ToXmlString());
        }

        [Fact]
        public void Setting_Parent_moves_a_subtree()
        {
            this["a"].Parent = this["c"];

            Assert.Equal("<r><b><y>2</y></b><c><a><x>1</x></a></c></r>", list.ToXmlString());
            Assert.Equal(3, this["x"].Depth);
        }

        [Fact]
        public void Forgetting_Parent_is_an_error_not_silent_loss()
        {
            list.Add(new XmlEntry("z"));

            Assert.Throws<System.Xml.XmlException>(() => list.ToXmlString());
        }

        [Fact]
        public void Parent_must_be_an_element_and_not_a_descendant()
        {
            Assert.Throws<InvalidOperationException>(() => this["r"].Parent = this["x"]);
            Assert.Throws<InvalidOperationException>(() => this["a"].Parent = this["a"]);
            Assert.Throws<ArgumentException>(() => this["a"].Parent = XmlEntry.Comment("c"));
            Assert.Null(this["r"].Parent);
        }

        [Fact]
        public void Name_must_not_be_empty()
        {
            Assert.Throws<ArgumentNullException>(() => new XmlEntry(null));
            Assert.Throws<ArgumentException>(() => this["a"].Name = "");
        }

        // --- helpers ---

        [Fact]
        public void AppendChild_places_the_entry_after_the_parents_descendants()
        {
            XmlEntry z = list.AppendChild(this["a"], new XmlEntry("z"));

            Assert.Equal(3, list.IndexOf(z));
            Assert.Same(this["a"], z.Parent);
            Assert.Equal("<r><a><x>1</x><z /></a><b><y>2</y></b><c /></r>", list.ToXmlString());
        }

        [Fact]
        public void InsertSibling_places_the_entry_before()
        {
            XmlEntry z = list.InsertSibling(this["b"], new XmlEntry("z"));

            Assert.Equal(3, list.IndexOf(z));
            Assert.Equal("<r><a><x>1</x></a><z /><b><y>2</y></b><c /></r>", list.ToXmlString());
        }

        [Fact]
        public void RemoveSubtree_also_removes_descendants_from_the_list()
        {
            Assert.Equal(2, list.RemoveSubtree(this["a"]));
            Assert.Equal(new[] { "r", "b", "y", "c" }, list.Select(e => e.Name));
        }

        [Fact]
        public void GetChildren_and_GetSubtree()
        {
            Assert.Equal(new[] { "a", "b", "c" }, list.GetChildren(this["r"]).Select(e => e.Name));
            Assert.Equal(new[] { "b", "y" }, list.GetSubtree(this["b"]).Select(e => e.Name));
            Assert.Empty(list.GetChildren(this["c"]));
            Assert.Equal(6, list.Count);
        }

        [Fact]
        public void Clone_is_independent()
        {
            this["a"].SetAttribute("k", "v");
            var copy = list.Clone();
            copy[1].Attributes["k"] = "changed";
            copy[2].Value = "changed";
            copy.Add(new XmlEntry("z") { Parent = copy[0] });

            Assert.Equal("<r><a k=\"v\"><x>1</x></a><b><y>2</y></b><c /></r>", list.ToXmlString());
            Assert.Equal(list.Select(e => e.Path), copy.Take(6).Select(e => e.Path));
            Assert.All(copy, e => Assert.DoesNotContain(e, list));
        }

        [Fact]
        public void A_cloned_subtree_stands_alone_and_can_be_added_elsewhere()
        {
            var copy = list.GetSubtree(this["a"]).Clone();
            Assert.Equal("<a><x>1</x></a>", copy.ToXmlString());

            copy[0].Parent = this["c"];
            list.AddRange(copy);
            Assert.Equal("<r><a><x>1</x></a><b><y>2</y></b><c><a><x>1</x></a></c></r>", list.ToXmlString());
        }

        [Fact]
        public void Helpers_check_their_arguments()
        {
            XmlEntry stranger = new XmlEntry("s");

            Assert.Throws<ArgumentNullException>(() => list.AppendChild(null, stranger));
            Assert.Throws<ArgumentNullException>(() => list.AppendChild(this["a"], null));
            Assert.Throws<ArgumentNullException>(() => ((List<XmlEntry>)null).AppendChild(stranger, stranger));
            Assert.Throws<ArgumentException>(() => list.AppendChild(stranger, new XmlEntry("t")));
            Assert.Throws<ArgumentException>(() => list.AppendChild(this["a"], this["b"]));
            Assert.Throws<ArgumentException>(() => list.InsertSibling(stranger, new XmlEntry("t")));
            Assert.Throws<ArgumentException>(() => list.RemoveSubtree(stranger));
            Assert.Throws<ArgumentException>(() => list.GetChildren(stranger));
            Assert.Throws<ArgumentNullException>(() => ((List<XmlEntry>)null).Clone());
            Assert.Throws<ArgumentNullException>(() => stranger.SetAttribute(null, "v"));

            XmlEntry comment = list.AppendChild(this["a"], XmlEntry.Comment("c"));
            Assert.Throws<ArgumentException>(() => list.AppendChild(comment, stranger));
            Assert.Equal(7, list.Count);
        }
    }
}
