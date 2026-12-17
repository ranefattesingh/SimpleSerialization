using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using SimpleDataSerialization;
using SimpleDataSerialization.Models;
using Xunit;
using XmlElement = SimpleDataSerialization.Models.XmlElement;

namespace SimpleSerialization.Tests
{
    /// <summary>The overloads that take XmlListOptions / XmlStringOptions, and the other new inputs and outputs.</summary>
    public class OptionsTests
    {
        private static readonly XmlStringOptions RoundTrip = new XmlStringOptions
        {
            EscapeValues = true,
            Formatting = XmlOutputFormatting.None,
            WriteValueOfEmptyElements = true,
        };

        private static readonly XmlListOptions Everything = new XmlListOptions
        {
            IncludeNonElementNodes = true,
            IncludeMixedText = true,
        };

        // ---- default options = 1.0.4 behaviour ----------------------------------

        [Fact]
        public void Default_options_give_exactly_the_1_0_4_list_and_text()
        {
            var random = new Random(4);
            for (int i = 0; i < 300; i++)
            {
                var doc = Xml.Load(RoundTripTests.RandomDocument(random));

                List<XmlElement> plain = doc.ToList();
                List<XmlElement> withOptions = ((XmlNode)doc).ToList(new XmlListOptions());

                Assert.Equal(Xml.Describe(plain), Xml.Describe(withOptions));
                Assert.Equal(plain.ToXmlString(), withOptions.ToXmlString(new XmlStringOptions()));
            }
        }

        [Fact]
        public void Streaming_spacing_matches_the_1_0_4_replacement()
        {
            var random = new Random(5);
            var noValidation = new XmlStringOptions { Validate = false };
            for (int i = 0; i < 300; i++)
            {
                var list = Xml.Load(RoundTripTests.RandomDocument(random)).ToList();
                var writer = new StringWriter();

                list.WriteTo(writer, noValidation);

                Assert.Equal(list.ToXmlString(), writer.ToString());
            }
        }

        // ---- EscapeValues --------------------------------------------------------

        [Theory]
        [InlineData("<a>Tom &amp; Jerry</a>")]
        [InlineData("<a>1 &lt; 2</a>")]
        [InlineData("<a t='say &quot;hi&quot;'/>")]
        [InlineData("<a t='R&amp;D'>x&gt;</a>")]
        [InlineData("<a t='line&#xA;break&#x9;tab'>a&#xD;b</a>")]
        public void EscapeValues_round_trips_values_that_1_0_4_could_not_write(string xml)
        {
            var source = Xml.Load(xml);

            XmlAssert.Equivalent(source, source.ToList().ToXmlDocument(RoundTrip));
            Assert.Equal(
                source.DocumentElement.GetAttribute("t"),
                source.ToList().ToXmlDocument(RoundTrip).DocumentElement.GetAttribute("t"));
        }

        [Fact]
        public void EscapeValues_fixes_the_trailing_greater_than_space_even_with_1_0_4_spacing()
        {
            var list = Xml.Load("<a>x&gt;</a>").ToList();

            string xml = list.ToXmlString(new XmlStringOptions { EscapeValues = true });

            Assert.Equal("<a>x&gt;</a>", xml);
        }

        [Fact]
        public void EscapeValues_does_not_touch_the_declaration()
        {
            var list = Xml.Load("<?xml version=\"1.0\" encoding=\"utf-8\"?><a>&amp;</a>").ToList();

            Assert.Equal("<?xml version=\"1.0\" encoding=\"utf-8\"?><a>&amp;</a>", list.ToXmlString(RoundTrip));
        }

        [Fact]
        public void Random_documents_with_special_characters_round_trip_with_escaping()
        {
            var random = new Random(6);
            for (int i = 0; i < 300; i++)
            {
                string xml = RoundTripTests.RandomDocument(random)
                    .Replace("$", "&amp;").Replace("%", "&lt;").Replace("#", "&quot;").Replace("^", "&gt;");
                var source = Xml.Load(xml);

                try
                {
                    XmlAssert.Equivalent(source, source.ToList().ToXmlDocument(RoundTrip));
                }
                catch (Exception ex)
                {
                    throw new Exception($"Document #{i} did not round trip:\n{xml}", ex);
                }
            }
        }

