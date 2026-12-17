using System.Linq;
using System.Xml;
using SimpleDataSerialization;
using Xunit;

namespace SimpleSerialization.Tests
{
    /// <summary>
    /// Golden tests: the exact text 1.0.4 produces. Any change here changes output
    /// that existing users receive, which is not allowed in 1.x (docs/roadmap.md, rule 2).
    /// </summary>
    public class ToXmlStringTests
    {
        [Theory]
        [InlineData(
            "<?xml version=\"1.0\"?><books><book id=\"1\"><title>Dune</title></book></books>",
            "<?xml version=\"1.0\"?> <books> <book id=\"1\"> <title>Dune</title> </book> </books>")]
        [InlineData(
            "<?xml version=\"1.0\" encoding=\"utf-8\" standalone=\"yes\"?><a x=\"1\" y=\"2\">t</a>",
            "<?xml version=\"1.0\" encoding=\"utf-8\" standalone=\"yes\"?> <a x=\"1\" y=\"2\">t</a>")]
        [InlineData(
            "<a>text</a>",
            "<a>text</a>")]
        [InlineData(
            "<a/>",
            "<a />")]
        [InlineData(
            "<a></a>",
            "<a />")]
        [InlineData(
            "<a> </a>",
            "<a />")]
        [InlineData(
            "<a k='v'/>",
            "<a k=\"v\" />")]
        [InlineData(
            "<a><b/><c/></a>",
            "<a> <b /> <c /> </a>")]
        [InlineData(
            "<r>\n  <i>1</i>\n  <i>2</i>\n</r>",
            "<r> <i>1</i> <i>2</i> </r>")]
        [InlineData(
            "<r xmlns='urn:x' xmlns:p='urn:p'><p:c p:a='1'>v</p:c></r>",
            "<r xmlns=\"urn:x\" xmlns:p=\"urn:p\"> <p:c p:a=\"1\">v</p:c> </r>")]
        [InlineData(
            "<a><b><c><d>x</d></c><e/></b><f/></a>",
            "<a> <b> <c> <d>x</d> </c> <e /> </b> <f /> </a>")]
        [InlineData(
            "<a>x &gt; y, it's ©</a>",
            "<a>x > y, it's ©</a>")]
        public void Produces_exact_1_0_4_output(string input, string expected)
        {
            Assert.Equal(expected, Xml.Load(input).ToList().ToXmlString());
        }

        [Fact]
        public void Output_is_well_formed_xml()
        {
            string xml = Xml.Load("<?xml version=\"1.0\"?><a><b k=\"1\">x</b><c/></a>").ToList().ToXmlString();

            var exception = Record.Exception(() => new XmlDocument().LoadXml(xml));

            Assert.Null(exception);
        }

        [Fact]
        public void Output_has_no_line_breaks()
        {
            string xml = Xml.Load("<a>\n<b>1</b>\n<c>\n<d/>\n</c>\n</a>").ToList().ToXmlString();

            Assert.DoesNotContain("\n", xml);
            Assert.DoesNotContain("\r", xml);
        }

        [Fact]
        public void Declaration_is_written_first_and_once()
        {
            string xml = Xml.Load("<?xml version=\"1.0\"?><a/>").ToList().ToXmlString();

            Assert.StartsWith("<?xml version=\"1.0\"?>", xml);
            Assert.Equal(1, CountOf(xml, "<?xml"));
        }

        [Fact]
        public void Document_without_declaration_is_written_without_one()
        {
            string xml = Xml.Load("<a>1</a>").ToList().ToXmlString();

            Assert.DoesNotContain("<?xml", xml);
        }

        [Fact]
        public void Parent_value_is_written_after_its_children()
        {
            var list = Xml.Load("<a><b>1</b></a>").ToList();
            list[0].Value = "tail";

            Assert.Equal("<a> <b>1</b>tail</a>", list.ToXmlString());
        }

        [Fact]
        public void Attributes_are_written_in_dictionary_order()
        {
            var list = Xml.Load("<a z=\"1\" a=\"2\" m=\"3\"/>").ToList();

            Assert.Equal("<a z=\"1\" a=\"2\" m=\"3\" />", list.ToXmlString());
        }

        private static int CountOf(string text, string value)
        {
            return (text.Length - text.Replace(value, "").Length) / value.Length;
        }
    }

    public class ToXmlDocumentTests
    {
        [Fact]
        public void Returns_document_equivalent_to_the_source()
        {
            var source = Xml.Load("<?xml version=\"1.0\"?><books><book id=\"1\"><title>Dune</title></book><book id=\"2\"/></books>");

            XmlDocument result = source.ToList().ToXmlDocument();

            XmlAssert.Equivalent(source, result);
        }

        [Fact]
        public void Returned_document_does_not_keep_the_separator_spaces_as_nodes()
        {
            XmlDocument result = Xml.Load("<a><b>1</b><c>2</c></a>").ToList().ToXmlDocument();

            Assert.False(result.PreserveWhitespace);
            Assert.All(result.DocumentElement.ChildNodes.Cast<XmlNode>(), n => Assert.Equal(XmlNodeType.Element, n.NodeType));
            Assert.Equal("<a><b>1</b><c>2</c></a>", result.OuterXml);
        }

        [Fact]
        public void Keeps_the_declaration()
        {
            XmlDocument result = Xml.Load("<?xml version=\"1.0\" encoding=\"utf-8\"?><a/>").ToList().ToXmlDocument();

            var declaration = Assert.IsType<XmlDeclaration>(result.FirstChild);
            Assert.Equal("1.0", declaration.Version);
            Assert.Equal("utf-8", declaration.Encoding);
        }

        [Fact]
        public void Returns_a_new_document_each_time_from_fresh_lists()
        {
            var source = Xml.Load("<a><b>1</b></a>");

            XmlDocument first = source.ToList().ToXmlDocument();
            XmlDocument second = source.ToList().ToXmlDocument();

            Assert.NotSame(first, second);
            Assert.NotSame(source, first);
            Assert.Equal(first.OuterXml, second.OuterXml);
        }
    }
}
