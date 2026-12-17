using System.Collections.Generic;
using System.Linq;
using SimpleDataSerialization;
using SimpleDataSerialization.Models;
using Xunit;
using XmlElement = SimpleDataSerialization.Models.XmlElement;

namespace SimpleSerialization.Tests
{
    /// <summary>The edits the user guide documents as supported.</summary>
    public class EditingTests
    {
        private const string Books = "<?xml version=\"1.0\"?><books><book id=\"1\"><title>Dune</title></book></books>";

        [Fact]
        public void Readme_example_produces_the_documented_output()
        {
            var elements = Xml.Load(Books).ToList();

            elements.First(e => e.Name == "title").Value = "Dune Messiah";
            elements.First(e => e.Name == "book").Attributes["id"] = "2";

            Assert.Equal(
                "<?xml version=\"1.0\"?> <books> <book id=\"2\"> <title>Dune Messiah</title> </book> </books>",
                elements.ToXmlString());
        }

        [Fact]
        public void Readme_fresh_list_example_works()
        {
            var doc = Xml.Load(Books);

            var updated = doc.ToList().ToXmlDocument();

            XmlAssert.Equivalent(doc, updated);
        }

        [Fact]
        public void Changing_value_changes_text()
        {
            var list = Xml.Load("<a><b>old</b></a>").ToList();
            list[1].Value = "new";

            Assert.Equal("<a> <b>new</b> </a>", list.ToXmlString());
        }

        [Fact]
        public void Clearing_value_writes_an_empty_pair_of_tags()
        {
            var list = Xml.Load("<a>old</a>").ToList();
            list[0].Value = null;

            Assert.Equal("<a> </a>", list.ToXmlString());

            var fresh = Xml.Load("<a>old</a>").ToList();
            fresh[0].Value = null;
            Assert.Equal("", fresh.ToXmlDocument().DocumentElement.InnerText);
        }

        [Fact]
        public void Renaming_changes_opening_and_closing_tags()
        {
            var list = Xml.Load("<a><b>1</b></a>").ToList();
            list[0].Name = "z";

            Assert.Equal("<z> <b>1</b> </z>", list.ToXmlString());
        }

        [Fact]
        public void Attributes_can_be_changed_added_and_removed()
        {
            var list = Xml.Load("<a k=\"1\" gone=\"x\"/>").ToList();
            list[0].Attributes["k"] = "2";
            list[0].Attributes.Remove("gone");
            list[0].Attributes.Add("n", "3");

            Assert.Equal("<a k=\"2\" n=\"3\" />", list.ToXmlString());
        }

        [Fact]
        public void Attributes_can_be_added_to_an_element_that_had_none()
        {
            var list = Xml.Load("<a><b>1</b></a>").ToList();
            var b = list[1];
            b.Attributes = b.Attributes ?? new Dictionary<string, string>();
            b.Attributes["lang"] = "en";

            Assert.Equal("<a> <b lang=\"en\">1</b> </a>", list.ToXmlString());
        }

        [Fact]
        public void Removing_every_attribute_writes_none()
        {
            var list = Xml.Load("<a k=\"1\">x</a>").ToList();
            list[0].Attributes.Clear();

            Assert.Equal("<a>x</a>", list.ToXmlString());
        }

        [Fact]
        public void Declaration_can_be_changed()
        {
            var list = Xml.Load("<?xml version=\"1.0\"?><a/>").ToList();
            list[0].Value = "version=\"1.0\" encoding=\"utf-16\"";

            Assert.Equal("<?xml version=\"1.0\" encoding=\"utf-16\"?> <a />", list.ToXmlString());
        }

        [Fact]
        public void Declaration_can_be_dropped_by_removing_its_entry()
        {
            var list = Xml.Load("<?xml version=\"1.0\"?><a>1</a>").ToList();
            list.RemoveAll(e => e.Name == "xml");

            Assert.Equal("<a>1</a>", list.ToXmlString());
        }

