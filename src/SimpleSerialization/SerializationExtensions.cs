using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;

namespace SimpleDataSerialization
{
    /// <summary>
    /// Turns xml into a flat list of <see cref="XmlEntry"/> objects and back.
    /// </summary>
    public static partial class SerializationExtensions
    {
        // ------------------------------------------------------------------
        // Reading
        // ------------------------------------------------------------------

        /// <summary>
        /// Lists the nodes of a document, or an element and its descendants, in document order:
        /// each element is followed by its descendants.
        /// </summary>
        /// <param name="node">An <see cref="XmlDocument"/> or an element. It is not changed.</param>
        /// <param name="options">What to include, or <c>null</c> for everything.</param>
        /// <returns>A new list. Text is decoded (<c>&amp;amp;</c> becomes <c>&amp;</c>).</returns>
        /// <exception cref="ArgumentNullException"><paramref name="node"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentException"><paramref name="node"/> is not a document or an element.</exception>
        public static List<XmlEntry> ToList(this XmlNode node, XmlListOptions options = null)
        {
            if (node == null)
            {
                throw new ArgumentNullException(nameof(node));
            }

            if (node.NodeType != XmlNodeType.Document && node.NodeType != XmlNodeType.Element)
            {
                throw new ArgumentException("Only a document or an element can be listed, not a node of type " + node.NodeType + ".", nameof(node));
            }

            return XmlListReader.Read(node, options ?? new XmlListOptions());
        }

        /// <summary>Lists the nodes of an <see cref="XDocument"/> in document order.</summary>
        /// <param name="document">The document. It is not changed.</param>
        /// <param name="options">What to include, or <c>null</c> for everything.</param>
        /// <returns>A new list.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="document"/> is <c>null</c>.</exception>
        public static List<XmlEntry> ToList(this XDocument document, XmlListOptions options = null)
        {
            if (document == null)
            {
                throw new ArgumentNullException(nameof(document));
            }

            // An XDocument holds whitespace only if it is meant to be there, so keep it.
            string xml = document.Declaration?.ToString() + document.ToString(SaveOptions.DisableFormatting);
            return LoadDocument(xml, preserveWhitespace: true).ToList(options);
        }

        /// <summary>Lists the nodes of an xml text in document order.</summary>
        /// <param name="xml">The xml. Whitespace between tags is ignored.</param>
        /// <param name="options">What to include, or <c>null</c> for everything.</param>
        /// <returns>A new list.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="xml"/> is <c>null</c>.</exception>
        /// <exception cref="XmlException"><paramref name="xml"/> is not well-formed.</exception>
        public static List<XmlEntry> Parse(string xml, XmlListOptions options = null)
        {
            if (xml == null)
            {
                throw new ArgumentNullException(nameof(xml));
            }

            return LoadDocument(xml, preserveWhitespace: false).ToList(options);
        }

        /// <summary>Reads an xml file and lists its nodes in document order.</summary>
        /// <param name="path">The path of the file.</param>
        /// <param name="options">What to include, or <c>null</c> for everything.</param>
        /// <returns>A new list.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="path"/> is <c>null</c>.</exception>
        /// <exception cref="IOException">The file cannot be read.</exception>
        /// <exception cref="XmlException">The xml is not well-formed.</exception>
        public static List<XmlEntry> Load(string path, XmlListOptions options = null)
        {
            using (FileStream stream = File.OpenRead(path))
            {
                return Load(stream, options);
            }
        }

        /// <summary>Reads xml from a stream, in the encoding it declares, and lists its nodes in document order.</summary>
        /// <param name="stream">The stream. It is not closed.</param>
        /// <param name="options">What to include, or <c>null</c> for everything.</param>
        /// <returns>A new list.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="stream"/> is <c>null</c>.</exception>
        /// <exception cref="XmlException">The xml is not well-formed.</exception>
        public static List<XmlEntry> Load(Stream stream, XmlListOptions options = null)
        {
            if (stream == null)
            {
                throw new ArgumentNullException(nameof(stream));
            }

            var document = new XmlDocument { XmlResolver = null };
            document.Load(stream);
            return document.ToList(options);
        }

