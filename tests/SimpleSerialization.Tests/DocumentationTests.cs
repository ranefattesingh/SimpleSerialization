using System.Collections.Generic;
using System.Linq;
using System.Xml;
using SimpleDataSerialization;
using Xunit;

namespace SimpleSerialization.Tests
{
    /// <summary>The examples in README.md, PACKAGE.md and docs/guide.md, with their documented output.</summary>
    public class DocumentationTests
    {
        [Fact]
        public void Readme()
        {
            var doc = new XmlDocument();
            doc.LoadXml("<books><book id=\"1\"><title>Dune</title></book></books>");

            List<XmlEntry> list = doc.ToList();

            XmlEntry book = list.First(e => e.Name == "book");
            book.Attributes["id"] = "2";
            list.First(e => e.Name == "title").Value = "Dune & Messiah";
            list.Add(new XmlEntry("year", "1969") { Parent = book });

            Assert.Equal("<books><book id=\"2\"><title>Dune &amp; Messiah</title><year>1969</year></book></books>", list.ToXmlString());
        }

        [Fact]
        public void Guide_editing()
        {
            var list = SerializationExtensions.Parse("<books><book><title>Dune</title></book></books>");
            XmlEntry books = list[0];
            list.First(e => e.Name == "title").Value = "Dune & Messiah";
            list.First(e => e.Name == "book").SetAttribute("id", "1").SetAttribute("lang", "en");

            var emma = new XmlEntry("book") { Parent = books };
            list.Add(emma);
            list.Add(new XmlEntry("title", "Emma") { Parent = emma });

            Assert.Equal("<books><book id=\"1\" lang=\"en\"><title>Dune &amp; Messiah</title></book><book><title>Emma</title></book></books>", list.ToXmlString());

            list.RemoveAll(e => e.Name == "title");
            Assert.Equal("<books><book id=\"1\" lang=\"en\" /><book /></books>", list.ToXmlString());
        }

        [Fact]
        public void Guide_recipes()
        {
            var root = new XmlEntry("books");
            var list = new List<XmlEntry>
            {
                XmlEntry.Declaration("version=\"1.0\""),
                root,
                new XmlEntry("book", "Dune") { Parent = root },
            };
            Assert.Equal("<?xml version=\"1.0\"?><books><book>Dune</book></books>", list.ToXmlString());

            list.Add(XmlEntry.Comment("c"));
            Assert.Equal("<?xml version=\"1.0\"?><books><book>Dune</book></books>", list.Where(e => e.Kind != XmlEntryKind.Comment).ToXmlString());

            var settings = SerializationExtensions.Parse("<s><host>h</host><port>1</port></s>")
                .Where(e => e.Kind == XmlEntryKind.Element && e.Value != null)
                .ToDictionary(e => e.Path, e => e.Value);
            Assert.Equal("1", settings["/s/port"]);
        }
    }
}
