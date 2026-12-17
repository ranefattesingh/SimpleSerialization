using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Xunit;
using XmlElement = SimpleDataSerialization.Models.XmlElement;

namespace SimpleSerialization.Tests
{
    internal static class Xml
    {
        /// <summary>Loads xml the way the docs recommend (PreserveWhitespace = false).</summary>
        public static XmlDocument Load(string xml)
        {
            var doc = new XmlDocument();
            doc.LoadXml(xml);
            return doc;
        }

        /// <summary>One line per entry: Name | Value | attributes | Parent. Easy to compare and to read in failures.</summary>
        public static string Describe(IEnumerable<XmlElement> elements)
        {
            return string.Join("\n", elements.Select(Describe));
        }

        public static string Describe(XmlElement e)
        {
            string attributes = e.Attributes == null
                ? "null"
                : "{" + string.Join(",", e.Attributes.Select(a => a.Key + "=" + a.Value)) + "}";
            return e.Name + " | " + (e.Value ?? "null") + " | " + attributes + " | " + (e.Parent ?? "null");
        }
    }

    /// <summary>
    /// Compares two documents by meaning: element names, attributes (any order),
    /// text and child order. Ignores formatting such as "&lt;a&gt;&lt;/a&gt;" vs "&lt;a /&gt;"
    /// and whitespace between elements.
    /// </summary>
    internal static class XmlAssert
    {
        public static void Equivalent(XmlDocument expected, XmlDocument actual)
        {
            Assert.Equal(Declaration(expected), Declaration(actual));
            Equivalent(expected.DocumentElement, actual.DocumentElement, "/");
        }

        private static string Declaration(XmlDocument doc)
        {
            return doc.ChildNodes.OfType<XmlDeclaration>().FirstOrDefault()?.Value;
        }

        private static void Equivalent(System.Xml.XmlElement expected, System.Xml.XmlElement actual, string parentPath)
        {
            string path = parentPath + expected.Name;
            Assert.True(expected.Name == actual.Name, $"Name differs at {path}: expected {expected.Name}, got {actual.Name}");

            var expectedAttributes = expected.Attributes.Cast<XmlAttribute>().ToDictionary(a => a.Name, a => a.Value);
            var actualAttributes = actual.Attributes.Cast<XmlAttribute>().ToDictionary(a => a.Name, a => a.Value);
            Assert.True(
                expectedAttributes.Count == actualAttributes.Count
                && expectedAttributes.All(a => actualAttributes.TryGetValue(a.Key, out var v) && v == a.Value),
                $"Attributes differ at {path}");

            Assert.True(Text(expected) == Text(actual), $"Text differs at {path}: expected '{Text(expected)}', got '{Text(actual)}'");

            var expectedChildren = expected.ChildNodes.OfType<System.Xml.XmlElement>().ToList();
            var actualChildren = actual.ChildNodes.OfType<System.Xml.XmlElement>().ToList();
            Assert.True(expectedChildren.Count == actualChildren.Count,
                $"Child count differs at {path}: expected {expectedChildren.Count}, got {actualChildren.Count}");

            for (int i = 0; i < expectedChildren.Count; i++)
            {
                Equivalent(expectedChildren[i], actualChildren[i], path + "/");
            }
        }

        private static string Text(System.Xml.XmlElement element)
        {
            return string.Concat(element.ChildNodes.OfType<XmlText>().Select(t => t.Value));
        }
    }
}