        // ------------------------------------------------------------------
        // Writing
        // ------------------------------------------------------------------

        /// <summary>
        /// Writes the entries as xml text. An entry is written inside its <see cref="XmlEntry.Parent"/>,
        /// after the siblings that come before it in the list. Entries whose parent is not in the
        /// list are left out, with their descendants.
        /// </summary>
        /// <param name="entries">The entries. They are not changed.</param>
        /// <param name="options">How to write, or <c>null</c> for the defaults.</param>
        /// <returns>The xml text.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="entries"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentException"><paramref name="entries"/> contains <c>null</c>, or the same entry twice.</exception>
        /// <exception cref="XmlException">The result is not well-formed, for example because of an invalid name or a second root element.</exception>
        public static string ToXmlString(this IEnumerable<XmlEntry> entries, XmlStringOptions options = null)
        {
            options = options ?? new XmlStringOptions();
            var tree = new XmlListTree(entries);
            Validate(tree, options);
            return Build(tree, options);
        }

        /// <summary>Writes the entries into a new <see cref="XmlDocument"/>. See <see cref="ToXmlString"/>.</summary>
        /// <param name="entries">The entries. They are not changed.</param>
        /// <param name="options">How to write, or <c>null</c> for the defaults.</param>
        /// <returns>A new document.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="entries"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentException"><paramref name="entries"/> contains <c>null</c>, or the same entry twice.</exception>
        /// <exception cref="XmlException">The result is not well-formed.</exception>
        public static XmlDocument ToXmlDocument(this IEnumerable<XmlEntry> entries, XmlStringOptions options = null)
        {
            options = options ?? new XmlStringOptions();
            XmlDocument document = LoadDocument(Build(new XmlListTree(entries), options), KeepsWhitespace(options));

            // Only loading needs the setting. With the default, Save() indents as usual.
            document.PreserveWhitespace = false;
            return document;
        }

        /// <summary>Writes the entries into a new <see cref="XDocument"/>. See <see cref="ToXmlString"/>.</summary>
        /// <param name="entries">The entries. They are not changed.</param>
        /// <param name="options">How to write, or <c>null</c> for the defaults.</param>
        /// <returns>A new document.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="entries"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentException"><paramref name="entries"/> contains <c>null</c>, or the same entry twice.</exception>
        /// <exception cref="XmlException">The result is not well-formed.</exception>
        public static XDocument ToXDocument(this IEnumerable<XmlEntry> entries, XmlStringOptions options = null)
        {
            options = options ?? new XmlStringOptions();
            bool keepWhitespace = KeepsWhitespace(options);
            using (XmlReader reader = CreateReader(new StringReader(Build(new XmlListTree(entries), options)), ignoreWhitespace: !keepWhitespace))
            {
                return XDocument.Load(reader, keepWhitespace ? LoadOptions.PreserveWhitespace : LoadOptions.None);
            }
        }

        /// <summary>
        /// Writes the entries as xml text to a writer, and flushes it. The text is streamed, not built in
        /// memory, unless it is indented. <see cref="XmlStringOptions.Validate"/> checks it in a separate
        /// pass first, which takes about as long as writing.
        /// </summary>
        /// <param name="entries">The entries. They are not changed.</param>
        /// <param name="writer">The writer. It is not closed.</param>
        /// <param name="options">How to write, or <c>null</c> for the defaults.</param>
        /// <exception cref="ArgumentNullException"><paramref name="entries"/> or <paramref name="writer"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentException"><paramref name="entries"/> contains <c>null</c>, or the same entry twice.</exception>
        /// <exception cref="XmlException">The result is not well-formed. With <c>Validate</c>, nothing has been written then.</exception>
        public static void WriteTo(this IEnumerable<XmlEntry> entries, TextWriter writer, XmlStringOptions options = null)
        {
            if (writer == null)
            {
                throw new ArgumentNullException(nameof(writer));
            }

            foreach (string chunk in Output(new XmlListTree(entries), options ?? new XmlStringOptions()))
            {
                writer.Write(chunk);
            }

            writer.Flush();
        }

