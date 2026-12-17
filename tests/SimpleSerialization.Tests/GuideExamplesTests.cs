using System.Collections.Generic;
using System.Linq;
using SimpleDataSerialization;
using SimpleDataSerialization.Models;
using Xunit;
using XmlElement = SimpleDataSerialization.Models.XmlElement;

namespace SimpleSerialization.Tests
{
    /// <summary>The 1.1 examples in docs/guide.md and src/SimpleSerialization/PACKAGE.md, with their documented output.</summary>
    public class GuideExamplesTests
    {
        private const string BooksXml =
            "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<books>\n  <book id=\"1\" lang=\"en\"><title>Dune</title><author>Frank Herbert</author></book>\n  <book id=\"2\" />\n</books>";

        [Fact]
        public void Reading_table_paths()
        {
            var list = SerializationExtensions.Parse(BooksXml);

            Assert.Equal(
                new[] { null, "/books", "/books/book[1]", "/books/book[1]/title", "/books/book[1]/author", "/books/book[2]" },
                list.Select(e => e.Path));
        }

        [Fact]
        public void Changing_the_structure_example()
        {
            var list = SerializationExtensions.Parse("<books><book id=\"1\"><title>Dune</title></book></books>");

            int book = list.AppendChild(0, new XmlElement("book").SetAttribute("id", "2"));
            list.AppendChild(book, new XmlElement("title", "Emma"));
            list.AppendChild(book, new XmlElement("year", "1815"));

            list.RemoveSubtree(list.FindIndex(e => e.Name == "book"));

            Assert.Equal("<books> <book id=\"2\"> <title>Emma</title> <year>1815</year> </book> </books>", list.ToXmlString());
        }

        [Fact]
        public void Building_by_hand_with_AppendChild_example()
        {
            var list = new List<XmlElement>
            {
                new XmlElement("xml", "version=\"1.0\"", null, "#document", 0, ElementType.Document),
                new XmlElement("books"),
            };
            list.AppendChild(1, new XmlElement("book", "Dune").SetAttribute("id", "1"));
            list.AppendChild(1, new XmlElement("book"));

            Assert.Equal("<?xml version=\"1.0\"?> <books> <book id=\"1\">Dune</book> <book /> </books>", list.ToXmlString());
        }

        [Fact]
        public void Indented_output_example()
        {
            var list = SerializationExtensions.Parse(BooksXml);

            Assert.Equal(
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<books>\n  <book id=\"1\" lang=\"en\">\n    <title>Dune</title>\n    <author>Frank Herbert</author>\n  </book>\n  <book id=\"2\" />\n</books>",
                list.ToXmlString(new XmlStringOptions { Formatting = XmlOutputFormatting.Indented }));
        }

        [Fact]
        public void Write_user_input_safely_example()
        {
            var list = SerializationExtensions.Parse("<r><company>x</company></r>");

            list.First(e => e.Name == "company").Value = "Smith & Sons <Ltd>";
            string xml = list.ToXmlString(new XmlStringOptions { EscapeValues = true });

            Assert.Contains("<company>Smith &amp; Sons &lt;Ltd&gt;</company>", xml);
        }

        [Fact]
        public void Documents_with_comments_example()
        {
            var doc = Xml.Load("<a><!-- keep me --><b>1</b></a>");

            var list = doc.ToList(new XmlListOptions { IncludeNonElementNodes = true });

            Assert.Equal("<a> <!-- keep me --> <b>1</b> </a>", list.ToXmlString(new XmlStringOptions()));
        }

        [Fact]
        public void Dictionary_by_path_recipe_handles_duplicate_names()
        {
            var settings = Xml.Load("<cfg><db><name>a</name></db><cache><name>b</name></cache></cfg>").ToList()
                .Where(e => e.Value != null && e.Name != "xml")
                .ToDictionary(e => e.Path, e => e.Value);

            Assert.Equal("b", settings["/cfg/cache/name"]);
        }

        [Fact]
        public void Readme_new_in_1_1_example()
        {
            var doc = Xml.Load("<?xml version=\"1.0\"?><books><book id=\"1\"><title>Dune</title></book></books>");
            List<XmlElement> elements = doc.ToList();
            elements.First(e => e.Name == "title").Value = "Dune Messiah";
            elements.First(e => e.Name == "book").Attributes["id"] = "2";

            string safe = elements.ToXmlString(new XmlStringOptions { EscapeValues = true, Formatting = XmlOutputFormatting.Indented });
            var all = doc.ToList(new XmlListOptions { IncludeNonElementNodes = true, IncludeMixedText = true });
            int book = elements.AppendChild(1, new XmlElement("book").SetAttribute("id", "3"));
            elements.AppendChild(book, new XmlElement("title", "Emma"));
            elements.RemoveSubtree(2);

            Assert.Equal("<?xml version=\"1.0\"?>\n<books>\n  <book id=\"2\">\n    <title>Dune Messiah</title>\n  </book>\n</books>", safe);
            Assert.Equal(4, all.Count);
            Assert.Equal("<?xml version=\"1.0\"?> <books> <book id=\"3\"> <title>Emma</title> </book> </books>", elements.ToXmlString());
        }

        [Fact]
        public void Package_readme_escaping_example()
        {
            var doc = Xml.Load("<?xml version=\"1.0\"?><books><book id=\"1\"><title>Dune</title></book></books>");
            List<XmlElement> elements = doc.ToList();
            elements.First(e => e.Name == "title").Value = "Dune & Co";

            string safe = elements.ToXmlString(new XmlStringOptions { EscapeValues = true });

            Assert.Equal("<?xml version=\"1.0\"?> <books> <book id=\"1\"> <title>Dune &amp; Co</title> </book> </books>", safe);
        }
    }
}
