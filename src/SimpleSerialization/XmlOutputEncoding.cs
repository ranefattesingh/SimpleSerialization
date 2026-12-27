using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;

namespace SimpleDataSerialization
{
    /// <summary>Finds the encoding for writing entries to a stream.</summary>
    internal static class XmlOutputEncoding
    {
        private static readonly Regex Declared = new Regex("\\bencoding\\s*=\\s*[\"']([^\"']*)[\"']", RegexOptions.CultureInvariant);

        /// <summary>
        /// The encoding named by the xml declaration, or UTF-8. Characters that it lacks are written
        /// as character references, so nothing is lost.
        /// </summary>
        /// <exception cref="XmlException">The encoding is unknown, or lacks a character where a reference is not possible.</exception>
        public static Encoding For(List<XmlEntry> entries)
        {
            XmlEntry declaration = entries.Find(e => e != null && e.Kind == XmlEntryKind.Declaration && e.Parent == null);
            Match match = Declared.Match(declaration?.Value ?? string.Empty);
            string name = match.Success ? match.Groups[1].Value : "utf-8";
            if (name.Equals("utf-8", StringComparison.OrdinalIgnoreCase))
            {
                return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
            }

            Encoding strict;
            try
            {
                strict = Encoding.GetEncoding(name, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
            }
            catch (ArgumentException e)
            {
                throw new XmlException("The xml declaration names the encoding '" + name + "', which is not available. On .NET Core and .NET 5+, more encodings can be added with Encoding.RegisterProvider(CodePagesEncodingProvider.Instance).", e);
            }

            foreach (string text in entries.Where(e => e != null).SelectMany(WithoutReferences))
            {
                try
                {
                    strict.GetByteCount(text);
                }
                catch (EncoderFallbackException e)
                {
                    throw new XmlException("The encoding '" + name + "' cannot represent all characters of '" + text + "'. Only text and attribute values can hold such characters.", e);
                }
            }

            return Encoding.GetEncoding(name, new ReferenceFallback(), DecoderFallback.ExceptionFallback);
        }

        /// <summary>The parts of an entry where a character reference would not be understood.</summary>
        private static IEnumerable<string> WithoutReferences(XmlEntry entry)
        {
            yield return entry.Name;
            if (entry.AttributesOrNull != null)
            {
                foreach (string name in entry.AttributesOrNull.Keys)
                {
                    yield return name;
                }
            }

            if (entry.Kind != XmlEntryKind.Element && entry.Kind != XmlEntryKind.Text && entry.Value != null)
            {
                yield return entry.Value;
            }
        }

        private sealed class ReferenceFallback : EncoderFallback
        {
            public override int MaxCharCount => "&#x10FFFF;".Length;

            public override EncoderFallbackBuffer CreateFallbackBuffer() => new Buffer();

            private sealed class Buffer : EncoderFallbackBuffer
            {
                private string reference = string.Empty;
                private int position;

                public override int Remaining => reference.Length - position;

                public override bool Fallback(char charUnknown, int index) => Set(charUnknown);

                public override bool Fallback(char charUnknownHigh, char charUnknownLow, int index) =>
                    Set(char.ConvertToUtf32(charUnknownHigh, charUnknownLow));

                public override char GetNextChar() => position < reference.Length ? reference[position++] : '\0';

                public override bool MovePrevious()
                {
                    if (position == 0)
                    {
                        return false;
                    }

                    position--;
                    return true;
                }

                public override void Reset()
                {
                    reference = string.Empty;
                    position = 0;
                }

                private bool Set(int codePoint)
                {
                    reference = "&#x" + codePoint.ToString("X", CultureInfo.InvariantCulture) + ";";
                    position = 0;
                    return true;
                }
            }
        }
    }
}
