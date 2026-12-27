using System;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using SimpleDataSerialization;
using Xunit;
using static SimpleDataSerialization.SerializationExtensions;

namespace SimpleSerialization.Tests
{
    public class ReadingTests
    {
        private const string Books = "<?xml version=\"1.0\"?><books><book id=\"1\"><title>Dune &amp; more</title></book><book/></books>";

        private static XmlDocument Load(string xml, bool preserveWhitespace = false)
        {
            var doc = new XmlDocument { PreserveWhitespace = preserveWhitespace };
            doc.LoadXml(xml);
            return doc;
        }

        private static string Kinds(System.Collections.Generic.IEnumerable<XmlEntry> list) =>
            string.Join(",", list.Select(e => e.Kind + ":" + e.Name + "=" + (e.Value ?? "null")));

        [Fact]
        public void Lists_entries_in_document_order_with_parent_objects()
        {
            var list = Load(Books).ToList();

            Assert.Equal(new[] { "xml", "books", "book", "title", "book" }, list.Select(e => e.Name));
            Assert.Equal(new XmlEntry[] { null, null, list[1], list[2], list[1] }, list.Select(e => e.Parent));
            Assert.Equal(new[] { 0, 0, 1, 2, 1 }, list.Select(e => e.Depth));
            Assert.Equal(new[] { null, "/books", "/books/book[1]", "/books/book[1]/title", "/books/book[2]" }, list.Select(e => e.Path));
            Assert.Equal("version=\"1.0\"", list[0].Value);
            Assert.Equal("Dune & more", list[3].Value);
            Assert.Equal("1", list[2].Attributes["id"]);
        }

        [Fact]
        public void Attributes_are_never_null()
        {
            XmlEntry entry = Parse("<a/>")[0];

            Assert.Empty(entry.Attributes);
            entry.Attributes = null;
            Assert.Empty(entry.Attributes);
        }

        [Theory]
        [InlineData("<a/>", null)]
        [InlineData("<a></a>", "")]
        [InlineData("<a>x</a>", "x")]
        [InlineData("<a><b/></a>", null)]
        public void Value_of_an_element(string xml, string expected)
        {
            Assert.Equal(expected, Parse(xml)[0].Value);
        }

        [Fact]
        public void Everything_is_kept_by_default()
        {
            var list = Parse("<!DOCTYPE a [<!ENTITY e \"x\">]><a>t<b/><!--c--><![CDATA[<d>]]><?p q?>&e;</a>");

            Assert.Equal(
                "DocumentType:a=[<!ENTITY e \"x\">],Element:a=null,Text:#text=t,Element:b=null,Comment:#comment=c,CData:#cdata-section=<d>,ProcessingInstruction:p=q,EntityReference:e=null",
                Kinds(list));
            Assert.All(list.Skip(2), e => Assert.Same(list[1], e.Parent));
        }

        [Fact]
        public void Without_non_element_nodes_the_data_is_still_complete()
        {
            var options = new XmlListOptions { IncludeNonElementNodes = false };

            Assert.Equal(
                "Element:a=null,Element:b=xyz,Element:c=1 < 2",
                Kinds(Parse("<!DOCTYPE a [<!ENTITY e \"z\">]><a><!--n--><b>x<!--n-->y&e;</b><c><![CDATA[1 < 2]]></c><?p q?></a>", options)));
        }

        [Fact]
        public void Without_mixed_text_only_text_next_to_elements_is_dropped()
        {
            var options = new XmlListOptions { IncludeMixedText = false };

            Assert.Equal(
                "Element:a=null,Element:b=x,Element:c=null,Text:#text=y,Comment:#comment=n",
                Kinds(Parse("<a>t<b>x</b>t<c>y<!--n--></c></a>", options)));
        }

        [Fact]
        public void Whitespace_is_kept_if_the_document_keeps_it()
        {
            Assert.Equal(2, Load("<a> <b/> </a>").ToList().Count);
            Assert.Equal(4, Load("<a> <b/> </a>", preserveWhitespace: true).ToList().Count);
        }

        [Fact]
        public void An_element_can_be_listed_on_its_own()
        {
            XmlDocument doc = Load(Books);

            var list = doc.DocumentElement.FirstChild.ToList();

            Assert.Equal(new[] { "book", "title" }, list.Select(e => e.Name));
            Assert.Null(list[0].Parent);
            Assert.Equal("/books/book[1]/title", list[1].Path);
            Assert.Equal("<book id=\"1\"><title>Dune &amp; more</title></book>", list.ToXmlString());
        }

        [Fact]
        public void XDocument_gives_the_same_list()
        {
            Assert.Equal(Kinds(Parse(Books)), Kinds(XDocument.Parse(Books).ToList()));
            Assert.Equal(
                "Element:a=null,Element:b=null,Text:#text= ,Element:c=null",
                Kinds(new XDocument(new XElement("a", new XElement("b"), " ", new XElement("c"))).ToList()));
        }

        [Fact]
        public void Bad_arguments_throw()
        {
            Assert.Throws<ArgumentNullException>(() => ((XmlDocument)null).ToList());
            Assert.Throws<ArgumentNullException>(() => ((XDocument)null).ToList());
            Assert.Throws<ArgumentNullException>(() => Parse(null));
            Assert.Throws<ArgumentException>(() => Load("<a>x</a>").DocumentElement.FirstChild.ToList());
            Assert.Throws<XmlException>(() => Parse("<a>"));
        }

        [Fact]
        public void External_entities_are_not_fetched()
        {
            string file = System.IO.Path.GetTempFileName();
            try
            {
                System.IO.File.WriteAllText(file, "secret");
                string xml = "<!DOCTYPE a [<!ENTITY e SYSTEM \"" + new Uri(file).AbsoluteUri + "\">]><a>&e;</a>";

                string values = string.Concat(Parse(xml, new XmlListOptions { IncludeNonElementNodes = false }).Select(e => e.Value));

                Assert.DoesNotContain("secret", values);
            }
            finally
            {
                System.IO.File.Delete(file);
            }
        }
    }
}