        [Fact]
        public void Bulk_edit_with_linq_updates_every_match()
        {
            var list = Xml.Load("<r><price>1</price><x><price>2</price></x><price>3</price></r>").ToList();

            foreach (var price in list.Where(e => e.Name == "price"))
            {
                price.Value = (int.Parse(price.Value) * 10).ToString();
            }

            Assert.Equal("<r> <price>10</price> <x> <price>20</price> </x> <price>30</price> </r>", list.ToXmlString());
        }

        [Fact]
        public void Swapping_two_leaf_siblings_swaps_them_in_the_output()
        {
            var list = Xml.Load("<r><a>1</a><b>2</b></r>").ToList();
            var tmp = list[1];
            list[1] = list[2];
            list[2] = tmp;

            Assert.Equal("<r> <b>2</b> <a>1</a> </r>", list.ToXmlString());
        }

        [Fact]
        public void Values_that_need_no_escaping_round_trip()
        {
            var list = Xml.Load("<a>x</a>").ToList();
            list[0].Value = "It's > 5 — ünïcödé ✓";

            var doc = Xml.Load(list.ToXmlString());

            Assert.Equal("It's > 5 — ünïcödé ✓", doc.DocumentElement.InnerText);
        }
    }

    /// <summary>Lists built with the public constructor, as described in the user guide.</summary>
    public class ManualConstructionTests
    {
        [Fact]
        public void Guide_example_produces_the_documented_output()
        {
            var list = new List<XmlElement>
            {
                new XmlElement("xml", "version=\"1.0\"", null, "#document", 0, ElementType.Document),
                new XmlElement("books", null, null, "#document", 2, ElementType.NotEmpty),
                new XmlElement("book", "Dune", new Dictionary<string, string> { ["id"] = "1" }, "books", 0, ElementType.NotEmpty),
                new XmlElement("book", null, null, "books", 0, ElementType.Empty),
            };

            Assert.Equal("<?xml version=\"1.0\"?> <books> <book id=\"1\">Dune</book> <book /> </books>", list.ToXmlString());
        }

        [Fact]
        public void Constructor_sets_public_properties()
        {
            var attributes = new Dictionary<string, string> { ["k"] = "v" };

            var e = new XmlElement("name", "value", attributes, "parent", 3, ElementType.NotEmpty);

            Assert.Equal("name", e.Name);
            Assert.Equal("value", e.Value);
            Assert.Same(attributes, e.Attributes);
            Assert.Equal("parent", e.Parent);
        }

        [Fact]
        public void Nested_tree_built_by_hand()
        {
            var list = new List<XmlElement>
            {
                new XmlElement("a", null, null, "#document", 2, ElementType.NotEmpty),
                new XmlElement("b", null, null, "a", 1, ElementType.NotEmpty),
                new XmlElement("c", "deep", null, "b", 0, ElementType.NotEmpty),
                new XmlElement("d", null, null, "a", 0, ElementType.Empty),
            };

            Assert.Equal("<a> <b> <c>deep</c> </b> <d /> </a>", list.ToXmlString());
        }

        [Fact]
        public void Hand_built_list_equals_one_from_ToList()
        {
            var fromDocument = Xml.Load("<a><b>1</b><c/></a>").ToList().ToXmlString();
            var byHand = new List<XmlElement>
            {
                new XmlElement("a", null, null, "#document", 2, ElementType.NotEmpty),
                new XmlElement("b", "1", null, "a", 0, ElementType.NotEmpty),
                new XmlElement("c", null, null, "a", 0, ElementType.Empty),
            }.ToXmlString();

            Assert.Equal(fromDocument, byHand);
        }

        [Fact]
        public void Enum_values_are_stable()
        {
            Assert.Equal(0, (int)ElementType.Empty);
            Assert.Equal(1, (int)ElementType.NotEmpty);
            Assert.Equal(2, (int)ElementType.Document);
            Assert.Equal(3, (int)ElementType.Useless);
        }
    }
}