        /// <summary>
        /// Writes the entries as xml to a stream, in the encoding that the xml declaration names, or else
        /// in UTF-8 without a byte order mark. Characters that the encoding lacks become character references.
        /// See <see cref="WriteTo(IEnumerable{XmlEntry}, TextWriter, XmlStringOptions)"/>.
        /// </summary>
        /// <param name="entries">The entries. They are not changed.</param>
        /// <param name="stream">The stream. It is not closed.</param>
        /// <param name="options">How to write, or <c>null</c> for the defaults.</param>
        /// <exception cref="ArgumentNullException"><paramref name="entries"/> or <paramref name="stream"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentException"><paramref name="entries"/> contains <c>null</c>, or the same entry twice.</exception>
        /// <exception cref="XmlException">The result is not well-formed.</exception>
        public static void WriteTo(this IEnumerable<XmlEntry> entries, Stream stream, XmlStringOptions options = null)
        {
            if (stream == null)
            {
                throw new ArgumentNullException(nameof(stream));
            }

            IEnumerable<string> output = Output(entries, options, out Encoding encoding);
            using (var writer = new StreamWriter(stream, encoding, 4096, leaveOpen: true))
            {
                foreach (string chunk in output)
                {
                    writer.Write(chunk);
                }
            }
        }

        /// <summary>
        /// Writes the entries as xml text to a writer without blocking on it, and flushes it. Streams
        /// and validates like <see cref="WriteTo(IEnumerable{XmlEntry}, TextWriter, XmlStringOptions)"/>.
        /// </summary>
        /// <param name="entries">The entries. Do not change them until the task completes.</param>
        /// <param name="writer">The writer. It is not closed.</param>
        /// <param name="options">How to write, or <c>null</c> for the defaults.</param>
        /// <param name="cancellationToken">Cancels the writing.</param>
        /// <returns>A task that completes when everything is written.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="entries"/> or <paramref name="writer"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentException"><paramref name="entries"/> contains <c>null</c>, or the same entry twice.</exception>
        /// <exception cref="XmlException">The result is not well-formed. With <c>Validate</c>, nothing has been written then.</exception>
        public static Task WriteToAsync(this IEnumerable<XmlEntry> entries, TextWriter writer, XmlStringOptions options = null, CancellationToken cancellationToken = default)
        {
            if (writer == null)
            {
                throw new ArgumentNullException(nameof(writer));
            }

            return WriteAsync(Output(new XmlListTree(entries), options ?? new XmlStringOptions()), writer, cancellationToken);
        }

