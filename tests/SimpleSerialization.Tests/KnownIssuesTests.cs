using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using SimpleDataSerialization;
using Xunit;
using XmlElement = SimpleDataSerialization.Models.XmlElement;

namespace SimpleSerialization.Tests
{
    /// <summary>
    /// Pins the 1.0.4 behaviour described in docs/known-issues.md. These tests
    /// describe defects, not wanted behaviour, so a change in any of them is
    /// visible.
    ///
    /// When a fix from docs/roadmap.md lands:
    ///  - a fix for input that used to throw: change the test to expect the
    ///    correct result, and update docs/known-issues.md in the same change;
    ///  - an opt-in fix: leave the test as it is (the default must not change)
    ///    and test the new option separately.
    /// </summary>
    public class KnownIssuesTests
    {
        // Issue 1 — fixed in 1.1.0. 1.0.4 threw "multiple root elements" on the second call.
        [Fact]
        public void Issue01_fixed_a_list_can_be_serialized_again()
        {
            var list = Xml.Load("<?xml version=\"1.0\"?><books><book><title>Dune</title></book></books>").ToList();
            string first = list.ToXmlString();

            Assert.Equal(first, list.ToXmlString());
            Assert.Equal(first, list.ToXmlString());
            Assert.Equal("Dune", list.ToXmlDocument().DocumentElement.InnerText);
        }

        [Fact]
        public void Issue01_fixed_serializing_does_not_change_the_entries()
        {
            var list = Xml.Load("<a><b><c/></b><d/></a>").ToList();
            var before = list.Select(e => e.NoOfChildren).ToList();

            list.ToXmlString();
            list.ToXmlDocument();

            Assert.Equal(before, list.Select(e => e.NoOfChildren));
        }

        [Fact]
        public void Issue01_fixed_the_same_list_can_be_serialized_from_several_threads()
        {
            var list = Xml.Load("<r><i>1</i><i>2</i><i><j>3</j></i></r>").ToList();
            string expected = list.ToXmlString();

            var results = new string[16];
            System.Threading.Tasks.Parallel.For(0, results.Length, i => results[i] = list.ToXmlString());

            Assert.All(results, r => Assert.Equal(expected, r));
        }

        [Fact]
        public void Issue01_fixed_the_same_instance_twice_in_a_list_behaves_as_in_1_0_4()
        {
            // 1.0.4 counted down NoOfChildren on the instance, so a repeated instance
            // continued from the lowered count. The local count table keeps that.
            // In 1.0.4, the second x starts with no children left, closes at once, and b
            // becomes a second root.
            var x = new XmlElement("x", null, null, "r", 1, SimpleDataSerialization.Models.ElementType.NotEmpty);
            var list = new List<XmlElement>
            {
                new XmlElement("r", null, null, null, 2, SimpleDataSerialization.Models.ElementType.NotEmpty),
                x,
                new XmlElement("a", null, null, "x", 0, SimpleDataSerialization.Models.ElementType.Empty),
                x,
                new XmlElement("b", null, null, "x", 0, SimpleDataSerialization.Models.ElementType.Empty),
            };

            var ex = Assert.Throws<XmlException>(() => list.ToXmlString());
            Assert.Contains("multiple root elements", ex.Message);
        }

        [Fact]
        public void Issue01_first_serialization_is_not_affected()
        {
            var list = Xml.Load("<a><b>1</b></a>").ToList();

            Assert.Equal("<a> <b>1</b> </a>", list.ToXmlString());
        }

        // Issue 2 — opt-in fix planned in 1.1 (EscapeValues)
        [Theory]
        [InlineData("<a>Tom &amp; Jerry</a>")]
        [InlineData("<a>1 &lt; 2</a>")]
        [InlineData("<a t='say &quot;hi&quot;'/>")]
        [InlineData("<a t='R&amp;D'/>")]
        public void Issue02_values_needing_escaping_throw(string xml)
        {
            var list = Xml.Load(xml).ToList();

            Assert.Throws<XmlException>(() => list.ToXmlString());
        }

        [Fact]
        public void Issue02_setting_a_value_with_an_ampersand_throws()
        {
            var list = Xml.Load("<a>x</a>").ToList();
            list[0].Value = "R&D";

            Assert.Throws<XmlException>(() => list.ToXmlString());
        }

