using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using XmlElement = SimpleDataSerialization.Models.XmlElement;

namespace SimpleDataSerialization
{
    public static partial class SerializationExtensions
    {
        // ------------------------------------------------------------------
        // More inputs
        // ------------------------------------------------------------------

        /// <summary>
        /// Flattens a document, or an element and its descendants, into a list of entries in
        /// document order. For a document the result is the same as <see cref="ToList(XmlDocument)"/>.
        /// </summary>
        /// <param name="node">An <see cref="XmlDocument"/> or a <see cref="System.Xml.XmlElement"/>. It is not changed.</param>
        /// <returns>A new list. For an element, the first entry is that element.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="node"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentException"><paramref name="node"/> is neither a document nor an element.</exception>
        public static List<XmlElement> ToList(this XmlNode node)
        {
            return ToList(node, new XmlListOptions());
        }

        /// <summary>
        /// Flattens a document, or an element and its descendants, into a list of entries, with options.
        /// </summary>
        /// <param name="node">An <see cref="XmlDocument"/> or a <see cref="System.Xml.XmlElement"/>. It is not changed.</param>
        /// <param name="options">What to include. A new <see cref="XmlListOptions"/> gives the 1.0.4 list.</param>
        /// <returns>A new list.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="node"/> or <paramref name="options"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentException"><paramref name="node"/> is neither a document nor an element.</exception>
        public static List<XmlElement> ToList(this XmlNode node, XmlListOptions options)
        {
            if (node == null)
            {
                throw new ArgumentNullException(nameof(node));
            }

            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            if (node.NodeType != XmlNodeType.Document && node.NodeType != XmlNodeType.Element)
            {
                throw new ArgumentException("Only a document or an element can be listed, not a node of type " + node.NodeType + ".", nameof(node));
            }

            return Flatten(node, options);
        }

        /// <summary>
        /// Flattens a LINQ to XML document into a list of entries. Same result as loading the
        /// document's text into an <see cref="XmlDocument"/> and calling <see cref="ToList(XmlDocument)"/>.
        /// </summary>
        /// <param name="document">The document. It is not changed.</param>
        /// <returns>A new list.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="document"/> is <c>null</c>.</exception>
        public static List<XmlElement> ToList(this XDocument document)
        {
            return ToList(document, new XmlListOptions());
        }

        /// <summary>Flattens a LINQ to XML document into a list of entries, with options.</summary>
        /// <param name="document">The document. It is not changed.</param>
        /// <param name="options">What to include.</param>
        /// <returns>A new list.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="document"/> or <paramref name="options"/> is <c>null</c>.</exception>
        public static List<XmlElement> ToList(this XDocument document, XmlListOptions options)
        {
            if (document == null)
            {
                throw new ArgumentNullException(nameof(document));
            }

            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            string declaration = document.Declaration?.ToString() ?? string.Empty;
            return Parse(declaration + document.ToString(SaveOptions.DisableFormatting), options);
        }

        /// <summary>
        /// Parses xml text and flattens it into a list of entries. Same as loading the text with
        /// <see cref="XmlDocument.LoadXml"/> and calling <see cref="ToList(XmlDocument)"/>.
        /// </summary>
        /// <param name="xml">The xml text.</param>
        /// <returns>A new list.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="xml"/> is <c>null</c>.</exception>
        /// <exception cref="XmlException"><paramref name="xml"/> is not well-formed.</exception>
        public static List<XmlElement> Parse(string xml)
        {
            return Parse(xml, new XmlListOptions());
        }

        /// <summary>Parses xml text and flattens it into a list of entries, with options.</summary>
        /// <param name="xml">The xml text.</param>
        /// <param name="options">What to include.</param>
        /// <returns>A new list.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="xml"/> or <paramref name="options"/> is <c>null</c>.</exception>
        /// <exception cref="XmlException"><paramref name="xml"/> is not well-formed.</exception>
        public static List<XmlElement> Parse(string xml, XmlListOptions options)
        {
            if (xml == null)
            {
                throw new ArgumentNullException(nameof(xml));
            }

            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            var document = new XmlDocument();
            document.LoadXml(xml);
            return Flatten(document, options);
        }

        // ------------------------------------------------------------------
        // More outputs
        // ------------------------------------------------------------------