        // ---- Formatting / Validate -----------------------------------------------

        [Fact]
        public void Formatting_None_adds_nothing()
        {
            var list = Xml.Load("<a><b>1</b><c/></a>").ToList();

            Assert.Equal("<a><b>1</b><c /></a>", list.ToXmlString(new XmlStringOptions { Formatting = XmlOutputFormatting.None }));
        }

        [Fact]
        public void Formatting_Indented_writes_one_element_per_line()
        {
            var list = Xml.Load("<?xml version=\"1.0\"?><a><b>1</b><c x=\"y\"/></a>").ToList();

            string xml = list.ToXmlString(new XmlStringOptions { Formatting = XmlOutputFormatting.Indented });

            Assert.Equal("<?xml version=\"1.0\"?>\n<a>\n  <b>1</b>\n  <c x=\"y\" />\n</a>", xml);
        }

        [Fact]
        public void Formatting_Indented_without_declaration_adds_none()
        {
            var list = Xml.Load("<a><b/></a>").ToList();

            Assert.Equal("<a>\n  <b />\n</a>", list.ToXmlString(new XmlStringOptions { Formatting = XmlOutputFormatting.Indented }));
        }

        [Fact]
        public void Formatting_Indented_round_trips_random_documents()
        {
            var random = new Random(7);
            var options = new XmlStringOptions { Formatting = XmlOutputFormatting.Indented, EscapeValues = true };
            for (int i = 0; i < 100; i++)
            {
                var source = Xml.Load(RoundTripTests.RandomDocument(random));

                XmlAssert.Equivalent(source, Xml.Load(source.ToList().ToXmlString(options)));
            }
        }

        [Fact]
        public void Validate_false_returns_malformed_text_without_throwing()
        {
            var list = Xml.Load("<a>R&amp;D</a>").ToList();

            Assert.Equal("<a>R&D</a>", list.ToXmlString(new XmlStringOptions { Validate = false, Formatting = XmlOutputFormatting.None }));
            Assert.Throws<XmlException>(() => list.ToXmlString(new XmlStringOptions()));
            Assert.Throws<XmlException>(() => list.ToXmlDocument(new XmlStringOptions { Validate = false }));
        }

        // ---- WriteValueOfEmptyElements --------------------------------------------

        [Fact]
        public void WriteValueOfEmptyElements_writes_the_value()
        {
            var list = Xml.Load("<a><b/><c/></a>").ToList();
            list[1].Value = "kept";

            Assert.Equal(
                "<a><b>kept</b><c /></a>",
                list.ToXmlString(new XmlStringOptions { WriteValueOfEmptyElements = true, Formatting = XmlOutputFormatting.None }));
        }

        // ---- IncludeNonElementNodes / IncludeMixedText -----------------------------

        [Fact]
        public void IncludeNonElementNodes_lists_content_and_writes_it_back()
        {
            const string xml = "<?xml version=\"1.0\"?><!DOCTYPE a SYSTEM \"a.dtd\"><!-- top --><a><!-- note --><b>1</b><![CDATA[<x> & y]]><?pi data?></a>";

            var list = Xml.Load(xml).ToList(new XmlListOptions { IncludeNonElementNodes = true });

            Assert.Equal(
                new[] { ElementType.Document, ElementType.DocumentType, ElementType.Comment, ElementType.NotEmpty, ElementType.Comment, ElementType.NotEmpty, ElementType.CData, ElementType.ProcessingInstruction },
                list.Select(e => e.ElementType));
            Assert.Equal("SYSTEM \"a.dtd\"", list[1].Value);
            Assert.Equal(" note ", list[4].Value);
            Assert.Equal("<x> & y", list[6].Value);
            Assert.Equal("pi", list[7].Name);
            Assert.Equal("data", list[7].Value);
            Assert.Equal(xml, list.ToXmlString(new XmlStringOptions { Formatting = XmlOutputFormatting.None }));
        }

