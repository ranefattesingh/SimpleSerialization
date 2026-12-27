using System;
using System.Linq;
using System.Xml;
using SimpleDataSerialization;
using Xunit;

namespace SimpleSerialization.Tests
{
    /// <summary>Random documents with every kind of node, from fixed seeds.</summary>
    public class RandomDocumentTests
    {
        private static readonly string[] Texts = { "x", "a & b", "1 < 2", "x>", "\"q\"", " ", "\n  ", "é", "]]>", "tab\t", "cr\r" };

        private static XmlDocument Create(Random random)
        {
            var doc = new XmlDocument { PreserveWhitespace = true };
            if (random.Next(2) == 0)
            {
                doc.AppendChild(doc.CreateXmlDeclaration("1.0", "utf-8", null));
            }

            doc.AppendChild(doc.CreateComment("top"));
            Fill(doc, (System.Xml.XmlElement)doc.AppendChild(doc.CreateElement("root")), random, 0);
            return doc;
        }

        private static void Fill(XmlDocument doc, System.Xml.XmlElement element, Random random, int depth)
        {
            string Text() => Texts[random.Next(Texts.Length)];

            for (int i = random.Next(3); i > 0; i--)
            {
                element.SetAttribute("a" + i, Text());
            }

            bool lastWasText = false;
            for (int i = random.Next(depth > 4 ? 1 : 6); i > 0; i--)
            {
                int kind = random.Next(lastWasText ? 5 : 7);
                lastWasText = kind >= 5;
                switch (kind)
                {
                    case 0:
                        element.AppendChild(doc.CreateComment("c"));
                        break;
                    case 1:
                        element.AppendChild(doc.CreateCDataSection("<" + random.Next(9) + "&"));
                        break;
                    case 2:
                        element.AppendChild(doc.CreateProcessingInstruction("pi", "d"));
                        break;
                    case 3:
                    case 4:
                        var child = doc.CreateElement("e" + random.Next(3));
                        element.AppendChild(child);
                        Fill(doc, child, random, depth + 1);
                        break;
                    default:
                        element.AppendChild(doc.CreateTextNode(Text()));
                        break;
                }
            }
        }

        [Fact]
        public void Documents_survive_the_round_trip()
        {
            for (int seed = 0; seed < 1000; seed++)
            {
                // Through text once, so that both sides went through a parser.
                var expected = new XmlDocument { PreserveWhitespace = true };
                expected.LoadXml(Create(new Random(seed)).ToList().ToXmlString());

                Assert.True(Create(new Random(seed)).DocumentElement.InnerText == expected.DocumentElement.InnerText, "text differs, seed " + seed);
                Assert.True(expected.OuterXml == expected.ToList().ToXmlDocument().OuterXml, "seed " + seed);
                Assert.True(expected.OuterXml == expected.ToList().Clone().ToXmlDocument().OuterXml, "clone, seed " + seed);
            }
        }

        [Fact]
        public void Random_edits_match_the_same_edits_on_the_document()
        {
            for (int seed = 0; seed < 1000; seed++)
            {
                var random = new Random(seed);
                XmlDocument doc = Create(random);
                var list = doc.ToList(new XmlListOptions { IncludeNonElementNodes = false, IncludeMixedText = false });
                doc = list.ToXmlDocument();
                list = doc.ToList();

                for (int edit = 0; edit < 5; edit++)
                {
                    // Element n of the document is element n of the list, as both are in document order.
                    var nodes = doc.SelectNodes("//*").Cast<System.Xml.XmlElement>().ToList();
                    var elements = list.Where(e => e.Kind == XmlEntryKind.Element).ToList();
                    Assert.Equal(nodes.Select(n => n.Name), elements.Select(e => e.Name));

                    int n = random.Next(nodes.Count);
                    if (random.Next(2) == 0)
                    {
                        nodes[n].AppendChild(doc.CreateElement("new"));
                        list.AppendChild(elements[n], new XmlEntry("new"));
                    }
                    else if (n > 0)
                    {
                        System.Xml.XmlNode parent = nodes[n].ParentNode;
                        parent.RemoveChild(nodes[n]);
                        list.RemoveSubtree(elements[n]);
                    }
                }

                var expected = new XmlDocument();
                expected.LoadXml(doc.OuterXml);
                var actual = new XmlDocument();
                actual.LoadXml(list.ToXmlString());
                foreach (XmlDocument d in new[] { expected, actual })
                {
                    foreach (System.Xml.XmlElement e in d.SelectNodes("//*"))
                    {
                        if (!e.HasChildNodes) e.IsEmpty = true; // <a></a> and <a /> mean the same
                    }
                }

                Assert.True(expected.OuterXml == actual.OuterXml, "seed " + seed);
            }
        }
    }
}
