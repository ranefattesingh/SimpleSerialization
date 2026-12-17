using System;
using System.Collections.Generic;
using System.Linq;
using SimpleDataSerialization;
using SimpleDataSerialization.Models;
using Xunit;
using XmlElement = SimpleDataSerialization.Models.XmlElement;

namespace SimpleSerialization.Tests
{
    /// <summary>AppendChild, InsertSibling, RemoveSubtree, GetChildren, GetSubtree, Clone, SetAttribute.</summary>
    public class EditingHelpersTests
    {
        private const string Books = "<?xml version=\"1.0\"?><books><book id=\"1\"><title>Dune</title></book><book id=\"2\"><title>Emma</title><year>1815</year></book></books>";

        [Fact]
        public void AppendChild_adds_after_the_parents_descendants()
        {
            var list = SerializationExtensions.Parse(Books);
            int first = list.FindIndex(e => e.Name == "book");

            int index = list.AppendChild(first, new XmlElement("year", "1965"));

            Assert.Equal(4, index);
            Assert.Equal("books", list[first].Parent);
            Assert.Equal("book", list[index].Parent);
            Assert.Equal(2, list[index].Depth);
            Assert.Equal(
                "<?xml version=\"1.0\"?> <books> <book id=\"1\"> <title>Dune</title> <year>1965</year> </book> <book id=\"2\"> <title>Emma</title> <year>1815</year> </book> </books>",
                list.ToXmlString());
        }

        [Fact]
        public void AppendChild_to_an_empty_element_makes_it_not_empty()
        {
            var list = SerializationExtensions.Parse("<a><b/></a>");

            list.AppendChild(1, new XmlElement("c"));

            Assert.Equal(ElementType.NotEmpty, list[1].ElementType);
            Assert.Equal("<a> <b> <c /> </b> </a>", list.ToXmlString());
        }

        [Fact]
        public void AppendChild_can_build_a_subtree_step_by_step()
        {
            var list = SerializationExtensions.Parse("<books/>");

            int book = list.AppendChild(0, new XmlElement("book").SetAttribute("id", "3"));
            list.AppendChild(book, new XmlElement("title", "Ulysses"));
            list.AppendChild(book, new XmlElement("year", "1922"));
            list.AppendChild(0, new XmlElement("shelf"));

            Assert.Equal("<books> <book id=\"3\"> <title>Ulysses</title> <year>1922</year> </book> <shelf /> </books>", list.ToXmlString());
        }

        [Fact]
        public void InsertSibling_inserts_before_and_counts_the_new_child()
        {
            var list = SerializationExtensions.Parse("<r><b>2</b></r>");

            list.InsertSibling(1, new XmlElement("a", "1"));

            Assert.Equal(2, list[0].NoOfChildren);
            Assert.Equal("r", list[1].Parent);
            Assert.Equal("<r> <a>1</a> <b>2</b> </r>", list.ToXmlString());
        }

        [Fact]
        public void InsertSibling_before_the_root_adds_a_top_level_node()
        {
            var list = SerializationExtensions.Parse("<?xml version=\"1.0\"?><r/>");

            list.InsertSibling(1, new XmlElement("#comment", " generated ", null, null, 0, ElementType.Comment));

            Assert.Equal("<?xml version=\"1.0\"?> <!-- generated --> <r />", list.ToXmlString());
        }

        [Fact]
        public void RemoveSubtree_removes_descendants_and_updates_the_parent()
        {
            var list = SerializationExtensions.Parse(Books);
            int second = list.FindLastIndex(e => e.Name == "book");

            int removed = list.RemoveSubtree(second);

            Assert.Equal(3, removed);
            Assert.Equal(1, list[1].NoOfChildren);
            Assert.Equal("<?xml version=\"1.0\"?> <books> <book id=\"1\"> <title>Dune</title> </book> </books>", list.ToXmlString());
        }

        [Fact]
        public void RemoveSubtree_of_a_leaf_removes_one_entry()
        {
            var list = SerializationExtensions.Parse("<a><b>1</b><c>2</c></a>");

            Assert.Equal(1, list.RemoveSubtree(1)); // the edit that throws in known issue 7
            Assert.Equal("<a> <c>2</c> </a>", list.ToXmlString());
        }

        [Fact]
        public void GetChildren_and_GetSubtree()
        {
            var list = SerializationExtensions.Parse(Books);
            int books = 1;

            Assert.Equal(new[] { "1", "2" }, list.GetChildren(books).Select(e => e.Attributes["id"]));
            Assert.Equal(new[] { "book", "title", "year" }, list.GetSubtree(4).Select(e => e.Name));
            Assert.Empty(list.GetChildren(3));
        }

        [Fact]
        public void Helpers_report_lists_whose_counts_do_not_match()
        {
            var list = SerializationExtensions.Parse("<a><b>1</b><c>2</c></a>");
            list.RemoveAt(2); // plain List<T>.RemoveAt leaves a expecting two children

            var ex = Assert.Throws<InvalidOperationException>(() => list.GetChildren(0));
            Assert.Contains("index 0", ex.Message);
        }

        [Fact]
        public void Helpers_validate_arguments()
        {
            var list = SerializationExtensions.Parse("<a><!--x--><b/></a>", new XmlListOptions { IncludeNonElementNodes = true });

            Assert.Throws<ArgumentNullException>(() => ((List<XmlElement>)null).AppendChild(0, new XmlElement("x")));
            Assert.Throws<ArgumentNullException>(() => list.AppendChild(0, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => list.AppendChild(9, new XmlElement("x")));
            Assert.Throws<ArgumentOutOfRangeException>(() => list.RemoveSubtree(-1));
            Assert.Throws<ArgumentException>(() => list.AppendChild(0, list[2]));                    // already in the list
            Assert.Throws<ArgumentException>(() => list.AppendChild(0, new XmlElement("x", null, null, null, 1, ElementType.NotEmpty)));
            Assert.Throws<InvalidOperationException>(() => list.AppendChild(1, new XmlElement("x"))); // a comment has no children
        }

        [Fact]
        public void Clone_is_a_deep_copy()
        {
            var list = SerializationExtensions.Parse(Books);

            var copy = list.Clone();
            copy[2].Attributes["id"] = "99";
            copy[3].Value = "changed";
            copy.RemoveSubtree(4);

            Assert.Equal(Xml.Describe(SerializationExtensions.Parse(Books)), Xml.Describe(list));
            Assert.Equal(list.ToXmlString(), SerializationExtensions.Parse(Books).ToXmlString());
            Assert.Contains("id=\"99\"", copy.ToXmlString());
            Assert.Equal(list[3].Path, copy[3].Path);
        }

        [Fact]
        public void SetAttribute_creates_the_dictionary()
        {
            var list = SerializationExtensions.Parse("<a/>");

            list[0].SetAttribute("k", "v").SetAttribute("n", "1");

            Assert.Equal("<a k=\"v\" n=\"1\" />", list.ToXmlString());
        }

        [Fact]
        public void New_constructors_pick_the_element_type()
        {
            Assert.Equal(ElementType.Empty, new XmlElement("a").ElementType);
            Assert.Equal(ElementType.NotEmpty, new XmlElement("a", "v").ElementType);
            Assert.Null(new XmlElement("a").Attributes);
        }
    }
}