        [Fact]
        public void IncludeNonElementNodes_doctype_with_public_id_and_internal_subset()
        {
            const string xml = "<!DOCTYPE a PUBLIC \"-//x//EN\" \"a.dtd\" [<!ENTITY e \"v\">]><a/>";

            var list = Xml.Load(xml).ToList(new XmlListOptions { IncludeNonElementNodes = true });

            Assert.Equal("PUBLIC \"-//x//EN\" \"a.dtd\" [<!ENTITY e \"v\">]", list[0].Value);
            Assert.Equal(xml.Replace("><a/>", "><a />"), list.ToXmlString(new XmlStringOptions { Formatting = XmlOutputFormatting.None }));
        }

        [Fact]
        public void IncludeMixedText_keeps_text_around_child_elements()
        {
            var source = Xml.Load("<p>Hello <b>World</b>! <i>x</i></p>");

            var list = source.ToList(new XmlListOptions { IncludeMixedText = true });

            Assert.Equal(new[] { "p", "#text", "b", "#text", "i" }, list.Select(e => e.Name));
            Assert.Equal(4, list[0].NoOfChildren);
            Assert.Equal("Hello ", list[1].Value);
            Assert.Equal("World", list[2].Value); // a single text child is still the Value
            Assert.Equal("<p>Hello <b>World</b>! <i>x</i> </p>", list.ToXmlString(new XmlStringOptions()));
            Assert.Equal("<p>Hello <b>World</b>! <i>x</i></p>", list.ToXmlString(new XmlStringOptions { Formatting = XmlOutputFormatting.None }));
        }

        [Fact]
        public void IncludeMixedText_with_preserved_whitespace_round_trips_exactly()
        {
            const string xml = "<a>\n  <b>1</b>\n  <c/>\n</a>";
            var doc = new XmlDocument { PreserveWhitespace = true };
            doc.LoadXml(xml);

            var list = doc.ToList(Everything);

            Assert.Equal(xml.Replace("<c/>", "<c />"), list.ToXmlString(RoundTrip));
        }

        [Fact]
        public void Everything_round_trips_a_document_with_every_node_kind()
        {
            const string xml = "<?xml version=\"1.0\"?><!-- c --><r a=\"1 &amp; 2\"><p>Hi <b>there</b> &lt;you&gt;<!-- n --><![CDATA[raw <x>]]><?go now?></p><e/></r>";
            var source = Xml.Load(xml);

            string written = source.ToList(Everything).ToXmlString(RoundTrip);

            Assert.Equal(xml.Replace("<e/>", "<e />"), written);
        }

        // ---- Inputs ------------------------------------------------------------------

        [Fact]
        public void ToList_of_an_element_lists_its_subtree()
        {
            var doc = Xml.Load("<books><book id=\"1\"><title>A</title></book><book id=\"2\"><title>B</title></book></books>");
            var second = (System.Xml.XmlElement)doc.DocumentElement.ChildNodes[1];

            var list = second.ToList();

            Assert.Equal(new[] { "book", "title" }, list.Select(e => e.Name));
            Assert.Equal("books", list[0].Parent);
            Assert.Equal("/books/book[2]", list[0].Path);
            Assert.Equal("/books/book[2]/title", list[1].Path);
            Assert.Equal(1, list[0].Depth);
            Assert.Equal("<book id=\"2\"> <title>B</title> </book>", list.ToXmlString());
        }

        [Fact]
        public void ToList_of_a_document_typed_as_XmlNode_is_the_same_as_ToList()
        {
            var doc = Xml.Load("<?xml version=\"1.0\"?><a><b>1</b></a>");

            Assert.Equal(Xml.Describe(doc.ToList()), Xml.Describe(((XmlNode)doc).ToList()));
        }

        [Fact]
        public void ToList_of_other_node_types_is_refused()
        {
            var doc = Xml.Load("<a x=\"1\"/>");

            Assert.Throws<ArgumentException>(() => doc.DocumentElement.Attributes[0].ToList());
        }

        [Fact]
        public void Parse_is_LoadXml_then_ToList()
        {
            const string xml = "<?xml version=\"1.0\"?><a k=\"v\"><b>1</b><c/></a>";

            Assert.Equal(Xml.Describe(Xml.Load(xml).ToList()), Xml.Describe(SerializationExtensions.Parse(xml)));
        }

