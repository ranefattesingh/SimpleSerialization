using System.Collections.Generic;
using System.Linq;
using SimpleDataSerialization;
using Xunit;

namespace SimpleSerialization.Tests
{
    public class ToListTests
    {
        private const string Books =
            "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
            "<books>\n" +
            "  <book id=\"1\" lang=\"en\"><title>Dune</title><author>Frank Herbert</author></book>\n" +
            "  <book id=\"2\" />\n" +
            "</books>";

        [Fact]
        public void Lists_declaration_and_elements_in_document_order()
        {
            var list = Xml.Load(Books).ToList();

            Assert.Equal(
                "xml | version=\"1.0\" encoding=\"utf-8\" | null | #document\n" +
                "books | null | null | #document\n" +
                "book | null | {id=1,lang=en} | books\n" +
                "title | Dune | null | book\n" +
                "author | Frank Herbert | null | book\n" +
                "book | null | {id=2} | books",
                Xml.Describe(list));
        }

        [Fact]
        public void Document_without_declaration_has_no_xml_entry()
        {
            var list = Xml.Load("<root><a>1</a></root>").ToList();

            Assert.Equal(new[] { "root", "a" }, list.Select(e => e.Name));
        }

        [Fact]
        public void Document_node_itself_is_not_listed()
        {
            var list = Xml.Load(Books).ToList();

            Assert.DoesNotContain(list, e => e.Name == "#document");
        }

        [Fact]
        public void Top_level_entries_have_document_as_parent()
        {
            var list = Xml.Load(Books).ToList();

            Assert.Equal("#document", list.Single(e => e.Name == "books").Parent);
            Assert.Equal("#document", list.Single(e => e.Name == "xml").Parent);
        }

        [Fact]
        public void Attributes_are_null_when_element_has_none()
        {
            var list = Xml.Load("<a><b/></a>").ToList();

            Assert.All(list, e => Assert.Null(e.Attributes));
        }

        [Fact]
        public void Attributes_keep_document_order()
        {
            var list = Xml.Load("<a z=\"1\" a=\"2\" m=\"3\" />").ToList();

            Assert.Equal(new[] { "z", "a", "m" }, list[0].Attributes.Keys);
            Assert.Equal(new[] { "1", "2", "3" }, list[0].Attributes.Values);
        }

        [Fact]
        public void Value_is_set_only_for_elements_whose_only_child_is_text()
        {
            var list = Xml.Load("<root><leaf>text</leaf><parent><child>x</child></parent><empty/></root>").ToList();

            Assert.Null(list.Single(e => e.Name == "root").Value);
            Assert.Equal("text", list.Single(e => e.Name == "leaf").Value);
            Assert.Null(list.Single(e => e.Name == "parent").Value);
            Assert.Null(list.Single(e => e.Name == "empty").Value);
        }

        [Theory]
        [InlineData("<a>Tom &amp; Jerry</a>", "Tom & Jerry")]
        [InlineData("<a>1 &lt; 2</a>", "1 < 2")]
        [InlineData("<a>&#169; 2021</a>", "© 2021")]
        [InlineData("<a>  padded  </a>", "  padded  ")]
        public void Values_are_decoded_text(string xml, string expected)
        {
            Assert.Equal(expected, Xml.Load(xml).ToList()[0].Value);
        }

        [Fact]
        public void Attribute_values_are_decoded()
        {
            var list = Xml.Load("<a t='say &quot;hi&quot; &amp; bye' />").ToList();

            Assert.Equal("say \"hi\" & bye", list[0].Attributes["t"]);
        }

        [Fact]
        public void Whitespace_between_elements_is_not_listed()
        {
            var list = Xml.Load("<a>\n  <b>1</b>\n  <c>2</c>\n</a>").ToList();

            Assert.Equal(new[] { "a", "b", "c" }, list.Select(e => e.Name));
        }

        [Fact]
        public void Namespace_prefixes_and_declarations_are_kept()
        {
            var list = Xml.Load("<r xmlns='urn:x' xmlns:p='urn:p'><p:c p:a='1'>v</p:c></r>").ToList();

            Assert.Equal(
                "r | null | {xmlns=urn:x,xmlns:p=urn:p} | #document\n" +
                "p:c | v | {p:a=1} | r",
                Xml.Describe(list));
        }

        [Fact]
        public void Repeated_names_are_listed_separately_in_order()
        {
            var list = Xml.Load("<r><i>1</i><i>2</i><i>3</i></r>").ToList();

            Assert.Equal(new[] { "1", "2", "3" }, list.Where(e => e.Name == "i").Select(e => e.Value));
        }

        [Fact]
        public void Deeply_nested_elements_are_listed_depth_first()
        {
            var list = Xml.Load("<a><b><c><d>x</d></c><e/></b><f/></a>").ToList();

            Assert.Equal(new[] { "a", "b", "c", "d", "e", "f" }, list.Select(e => e.Name));
            Assert.Equal(new[] { "#document", "a", "b", "c", "b", "a" }, list.Select(e => e.Parent));
        }

        [Fact]
        public void Does_not_change_the_document()
        {
            var doc = Xml.Load(Books);
            string before = doc.OuterXml;

            doc.ToList();

            Assert.Equal(before, doc.OuterXml);
        }

        [Fact]
        public void Returns_a_new_independent_list_on_each_call()
        {
            var doc = Xml.Load(Books);

            List<SimpleDataSerialization.Models.XmlElement> first = doc.ToList();
            first[1].Name = "changed";
            List<SimpleDataSerialization.Models.XmlElement> second = doc.ToList();

            Assert.NotSame(first, second);
            Assert.Equal("books", second[1].Name);
        }

        [Fact]
        public void Large_flat_document_is_listed_completely()
        {
            var xml = "<r>" + string.Concat(Enumerable.Range(0, 5000).Select(i => $"<i n=\"{i}\">{i}</i>")) + "</r>";

            var list = Xml.Load(xml).ToList();

            Assert.Equal(5001, list.Count);
            Assert.Equal("4999", list.Last().Value);
        }

        [Fact]
        public void Moderately_deep_document_is_listed_completely()
        {
            const int depth = 500; // well below the ~5,000 levels that overflow the stack (known issue 9)
            var xml = string.Concat(Enumerable.Repeat("<a>", depth)) + string.Concat(Enumerable.Repeat("</a>", depth));

            var list = Xml.Load(xml).ToList();

            Assert.Equal(depth, list.Count);
        }
    }
}
