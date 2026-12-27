using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml;

namespace SimpleDataSerialization
{
    /// <summary>Writes entries as xml text. Iterative, so deep documents do not overflow the stack.</summary>
    internal static class XmlListWriter
    {
        private const int ChunkLength = 16 * 1024;

        /// <summary>
        /// The xml text in pieces of about 16,000 characters, made while they are read.
        /// Formatting <see cref="XmlOutputFormatting.Indented"/> is not applied here.
        /// </summary>
        public static IEnumerable<string> Chunks(XmlListTree tree, XmlStringOptions options)
        {
            var writer = new StringWriter(CultureInfo.InvariantCulture);
            StringBuilder text = writer.GetStringBuilder();
            var output = new Output(writer, options);

            // The 1.x layout would put a space inside <a></a>, so it uses <a /> as 1.x did.
            bool shortenEmptyText = options.Formatting == XmlOutputFormatting.SpaceBetweenElements;

            var open = new Stack<KeyValuePair<XmlEntry, int>>(); // element, index of its next child
            open.Push(new KeyValuePair<XmlEntry, int>(null, 0));

            while (open.Count > 0)
            {
                if (text.Length >= ChunkLength)
                {
                    yield return text.ToString();
                    text.Clear();
                }

                KeyValuePair<XmlEntry, int> current = open.Pop();
                List<XmlEntry> children = tree.ChildrenOf(current.Key);
                if (current.Value == children.Count)
                {
                    if (current.Key != null)
                    {
                        output.End(current.Key);
                    }

                    continue;
                }

                open.Push(new KeyValuePair<XmlEntry, int>(current.Key, current.Value + 1));
                XmlEntry child = children[current.Value];
                if (child.Kind != XmlEntryKind.Element)
                {
                    output.Leaf(child);
                }
                else if (output.Start(child, isEmpty: tree.ChildrenOf(child).Count == 0 && (child.Value == null || (shortenEmptyText && child.Value.Length == 0))))
                {
                    open.Push(new KeyValuePair<XmlEntry, int>(child, 0));
                }
            }

            yield return text.ToString();
        }

        private sealed class Output
        {
            private readonly TextWriter writer;
            private readonly bool escape;
            private readonly bool space;
            private bool afterTag;

            public Output(TextWriter writer, XmlStringOptions options)
            {
                this.writer = writer;
                escape = options.EscapeValues;
                space = options.Formatting == XmlOutputFormatting.SpaceBetweenElements;
            }

            /// <summary>Writes the start tag. Returns whether an end tag must follow.</summary>
            public bool Start(XmlEntry element, bool isEmpty)
            {
                Tag("<" + XmlConvert.VerifyName(element.Name));
                if (element.AttributesOrNull != null)
                {
                    foreach (KeyValuePair<string, string> attribute in element.AttributesOrNull)
                    {
                        writer.Write(" " + XmlConvert.VerifyName(attribute.Key) + "=\"");
                        writer.Write(escape ? Escape(attribute.Value, inAttribute: true) : attribute.Value);
                        writer.Write("\"");
                    }
                }

                writer.Write(isEmpty ? " />" : ">");
                if (!isEmpty)
                {
                    Text(element.Value);
                }

                return !isEmpty;
            }

            public void End(XmlEntry element)
            {
                Tag("</" + element.Name + ">");
            }

            public void Leaf(XmlEntry entry)
            {
                string value = entry.Value ?? string.Empty;
                switch (entry.Kind)
                {
                    case XmlEntryKind.Text:
                        Text(value);
                        break;
                    case XmlEntryKind.CData:
                        // "]]>" cannot occur inside a section, so split it over two.
                        Tag("<![CDATA[" + (escape ? value.Replace("]]>", "]]]]><![CDATA[>") : value) + "]]>");
                        break;
                    case XmlEntryKind.Comment:
                        if (value.Contains("--") || value.EndsWith("-", StringComparison.Ordinal))
                        {
                            throw new XmlException("A comment cannot contain '--' or end with '-'.");
                        }

                        Tag("<!--" + value + "-->");
                        break;
                    case XmlEntryKind.Declaration:
                    case XmlEntryKind.ProcessingInstruction:
                        if (value.Contains("?>"))
                        {
                            throw new XmlException("A processing instruction or xml declaration cannot contain '?>'.");
                        }

                        Tag("<?" + XmlConvert.VerifyName(entry.Name) + (value.Length > 0 ? " " + value : value) + "?>");
                        break;
                    case XmlEntryKind.DocumentType:
                        Tag("<!DOCTYPE " + XmlConvert.VerifyName(entry.Name) + (value.Length > 0 ? " " + value : value) + ">");
                        break;
                    case XmlEntryKind.EntityReference:
                        writer.Write("&" + XmlConvert.VerifyName(entry.Name) + ";");
                        afterTag = false;
                        break;
                    default:
                        throw new InvalidOperationException("Unexpected kind " + entry.Kind + ".");
                }
            }

            private void Tag(string markup)
            {
                if (space && afterTag)
                {
                    writer.Write(" ");
                }

                writer.Write(markup);
                afterTag = true;
            }

            private void Text(string value)
            {
                if (!string.IsNullOrEmpty(value))
                {
                    writer.Write(escape ? Escape(value, inAttribute: false) : value);
                    afterTag = false;
                }
            }
        }

        private static string Escape(string value, bool inAttribute)
        {
            if (string.IsNullOrEmpty(value))
            {
                return value;
            }

            var result = new StringBuilder(value.Length + 16);
            foreach (char c in value)
            {
                switch (c)
                {
                    case '&': result.Append("&amp;"); break;
                    case '<': result.Append("&lt;"); break;
                    case '>': result.Append("&gt;"); break;
                    case '\r': result.Append("&#xD;"); break; // a parser would turn it into \n
                    case '"' when inAttribute: result.Append("&quot;"); break;
                    case '\n' when inAttribute: result.Append("&#xA;"); break; // a parser would turn these into spaces
                    case '\t' when inAttribute: result.Append("&#x9;"); break;
                    default: result.Append(c); break;
                }
            }

            return result.ToString();
        }
    }
}