        /// <summary>Writes entries back to xml text, with options.</summary>
        /// <param name="xmlElements">The entries, for example a list or an array. They are not changed.</param>
        /// <param name="options">How to write. A new <see cref="XmlStringOptions"/> gives the same text as <see cref="ToXmlString(List{XmlElement})"/>.</param>
        /// <returns>The xml text.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="xmlElements"/> or <paramref name="options"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentException"><paramref name="xmlElements"/> contains <c>null</c>.</exception>
        /// <exception cref="XmlException">The result is not well-formed and <see cref="XmlStringOptions.Validate"/> is set, or <see cref="XmlOutputFormatting.Indented"/> is used.</exception>
        public static string ToXmlString(this IEnumerable<XmlElement> xmlElements, XmlStringOptions options)
        {
            CheckArguments(xmlElements, options);

            string xml = Format(Build(xmlElements, options), options.Formatting);
            if (options.Validate && options.Formatting != XmlOutputFormatting.Indented)
            {
                new XmlDocument().LoadXml(xml);
            }

            return xml;
        }

        /// <summary>Writes entries back into a new <see cref="XmlDocument"/>, with options.</summary>
        /// <param name="elements">The entries. They are not changed.</param>
        /// <param name="options">How to write.</param>
        /// <returns>A new document. The text is parsed once.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="elements"/> or <paramref name="options"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentException"><paramref name="elements"/> contains <c>null</c>.</exception>
        /// <exception cref="XmlException">The result is not well-formed xml.</exception>
        public static XmlDocument ToXmlDocument(this IEnumerable<XmlElement> elements, XmlStringOptions options)
        {
            CheckArguments(elements, options);

            var document = new XmlDocument();
            document.LoadXml(Format(Build(elements, options), options.Formatting));
            return document;
        }

        /// <summary>
        /// Writes entries back into a new LINQ to XML document, with the default
        /// <see cref="XmlStringOptions"/> (values are not escaped).
        /// </summary>
        /// <param name="elements">The entries. They are not changed.</param>
        /// <returns>A new document.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="elements"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentException"><paramref name="elements"/> contains <c>null</c>.</exception>
        /// <exception cref="XmlException">The result is not well-formed xml.</exception>
        public static XDocument ToXDocument(this IEnumerable<XmlElement> elements)
        {
            return ToXDocument(elements, new XmlStringOptions());
        }

        /// <summary>Writes entries back into a new LINQ to XML document, with options.</summary>
        /// <param name="elements">The entries. They are not changed.</param>
        /// <param name="options">How to write.</param>
        /// <returns>A new document. Whitespace between elements is not kept.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="elements"/> or <paramref name="options"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentException"><paramref name="elements"/> contains <c>null</c>.</exception>
        /// <exception cref="XmlException">The result is not well-formed xml.</exception>
        public static XDocument ToXDocument(this IEnumerable<XmlElement> elements, XmlStringOptions options)
        {
            CheckArguments(elements, options);

            return XDocument.Parse(Format(Build(elements, options), options.Formatting));
        }

        /// <summary>
        /// Writes entries as xml to a <see cref="TextWriter"/>. With <see cref="XmlStringOptions.Validate"/>
        /// set to <c>false</c> and no indenting, the output is streamed without building the whole
        /// text in memory; otherwise the text is built and checked first, so nothing is written when it is not valid.
        /// </summary>
        /// <param name="xmlElements">The entries. They are not changed.</param>
        /// <param name="writer">Where to write. It is flushed, not closed.</param>
        /// <param name="options">How to write.</param>
        /// <exception cref="ArgumentNullException">An argument is <c>null</c>.</exception>
        /// <exception cref="ArgumentException"><paramref name="xmlElements"/> contains <c>null</c>.</exception>
        /// <exception cref="XmlException">The result is not well-formed and is checked (see above).</exception>
        public static void WriteTo(this IEnumerable<XmlElement> xmlElements, TextWriter writer, XmlStringOptions options)
        {
            CheckArguments(xmlElements, options);
            if (writer == null)
            {
                throw new ArgumentNullException(nameof(writer));
            }

            if (options.Validate || options.Formatting == XmlOutputFormatting.Indented)
            {
                writer.Write(ToXmlString(xmlElements, options));
            }
            else if (options.Formatting == XmlOutputFormatting.SpaceBetweenElements)
            {
                Write(xmlElements, new SpacingTextWriter(writer), options);
            }
            else
            {
                Write(xmlElements, writer, options);
            }

            writer.Flush();
        }