        [Fact]
        public void XDocument_round_trip()
        {
            var xdoc = XDocument.Parse("<?xml version=\"1.0\" encoding=\"utf-8\"?><a k=\"v\"><b>1 &amp; 2</b><c/></a>");

            var list = xdoc.ToList();
            XDocument back = list.ToXDocument(RoundTrip);

            Assert.Equal("xml", list[0].Name);
            Assert.Equal("version=\"1.0\" encoding=\"utf-8\"", list[0].Value);
            Assert.True(XNode.DeepEquals(xdoc, back), back.ToString());
            Assert.Equal("1.0", back.Declaration.Version);
        }

        // ---- Outputs -----------------------------------------------------------------

        [Fact]
        public void New_overloads_accept_any_enumerable()
        {
            XmlElement[] array = Xml.Load("<a><b>1</b></a>").ToList().ToArray();

            Assert.Equal("<a> <b>1</b> </a>", array.ToXmlString(new XmlStringOptions()));
            Assert.Equal("1", array.ToXmlDocument(new XmlStringOptions()).DocumentElement.InnerText);
            Assert.Equal("1", array.ToXDocument().Root.Value);
        }

        [Fact]
        public void WriteTo_stream_writes_utf8_without_bom()
        {
            var list = Xml.Load("<a>é</a>").ToList();
            var stream = new MemoryStream();

            list.WriteTo(stream, new XmlStringOptions());

            Assert.Equal(Encoding.UTF8.GetBytes("<a>é</a>"), stream.ToArray());
            Assert.True(stream.CanWrite, "the stream must stay open");
        }

        [Fact]
        public void WriteTo_with_validation_writes_nothing_when_invalid()
        {
            var list = Xml.Load("<a>R&amp;D</a>").ToList();
            var writer = new StringWriter();

            Assert.Throws<XmlException>(() => list.WriteTo(writer, new XmlStringOptions()));
            Assert.Equal(string.Empty, writer.ToString());
        }

        // ---- Depth and Path ----------------------------------------------------------------

        [Fact]
        public void Depth_and_Path_describe_the_position()
        {
            var list = Xml.Load("<?xml version=\"1.0\"?><books><book><title>A</title></book><book><title>B</title><note/></book><shelf/></books>").ToList();

            Assert.Equal(
                new[] { "null 0", "/books 0", "/books/book[1] 1", "/books/book[1]/title 2", "/books/book[2] 1", "/books/book[2]/title 2", "/books/book[2]/note 2", "/books/shelf 1" },
                list.Select(e => (e.Path ?? "null") + " " + e.Depth));
        }

        // ---- Arguments -----------------------------------------------------------------------

        [Fact]
        public void New_methods_throw_ArgumentNullException()
        {
            var list = Xml.Load("<a/>").ToList();
            var options = new XmlStringOptions();

            Assert.Throws<ArgumentNullException>(() => ((XmlNode)null).ToList());
            Assert.Throws<ArgumentNullException>(() => Xml.Load("<a/>").ToList((XmlListOptions)null));
            Assert.Throws<ArgumentNullException>(() => ((XDocument)null).ToList());
            Assert.Throws<ArgumentNullException>(() => SerializationExtensions.Parse(null));
            Assert.Throws<ArgumentNullException>(() => ((IEnumerable<XmlElement>)null).ToXmlString(options));
            Assert.Throws<ArgumentNullException>(() => list.ToXmlString((XmlStringOptions)null));
            Assert.Throws<ArgumentNullException>(() => list.ToXmlDocument((XmlStringOptions)null));
            Assert.Throws<ArgumentNullException>(() => list.ToXDocument(null));
            Assert.Throws<ArgumentNullException>(() => list.WriteTo((TextWriter)null, options));
            Assert.Throws<ArgumentNullException>(() => list.WriteTo((Stream)null, options));
        }

        [Fact]
        public void New_methods_reject_null_entries_with_ArgumentException()
        {
            var list = new List<XmlElement> { new XmlElement("a"), null };

            var ex = Assert.Throws<ArgumentException>(() => list.ToXmlString(new XmlStringOptions()));
            Assert.Contains("index 1", ex.Message);
        }
    }
}
