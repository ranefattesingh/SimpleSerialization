using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using SimpleDataSerialization;
using Xunit;
using static SimpleDataSerialization.SerializationExtensions;

namespace SimpleSerialization.Tests
{
    public class WritingTests
    {
        private static List<XmlEntry> One(string value) => new List<XmlEntry> { new XmlEntry("a", value) };

        [Theory]
        [InlineData("<?xml version=\"1.0\"?><a><b x=\"1\" y=\"2\">t</b><c /></a>")]
        [InlineData("<a></a>")]
        [InlineData("<p>Hello <b>big</b> <i>world</i>!</p>")]
        [InlineData("<!DOCTYPE a [<!ENTITY e \"x\">]><a>1 &e; 2</a>")]
        [InlineData("<!DOCTYPE a PUBLIC \"p\" \"s\"><a />")]
        [InlineData("<!--1--><a><![CDATA[<x>&]]><?p q?></a><!--2-->")]
        [InlineData("<p:a xmlns:p=\"urn:x\" xmlns=\"urn:y\"><p:b p:c=\"1\" /></p:a>")]
        public void Text_comes_back_exactly(string xml)
        {
            var doc = new XmlDocument { PreserveWhitespace = true };
            doc.LoadXml(xml);

            Assert.Equal(xml, doc.ToList().ToXmlString());
        }

        [Theory]
        [InlineData("R&D")]
        [InlineData("1 < 2 > 0")]
        [InlineData("ends with >")]
        [InlineData("say \"hi\" 'there'")]
        [InlineData("a\r\nb\tc\nd")]
        [InlineData("&amp;")]
        [InlineData("]]>")]
        [InlineData("© 😀")]
        public void Any_text_survives_in_values_and_attributes(string text)
        {
            var list = One(text);
            list[0].SetAttribute("x", text);

            foreach (XmlOutputFormatting formatting in Enum.GetValues(typeof(XmlOutputFormatting)))
            {
                XmlEntry back = Parse(list.ToXmlString(new XmlStringOptions { Formatting = formatting })).Single();
                Assert.Equal(text, back.Value);
                Assert.Equal(text, back.Attributes["x"]);
            }

            list[0].Value = null;
            list.Add(XmlEntry.CData(text.Replace("\r", "")));
            list[1].Parent = list[0];
            Assert.Equal(text.Replace("\r", ""), list.ToXmlDocument().InnerText);
        }

        [Fact]
        public void Value_on_an_element_that_was_empty_is_written()
        {
            var list = Parse("<a><b/></a>");
            list[1].Value = "x";

            Assert.Equal("<a><b>x</b></a>", list.ToXmlString());
        }

        [Fact]
        public void Value_is_written_before_children()
        {
            var list = Parse("<a><b/></a>");
            list[0].Value = "x";

            Assert.Equal("<a>x<b /></a>", list.ToXmlString());
        }

        [Fact]
        public void Escaping_can_be_turned_off()
        {
            Assert.Equal("<a>R&amp;D<b /></a>", One("R&amp;D<b />").ToXmlString(new XmlStringOptions { EscapeValues = false }));
            Assert.Throws<XmlException>(() => One("R&D").ToXmlString(new XmlStringOptions { EscapeValues = false }));
        }

        [Fact]
        public void Formatting()
        {
            var list = Parse("<?xml version=\"1.0\"?><a><b>x</b><c/></a>");

            Assert.Equal("<?xml version=\"1.0\"?> <a> <b>x</b> <c /> </a>",
                list.ToXmlString(new XmlStringOptions { Formatting = XmlOutputFormatting.SpaceBetweenElements }));
            Assert.Equal("<?xml version=\"1.0\"?>\n<a>\n  <b>x</b>\n  <c />\n</a>",
                list.ToXmlString(new XmlStringOptions { Formatting = XmlOutputFormatting.Indented }));
        }

        [Fact]
        public void Space_between_elements_does_not_put_a_space_in_empty_elements()
        {
            Assert.Equal("<a> <b /> </a>", Parse("<a><b></b></a>").ToXmlString(new XmlStringOptions { Formatting = XmlOutputFormatting.SpaceBetweenElements }));
        }