        [Fact]
        public void Issue02_documented_workaround_escapes_values()
        {
            var list = Xml.Load("<?xml version=\"1.0\"?><a t='say &quot;hi&quot; &amp;'>Tom &amp; Jerry &lt;3</a>").ToList();
            foreach (var e in list)
            {
                if (e.Name != "xml" && e.Value != null)
                    e.Value = System.Security.SecurityElement.Escape(e.Value);
                if (e.Attributes != null)
                    foreach (var key in e.Attributes.Keys.ToList())
                        e.Attributes[key] = System.Security.SecurityElement.Escape(e.Attributes[key]);
            }

            var result = Xml.Load(list.ToXmlString());

            Assert.Equal("Tom & Jerry <3", result.DocumentElement.InnerText);
            Assert.Equal("say \"hi\" &", result.DocumentElement.GetAttribute("t"));
        }

        // Issue 3 — opt-in fix planned in 1.1 (IncludeNonElementNodes)
        [Fact]
        public void Issue03_comments_are_listed_without_value_and_throw_on_write()
        {
            var list = Xml.Load("<a><!-- note --><b>1</b></a>").ToList();

            Assert.Equal("#comment | null | null | a", Xml.Describe(list[1]));
            Assert.Throws<XmlException>(() => list.ToXmlString());
        }

        [Fact]
        public void Issue03_cdata_is_listed_without_value_and_throws_on_write()
        {
            var list = Xml.Load("<a><![CDATA[<x>]]></a>").ToList();

            Assert.Equal("#cdata-section | null | null | a", Xml.Describe(list[1]));
            Assert.Throws<XmlException>(() => list.ToXmlString());
        }

        [Fact]
        public void Issue03_processing_instruction_becomes_an_element_without_error()
        {
            var list = Xml.Load("<a><?pi data?><b/></a>").ToList();

            Assert.Equal("<a> <pi> </pi> <b /> </a>", list.ToXmlString());
        }

        [Fact]
        public void Issue03_doctype_is_listed_as_an_element_and_throws_on_write()
        {
            var list = Xml.Load("<!DOCTYPE a><a/>").ToList();

            Assert.Equal(new[] { "a", "a" }, list.Select(e => e.Name));
            var ex = Assert.Throws<XmlException>(() => list.ToXmlString());
            Assert.Contains("multiple root elements", ex.Message);
        }

        [Fact]
        public void Issue03_documented_workaround_removes_comments_first()
        {
            var doc = Xml.Load("<a><!-- x --><b>1</b><!-- y --></a>");
            foreach (XmlNode c in doc.SelectNodes("//comment()").Cast<XmlNode>().ToList())
                c.ParentNode.RemoveChild(c);

            Assert.Equal("<a> <b>1</b> </a>", doc.ToList().ToXmlString());
        }

        // Issue 4
        [Fact]
        public void Issue04_preserved_whitespace_is_listed_and_throws_on_write()
        {
            var doc = new XmlDocument { PreserveWhitespace = true };
            doc.LoadXml("<a>\n  <b>1</b>\n</a>");
            var list = doc.ToList();

            Assert.Contains(list, e => e.Name == "#whitespace");
            Assert.Throws<XmlException>(() => list.ToXmlString());
        }

        [Fact]
        public void Issue04_xml_space_preserve_throws_on_write()
        {
            var list = Xml.Load("<a xml:space=\"preserve\"> <b>1</b> </a>").ToList();

            Assert.Contains(list, e => e.Name == "#significant-whitespace");
            Assert.Throws<XmlException>(() => list.ToXmlString());
        }

        // Issue 5 — not planned for 1.x defaults
        [Fact]
        public void Issue05_mixed_content_text_is_dropped()
        {
            var list = Xml.Load("<p>Hello <b>World</b>!</p>").ToList();

            Assert.Null(list[0].Value);
            Assert.Equal("<p> <b>World</b> </p>", list.ToXmlString());
        }

        // Issue 6 — opt-in fix planned in 1.1 (WriteValueOfEmptyElements)
        [Fact]
        public void Issue06_value_of_an_empty_element_is_dropped()
        {
            var list = Xml.Load("<a><b/></a>").ToList();
            list[1].Value = "lost";

            Assert.Equal("<a> <b /> </a>", list.ToXmlString());
        }