        /// <summary>
        /// Writes the entries as xml to a stream without blocking on it, in the same way and
        /// encoding as <see cref="WriteTo(IEnumerable{XmlEntry}, Stream, XmlStringOptions)"/>.
        /// </summary>
        /// <param name="entries">The entries. Do not change them until the task completes.</param>
        /// <param name="stream">The stream. It is not closed.</param>
        /// <param name="options">How to write, or <c>null</c> for the defaults.</param>
        /// <param name="cancellationToken">Cancels the writing.</param>
        /// <returns>A task that completes when everything is written.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="entries"/> or <paramref name="stream"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentException"><paramref name="entries"/> contains <c>null</c>, or the same entry twice.</exception>
        /// <exception cref="XmlException">The result is not well-formed. With <c>Validate</c>, nothing has been written then.</exception>
        public static Task WriteToAsync(this IEnumerable<XmlEntry> entries, Stream stream, XmlStringOptions options = null, CancellationToken cancellationToken = default)
        {
            if (stream == null)
            {
                throw new ArgumentNullException(nameof(stream));
            }

            IEnumerable<string> output = Output(entries, options, out Encoding encoding);

            // Not disposed, because that would flush the stream synchronously, which some streams (such as
            // ASP.NET Core responses) do not allow. WriteAsync has flushed everything by then.
            var writer = new StreamWriter(stream, encoding, 4096, leaveOpen: true);
            return WriteAsync(output, writer, cancellationToken);
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        /// <summary>Whether all whitespace in the written text comes from the entries.</summary>
        private static bool KeepsWhitespace(XmlStringOptions options) => options.Formatting == XmlOutputFormatting.None;

        /// <summary>Validates if asked to, then gives the text in pieces.</summary>
        private static IEnumerable<string> Output(XmlListTree tree, XmlStringOptions options)
        {
            Validate(tree, options);
            return options.Formatting == XmlOutputFormatting.Indented
                ? new[] { Build(tree, options) }
                : XmlListWriter.Chunks(tree, options);
        }

        /// <summary>The same for writing to a stream, with its encoding.</summary>
        private static IEnumerable<string> Output(IEnumerable<XmlEntry> entries, XmlStringOptions options, out Encoding encoding)
        {
            if (entries == null)
            {
                throw new ArgumentNullException(nameof(entries));
            }

            var list = new List<XmlEntry>(entries);
            encoding = XmlOutputEncoding.For(list);
            return Output(new XmlListTree(list), options ?? new XmlStringOptions());
        }

        private static async Task WriteAsync(IEnumerable<string> output, TextWriter writer, CancellationToken cancellationToken)
        {
            foreach (string chunk in output)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await writer.WriteAsync(chunk).ConfigureAwait(false);
            }

            cancellationToken.ThrowIfCancellationRequested();
            await writer.FlushAsync().ConfigureAwait(false);
        }

        /// <summary>Throws if the text is not well-formed, without building it in memory.</summary>
        private static void Validate(XmlListTree tree, XmlStringOptions options)
        {
            // Indenting parses the text anyway.
            if (options.Validate && options.Formatting != XmlOutputFormatting.Indented)
            {
                using (var text = new ChunkReader(XmlListWriter.Chunks(tree, options)))
                using (XmlReader reader = CreateReader(text))
                {
                    while (reader.Read())
                    {
                    }
                }
            }
        }

        private static string Build(XmlListTree tree, XmlStringOptions options)
        {
            string xml = string.Concat(XmlListWriter.Chunks(tree, options));
            return options.Formatting == XmlOutputFormatting.Indented ? Indent(xml) : xml;
        }

        /// <summary>Loads xml without ever fetching external DTDs or entities.</summary>
        private static XmlDocument LoadDocument(string xml, bool preserveWhitespace)
        {
            var document = new XmlDocument { XmlResolver = null, PreserveWhitespace = preserveWhitespace };
            document.LoadXml(xml);
            return document;
        }

        private static XmlReader CreateReader(TextReader xml, bool ignoreWhitespace = false)
        {
            return XmlReader.Create(xml, new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Parse,
                XmlResolver = null,
                MaxCharactersFromEntities = 10000000,
                IgnoreWhitespace = ignoreWhitespace,
            });
        }

        private static string Indent(string xml)
        {
            var settings = new XmlWriterSettings
            {
                Indent = true,
                IndentChars = "  ",
                NewLineChars = "\n",
                NewLineHandling = NewLineHandling.Entitize, // keep \r in values
                OmitXmlDeclaration = true,
            };

            using (var output = new StringWriter(CultureInfo.InvariantCulture))
            using (XmlReader reader = CreateReader(new StringReader(xml)))
            {
                reader.Read();
                if (reader.NodeType == XmlNodeType.XmlDeclaration)
                {
                    // Written by hand: XmlWriter would drop it or replace it with its own.
                    output.Write("<?xml " + reader.Value + "?>\n");
                    reader.Read();
                }

                using (XmlWriter writer = XmlWriter.Create(output, settings))
                {
                    while (!reader.EOF)
                    {
                        writer.WriteNode(reader, true);
                    }
                }

                return output.ToString();
            }
        }
    }
}