        [Fact]
        public void Markup_cannot_be_smuggled_in_through_names_or_comments()
        {
            var lax = new XmlStringOptions { Validate = false };
            Assert.Throws<XmlException>(() => new[] { new XmlEntry("a b='1'") }.ToXmlString(lax));
            Assert.Throws<XmlException>(() => new[] { new XmlEntry("a").SetAttribute("b='1' c", "") }.ToXmlString(lax));
            Assert.Throws<XmlException>(() => new[] { XmlEntry.Comment("--><b/><!--"), new XmlEntry("a") }.ToXmlString(lax));
            Assert.Throws<XmlException>(() => new[] { XmlEntry.ProcessingInstruction("p", "?><b/>"), new XmlEntry("a") }.ToXmlString(lax));
        }

        [Fact]
        public void Not_well_formed_results_throw_unless_validation_is_off()
        {
            var twoRoots = new[] { new XmlEntry("a"), new XmlEntry("b") };

            Assert.Throws<XmlException>(() => twoRoots.ToXmlString());
            Assert.Throws<XmlException>(() => twoRoots.ToXmlString(new XmlStringOptions { Formatting = XmlOutputFormatting.Indented }));
            Assert.Throws<XmlException>(() => new XmlEntry[0].ToXmlString());
            Assert.Throws<XmlException>(() => One("\0").ToXmlString());
            Assert.Equal("<a /><b />", twoRoots.ToXmlString(new XmlStringOptions { Validate = false }));
        }

        [Fact]
        public void Bad_arguments_throw()
        {
            XmlEntry a = new XmlEntry("a");

            Assert.Throws<ArgumentNullException>(() => ((List<XmlEntry>)null).ToXmlString());
            Assert.Throws<ArgumentNullException>(() => ((List<XmlEntry>)null).ToXmlDocument());
            Assert.Throws<ArgumentNullException>(() => ((List<XmlEntry>)null).ToXDocument());
            Assert.Throws<ArgumentNullException>(() => new[] { a }.WriteTo((TextWriter)null));
            Assert.Throws<ArgumentNullException>(() => new[] { a }.WriteTo((Stream)null));
            Assert.Throws<ArgumentException>(() => new[] { a, null }.ToXmlString());
            Assert.Throws<ArgumentException>(() => new[] { a, a }.ToXmlString());
        }

        [Fact]
        public void Documents_keep_meaningful_whitespace_and_save_indented()
        {
            var list = Parse("<r><p><b>x</b></p><q/></r>");
            list.Add(XmlEntry.Text(" "));
            list.Last().Parent = list[1];
            list.Add(new XmlEntry("i", "y") { Parent = list[1] });

            Assert.Equal("x y", list.ToXmlDocument().InnerText);
            Assert.Equal("x y", list.ToXDocument().Root.Value);

            var saved = new StringWriter();
            list.ToXmlDocument().Save(saved);
            Assert.Contains("\n  <q />", saved.ToString().Replace("\r", ""));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void WriteTo_gives_the_same_text(bool validate)
        {
            var list = Parse("<?xml version=\"1.0\"?><a><b>é &lt;</b><c/></a>");
            foreach (XmlOutputFormatting formatting in Enum.GetValues(typeof(XmlOutputFormatting)))
            {
                var options = new XmlStringOptions { Validate = validate, Formatting = formatting };
                var stream = new MemoryStream();
                list.WriteTo(stream, options);

                Assert.True(stream.CanWrite, "the stream must stay open");
                Assert.Equal(list.ToXmlString(options), Encoding.UTF8.GetString(stream.ToArray()));
            }
        }

        [Fact]
        public void A_list_can_be_written_repeatedly_and_in_parallel()
        {
            var list = Parse("<a><b>x</b><c><d/></c></a>");
            string expected = list.ToXmlString();

            Parallel.For(0, 200, _ => Assert.Equal(expected, list.ToXmlString()));
        }

        [Fact]
        public void Very_deep_documents_work()
        {
            const int depth = 100000;
            string xml = string.Concat(Enumerable.Repeat("<a>", depth)) + "x" + string.Concat(Enumerable.Repeat("</a>", depth));

            var list = Parse(xml);

            Assert.Equal(depth, list.Count);
            Assert.Equal(xml, list.ToXmlString());
            Assert.Equal(xml, list.Clone().ToXmlString());
            Assert.Equal(depth - 1, list.Last().Depth);
        }
    }
}