        /// <summary>
        /// Writes entries as xml to a stream, encoded as UTF-8 without a byte order mark.
        /// See <see cref="WriteTo(IEnumerable{XmlElement}, TextWriter, XmlStringOptions)"/>.
        /// </summary>
        /// <param name="xmlElements">The entries. They are not changed.</param>
        /// <param name="stream">Where to write. It is flushed, not closed.</param>
        /// <param name="options">How to write.</param>
        /// <exception cref="ArgumentNullException">An argument is <c>null</c>.</exception>
        /// <exception cref="ArgumentException"><paramref name="xmlElements"/> contains <c>null</c>.</exception>
        /// <exception cref="XmlException">The result is not well-formed and is checked.</exception>
        public static void WriteTo(this IEnumerable<XmlElement> xmlElements, Stream stream, XmlStringOptions options)
        {
            if (stream == null)
            {
                throw new ArgumentNullException(nameof(stream));
            }

            using (var writer = new StreamWriter(stream, new UTF8Encoding(false), 4096, leaveOpen: true))
            {
                WriteTo(xmlElements, writer, options);
            }
        }

        private static void CheckArguments(IEnumerable<XmlElement> elements, XmlStringOptions options)
        {
            if (elements == null)
            {
                throw new ArgumentNullException(nameof(elements));
            }

            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }
        }

        private static string Format(string xml, XmlOutputFormatting formatting)
        {
            switch (formatting)
            {
                case XmlOutputFormatting.None:
                    return xml;
                case XmlOutputFormatting.Indented:
                    return Indent(xml);
                default:
                    return xml.Replace("><", "> <");
            }
        }

        /// <summary>Re-writes well-formed xml with one element per line. Mixed content is left as it is.</summary>
        private static string Indent(string xml)
        {
            var readerSettings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Parse,
                XmlResolver = null,
                MaxCharactersFromEntities = 10000000,
            };

            var writerSettings = new XmlWriterSettings
            {
                Indent = true,
                IndentChars = "  ",
                NewLineChars = "\n",
                OmitXmlDeclaration = true,
                ConformanceLevel = ConformanceLevel.Document,
            };

            using (var output = new StringWriter(CultureInfo.InvariantCulture))
            using (var reader = XmlReader.Create(new StringReader(xml), readerSettings))
            {
                reader.Read();
                if (reader.NodeType == XmlNodeType.XmlDeclaration)
                {
                    // Written by hand: XmlWriter would drop it or replace it with its own.
                    output.Write("<?xml ");
                    output.Write(reader.Value);
                    output.Write("?>");
                    output.Write(writerSettings.NewLineChars);
                    reader.Read();
                }

                using (XmlWriter writer = XmlWriter.Create(output, writerSettings))
                {
                    while (!reader.EOF)
                    {
                        writer.WriteNode(reader, true);
                    }
                }

                return output.ToString();
            }
        }

        /// <summary>
        /// Inserts a space between every <c>&gt;</c> directly followed by <c>&lt;</c>: the streaming
        /// equivalent of 1.0.4's <c>Replace("&gt;&lt;", "&gt; &lt;")</c>.
        /// </summary>
        private sealed class SpacingTextWriter : TextWriter
        {
            private readonly TextWriter inner;
            private bool lastWasGreaterThan;

            public SpacingTextWriter(TextWriter inner)
                : base(CultureInfo.InvariantCulture)
            {
                this.inner = inner;
            }

            public override Encoding Encoding => inner.Encoding;

            public override void Write(char value)
            {
                if (lastWasGreaterThan && value == '<')
                {
                    inner.Write(' ');
                }

                inner.Write(value);
                lastWasGreaterThan = value == '>';
            }

            public override void Write(string value)
            {
                if (string.IsNullOrEmpty(value))
                {
                    return;
                }

                int start = 0;
                for (int i = 0; i < value.Length; i++)
                {
                    bool previousIsGreaterThan = i == 0 ? lastWasGreaterThan : value[i - 1] == '>';
                    if (value[i] == '<' && previousIsGreaterThan)
                    {
                        inner.Write(value.Substring(start, i - start));
                        inner.Write(' ');
                        start = i;
                    }
                }

                inner.Write(value.Substring(start));
                lastWasGreaterThan = value[value.Length - 1] == '>';
            }

            public override void Flush() => inner.Flush();
        }
    }
}
