using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Xml;
using SimpleDataSerialization;
using Xunit;

namespace SimpleSerialization.Tests
{
    /// <summary>
    /// ToList followed by ToXmlString / ToXmlDocument must give back an equivalent
    /// document, for the kind of xml the library supports (see docs/guide.md).
    /// </summary>
    public class RoundTripTests
    {
        public static IEnumerable<object[]> SupportedDocuments => new[]
        {
            new object[] { "<a/>" },
            new object[] { "<a>text</a>" },
            new object[] { "<?xml version=\"1.0\"?><a>text</a>" },
            new object[] { "<?xml version=\"1.0\" encoding=\"utf-8\" standalone=\"no\"?><a/>" },
            new object[] { "<books><book id=\"1\" lang=\"en\"><title>Dune</title><author>Frank Herbert</author></book><book id=\"2\"/></books>" },
            new object[] { "<a><b><c><d><e>deep</e></d></c></b></a>" },
            new object[] { "<r><i>1</i><i>2</i><i/><i>4</i></r>" },
            new object[] { "<r xmlns=\"urn:x\" xmlns:p=\"urn:p\"><p:c p:a=\"1\">v</p:c><c/></r>" },
            new object[] { "<cfg>\n  <conn timeout=\"30\">Server=.;Db=x</conn>\n  <flag/>\n</cfg>" },
            new object[] { "<a note=\"it's &gt; 2\">x &gt; y © ✓</a>" },
            new object[] { "<a>  spaced text  </a>" },
        };

        [Theory]
        [MemberData(nameof(SupportedDocuments))]
        public void ToXmlDocument_is_equivalent_to_the_source(string xml)
        {
            var source = Xml.Load(xml);

            XmlAssert.Equivalent(source, source.ToList().ToXmlDocument());
        }

        [Theory]
        [MemberData(nameof(SupportedDocuments))]
        public void ToXmlString_parses_to_an_equivalent_document(string xml)
        {
            var source = Xml.Load(xml);

            XmlAssert.Equivalent(source, Xml.Load(source.ToList().ToXmlString()));
        }

        [Theory]
        [MemberData(nameof(SupportedDocuments))]
        public void Listing_the_result_again_gives_the_same_list(string xml)
        {
            var source = Xml.Load(xml);

            string once = Xml.Describe(source.ToList());
            string twice = Xml.Describe(source.ToList().ToXmlDocument().ToList());

            Assert.Equal(once, twice);
        }

        [Theory]
        [MemberData(nameof(SupportedDocuments))]
        public void Serializing_is_stable(string xml)
        {
            // Writing, reading and writing again gives the same text.
            string first = Xml.Load(xml).ToList().ToXmlString();
            string second = Xml.Load(first).ToList().ToXmlString();

            Assert.Equal(first, second);
        }

        [Fact]
        public void Random_documents_round_trip()
        {
            var random = new Random(20211014); // fixed seed: failures are reproducible
            for (int i = 0; i < 300; i++)
            {
                string xml = RandomDocument(random);
                var source = Xml.Load(xml);

                try
                {
                    XmlAssert.Equivalent(source, source.ToList().ToXmlDocument());
                }
                catch (Exception ex)
                {
                    throw new Exception($"Document #{i} did not round trip:\n{xml}", ex);
                }
            }
        }

        private static readonly string[] Names = { "a", "b", "item", "Entry", "x-y", "n.m", "_u", "data1" };
        private const string SafeChars = "abcXYZ019 -_.,;:!?'>()[]{}+=*/\\|~^$%#@©é✓";

        internal static string RandomDocument(Random random)
        {
            var sb = new StringBuilder();
            if (random.Next(2) == 0)
            {
                sb.Append("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
            }

            AppendElement(sb, random, depth: 0);
            return sb.ToString();
        }

        private static void AppendElement(StringBuilder sb, Random random, int depth)
        {
            string name = Names[random.Next(Names.Length)];
            sb.Append('<').Append(name);

            var attributeNames = Names.OrderBy(_ => random.Next()).Take(random.Next(4));
            foreach (string attribute in attributeNames)
            {
                sb.Append(' ').Append(attribute).Append("=\"").Append(RandomText(random, allowEmpty: true)).Append('"');
            }

            int kind = depth >= 6 ? random.Next(2) : random.Next(3);
            switch (kind)
            {
                case 0: // empty
                    sb.Append("/>");
                    return;
                case 1: // text
                    sb.Append('>').Append(RandomText(random, allowEmpty: false));
                    break;
                default: // children
                    sb.Append('>');
                    int children = 1 + random.Next(4);
                    for (int i = 0; i < children; i++)
                    {
                        AppendElement(sb, random, depth + 1);
                    }
                    break;
            }

            sb.Append("</").Append(name).Append('>');
        }

        private static string RandomText(Random random, bool allowEmpty)
        {
            int length = random.Next(allowEmpty ? 0 : 1, 12);
            var chars = Enumerable.Range(0, length).Select(_ => SafeChars[random.Next(SafeChars.Length)]).ToArray();
            string text = new string(chars);
            if (!allowEmpty)
            {
                // A text node of only spaces is dropped by XmlDocument, so keep one visible character.
                if (text.Trim().Length == 0) text += "z";
                // Text ending in '>' gains a space on output (known issue 10), so avoid it here.
                if (text.EndsWith(">")) text += "z";
            }

            return text;
        }
    }
}