        // Issue 7
        [Fact]
        public void Issue07_removing_an_element_throws()
        {
            var list = Xml.Load("<a><b>1</b><c>2</c></a>").ToList();
            list.RemoveAt(1);

            var ex = Assert.Throws<XmlException>(() => list.ToXmlString());
            Assert.Contains("not closed", ex.Message);
        }

        [Fact]
        public void Issue07_changing_parent_has_no_effect()
        {
            var list = Xml.Load("<a><b>1</b><c/></a>").ToList();
            list[2].Parent = "b";

            Assert.Equal("<a> <b>1</b> <c /> </a>", list.ToXmlString());
        }

        // Issue 8 — not changed in 1.x; SetAttribute helper planned
        [Fact]
        public void Issue08_attributes_are_null_without_attributes()
        {
            var list = Xml.Load("<a/>").ToList();

            Assert.Null(list[0].Attributes);
            Assert.Throws<NullReferenceException>(() => list[0].Attributes["k"] = "v");
        }

        // Issue 9 — fixed in 1.1.0: ToList is iterative. 1.0.4 ended the process
        // with a stack overflow at around 5,000+ levels.
        [Fact]
        public void Issue09_fixed_very_deep_documents_are_listed_and_written()
        {
            const int depth = 100000;
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < depth; i++) sb.Append("<a>");
            sb.Append('x');
            for (int i = 0; i < depth; i++) sb.Append("</a>");

            var list = Xml.Load(sb.ToString()).ToList();

            Assert.Equal(depth, list.Count);
            Assert.Equal("x", list[depth - 1].Value);
            Assert.Equal(depth - 1, list[depth - 1].Depth);
            Assert.StartsWith("<a> <a> <a>", list.ToXmlString());
        }

        // Issue 10 — found by RoundTripTests.Random_documents_round_trip
        [Theory]
        [InlineData("<a>x&gt;</a>", "<a>x> </a>", "x> ")]
        [InlineData("<a>-&gt;</a>", "<a>-> </a>", "-> ")]
        public void Issue10_text_ending_in_greater_than_gains_a_space(string xml, string expectedXml, string expectedValue)
        {
            var source = Xml.Load(xml);

            Assert.Equal(expectedXml, source.ToList().ToXmlString());
            Assert.Equal(expectedValue, source.ToList().ToXmlDocument().DocumentElement.InnerText);
        }

        [Fact]
        public void Issue10_documented_workaround_escaping_keeps_the_value()
        {
            var list = Xml.Load("<a>x&gt;</a>").ToList();
            list[0].Value = System.Security.SecurityElement.Escape(list[0].Value);

            Assert.Equal("x>", Xml.Load(list.ToXmlString()).DocumentElement.InnerText);
        }

        [Fact]
        public void Issue10_every_angle_bracket_pair_gets_a_space_even_in_raw_values()
        {
            var list = Xml.Load("<a>x</a>").ToList();
            list[0].Value = "<b/><c/>"; // raw markup set on purpose

            Assert.Equal("<a> <b/> <c/> </a>", list.ToXmlString());
        }

        // Issue 11 — exception type kept in 1.x (see roadmap)
        [Fact]
        public void Issue11_null_document_throws_NullReferenceException()
        {
            Assert.Throws<NullReferenceException>(() => ((XmlDocument)null).ToList());
        }

        [Fact]
        public void Issue11_null_list_throws_NullReferenceException()
        {
            Assert.Throws<NullReferenceException>(() => ((List<XmlElement>)null).ToXmlString());
            Assert.Throws<NullReferenceException>(() => ((List<XmlElement>)null).ToXmlDocument());
        }

        [Fact]
        public void Null_entry_in_the_list_throws_NullReferenceException()
        {
            var list = Xml.Load("<a/>").ToList();
            list.Add(null);

            Assert.Throws<NullReferenceException>(() => list.ToXmlString());
        }

        [Fact]
        public void Empty_list_throws_root_element_is_missing()
        {
            var ex = Assert.Throws<XmlException>(() => new List<XmlElement>().ToXmlString());
            Assert.Contains("Root element is missing", ex.Message);
        }
    }
}
