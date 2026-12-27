using System;
using System.Collections.Generic;
using System.Globalization;

namespace SimpleDataSerialization
{
    /// <summary>
    /// One entry of the flat list made by <c>ToList</c>: an element, or another kind of
    /// node such as a comment, with its text, attributes and parent.
    /// </summary>
    /// <remarks>
    /// <see cref="Parent"/> defines the tree, and the order of the list defines the order of
    /// siblings. So the list can be changed with the normal <see cref="List{T}"/> methods.
    /// </remarks>
    public sealed class XmlEntry
    {
        private string name;
        private IDictionary<string, string> attributes;
        private XmlEntry parent;

        /// <summary>Creates an element without content, written as <c>&lt;name /&gt;</c>.</summary>
        /// <param name="name">Element name, including any prefix (<c>p:item</c>).</param>
        public XmlEntry(string name)
            : this(XmlEntryKind.Element, name, null)
        {
        }

        /// <summary>Creates an element with text, written as <c>&lt;name&gt;value&lt;/name&gt;</c>.</summary>
        /// <param name="name">Element name, including any prefix (<c>p:item</c>).</param>
        /// <param name="value">Text content, not escaped.</param>
        public XmlEntry(string name, string value)
            : this(XmlEntryKind.Element, name, value)
        {
        }

        internal XmlEntry(XmlEntryKind kind, string name, string value)
        {
            Kind = kind;
            Name = name;
            Value = value;
        }

        /// <summary>Creates the xml declaration. It must be the first entry of the list.</summary>
        /// <param name="value">Its content, such as <c>version="1.0" encoding="utf-8"</c>.</param>
        /// <returns>The new entry.</returns>
        public static XmlEntry Declaration(string value) => new XmlEntry(XmlEntryKind.Declaration, "xml", value);

        /// <summary>Creates a text entry, for text next to child elements.</summary>
        /// <param name="value">The text, not escaped.</param>
        /// <returns>The new entry.</returns>
        public static XmlEntry Text(string value) => new XmlEntry(XmlEntryKind.Text, "#text", value);

        /// <summary>Creates a CDATA section.</summary>
        /// <param name="value">Its content.</param>
        /// <returns>The new entry.</returns>
        public static XmlEntry CData(string value) => new XmlEntry(XmlEntryKind.CData, "#cdata-section", value);

        /// <summary>Creates a comment.</summary>
        /// <param name="value">Its content, without <c>&lt;!--</c> and <c>--&gt;</c>.</param>
        /// <returns>The new entry.</returns>
        public static XmlEntry Comment(string value) => new XmlEntry(XmlEntryKind.Comment, "#comment", value);

        /// <summary>Creates a processing instruction, written as <c>&lt;?target data?&gt;</c>.</summary>
        /// <param name="target">The target.</param>
        /// <param name="data">The data, or <c>null</c>.</param>
        /// <returns>The new entry.</returns>
        public static XmlEntry ProcessingInstruction(string target, string data) => new XmlEntry(XmlEntryKind.ProcessingInstruction, target, data);

        /// <summary>What kind of node the entry stands for.</summary>
        public XmlEntryKind Kind { get; }

        /// <summary>
        /// Element name, including any prefix (<c>p:item</c>). Other kinds use <c>xml</c> for the
        /// declaration, <c>#text</c>, <c>#cdata-section</c>, <c>#comment</c>, or their own name.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is <c>null</c>.</exception>
        /// <exception cref="ArgumentException">The value is empty.</exception>
        public string Name
        {
            get => name;
            set
            {
                if (value == null)
                {
                    throw new ArgumentNullException(nameof(value));
                }

                if (value.Length == 0)
                {
                    throw new ArgumentException("The name must not be empty.", nameof(value));
                }

                name = value;
            }
        }

        /// <summary>
        /// Text content, not escaped. For an element: its text when it holds only text, an empty
        /// string for <c>&lt;a&gt;&lt;/a&gt;</c>, and <c>null</c> for <c>&lt;a /&gt;</c> or when it
        /// has child entries. If an element has both, the value is written before the children.
        /// </summary>
        public string Value { get; set; }

        /// <summary>Attributes, name → value. Never <c>null</c>; setting <c>null</c> removes all attributes.</summary>
        public IDictionary<string, string> Attributes
        {
            get => attributes ?? (attributes = new Dictionary<string, string>());
            set => attributes = value;
        }

        /// <summary>
        /// The parent element, or <c>null</c> at the top level. Set it to move the entry, with its
        /// descendants, to another parent. An entry is written only if its parent is in the list too.
        /// </summary>
        /// <exception cref="ArgumentException">The value is not an element.</exception>
        /// <exception cref="InvalidOperationException">The value is this entry or one of its descendants.</exception>
        public XmlEntry Parent
        {
            get => parent;
            set
            {
                if (value != null && value.Kind != XmlEntryKind.Element)
                {
                    throw new ArgumentException("An entry of kind " + value.Kind + " cannot have children.", nameof(value));
                }

                for (XmlEntry ancestor = value; ancestor != null; ancestor = ancestor.parent)
                {
                    if (ReferenceEquals(ancestor, this))
                    {
                        throw new InvalidOperationException("An entry cannot be moved into itself or one of its descendants.");
                    }
                }

                parent = value;
            }
        }

        /// <summary>Number of ancestors, following <see cref="Parent"/>: 0 at the top level.</summary>
        public int Depth
        {
            get
            {
                int depth = 0;
                for (XmlEntry ancestor = parent; ancestor != null; ancestor = ancestor.parent)
                {
                    depth++;
                }

                return depth;
            }
        }

        /// <summary>
        /// Where the element was in the xml it was read from, for example <c>/books/book[2]/title</c>.
        /// A <c>[n]</c> index is added only when siblings share the name. <c>null</c> for other kinds
        /// and for new entries. Not updated by edits.
        /// </summary>
        public string Path => Position?.ToString();

        /// <summary>Sets one attribute, adding it if needed.</summary>
        /// <param name="name">Attribute name, including any prefix.</param>
        /// <param name="value">Attribute value, not escaped.</param>
        /// <returns>This entry, so that calls can be chained.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> is <c>null</c>.</exception>
        public XmlEntry SetAttribute(string name, string value)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }

            Attributes[name] = value;
            return this;
        }

        /// <summary>
        /// Sets one attribute to a typed value, written the xml way. See <see cref="GetValue{T}()"/> for the types.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="name">Attribute name, including any prefix.</param>
        /// <param name="value">Attribute value.</param>
        /// <returns>This entry, so that calls can be chained.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> is <c>null</c>.</exception>
        /// <exception cref="NotSupportedException">The type is not supported.</exception>
        public XmlEntry SetAttribute<T>(string name, T value) => SetAttribute(name, XmlValue.Format(value));

        /// <summary>Reads one attribute as a typed value. See <see cref="GetValue{T}()"/> for the types.</summary>
        /// <typeparam name="T">The type to read.</typeparam>
        /// <param name="name">Attribute name, including any prefix.</param>
        /// <returns>The value; <c>null</c> if the attribute is missing and the type allows it.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> is <c>null</c>.</exception>
        /// <exception cref="InvalidOperationException">The attribute is missing and the type cannot be <c>null</c>.</exception>
        /// <exception cref="FormatException">The text is not a valid <typeparamref name="T"/>.</exception>
        /// <exception cref="NotSupportedException">The type is not supported.</exception>
        public T GetAttribute<T>(string name) => XmlValue.Parse<T>(AttributeText(name), AttributeSource(name));

        /// <summary>Reads one attribute as a typed value in the .NET formats. See <see cref="GetValue{T}(IFormatProvider)"/>.</summary>
        /// <typeparam name="T">The type to read.</typeparam>
        /// <param name="name">Attribute name, including any prefix.</param>
        /// <param name="provider">The culture the text is written in.</param>
        /// <returns>The value; <c>null</c> if the attribute is missing and the type allows it.</returns>
        /// <exception cref="ArgumentNullException">An argument is <c>null</c>.</exception>
        /// <exception cref="InvalidOperationException">The attribute is missing and the type cannot be <c>null</c>.</exception>
        /// <exception cref="FormatException">The text is not a valid <typeparamref name="T"/>.</exception>
        /// <exception cref="NotSupportedException">The type is not supported.</exception>
        public T GetAttribute<T>(string name, IFormatProvider provider) =>
            XmlValue.Parse<T>(AttributeText(name), AttributeSource(name), provider ?? throw new ArgumentNullException(nameof(provider)));

        /// <summary>Reads one attribute with your own function. See <see cref="GetValue{T}(Func{string, T})"/>.</summary>
        /// <typeparam name="T">The type to read.</typeparam>
        /// <param name="name">Attribute name, including any prefix.</param>
        /// <param name="parse">Turns the text into the value.</param>
        /// <returns>The value; <c>null</c> if the attribute is missing and the type allows it.</returns>
        /// <exception cref="ArgumentNullException">An argument is <c>null</c>.</exception>
        /// <exception cref="InvalidOperationException">The attribute is missing and the type cannot be <c>null</c>.</exception>
        /// <exception cref="FormatException"><paramref name="parse"/> did not accept the text.</exception>
        public T GetAttribute<T>(string name, Func<string, T> parse) =>
            XmlValue.Parse(AttributeText(name), AttributeSource(name), parse ?? throw new ArgumentNullException(nameof(parse)));

        /// <summary>Reads <see cref="Value"/> as a typed value, independent of the current culture.</summary>
        /// <remarks>
        /// Supported are the built-in number types, <see cref="bool"/> (<c>true</c>, <c>false</c>, <c>1</c>, <c>0</c>),
        /// <see cref="DateTime"/> and <see cref="DateTimeOffset"/> (<c>2024-05-31T10:00:00Z</c>), <see cref="TimeSpan"/>
        /// (<c>PT1H30M</c>), <see cref="Guid"/>, <see cref="char"/>, <see cref="string"/>, enums by name, and
        /// nullable versions of these.
        /// </remarks>
        /// <typeparam name="T">The type to read.</typeparam>
        /// <returns>The value; <c>null</c> if there is none and the type allows it.</returns>
        /// <exception cref="InvalidOperationException">There is no value and the type cannot be <c>null</c>.</exception>
        /// <exception cref="FormatException">The text is not a valid <typeparamref name="T"/>.</exception>
        /// <exception cref="NotSupportedException">The type is not supported.</exception>
        public T GetValue<T>() => XmlValue.Parse<T>(Value, ValueSource);

        /// <summary>
        /// Reads <see cref="Value"/> in the formats that the <c>Parse</c> methods of .NET accept for a culture,
        /// such as <c>True</c>, <c>1.234,50</c> or <c>31/05/2024</c>.
        /// </summary>
        /// <remarks>
        /// Supports the same types as <see cref="GetValue{T}()"/>. Enum names may differ in case. Pass the culture
        /// the text is written in: <c>1,5</c> is one and a half in German, but fifteen in the invariant culture.
        /// </remarks>
        /// <typeparam name="T">The type to read.</typeparam>
        /// <param name="provider">The culture the text is written in.</param>
        /// <returns>The value; <c>null</c> if there is none and the type allows it.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="provider"/> is <c>null</c>.</exception>
        /// <exception cref="InvalidOperationException">There is no value and the type cannot be <c>null</c>.</exception>
        /// <exception cref="FormatException">The text is not a valid <typeparamref name="T"/>.</exception>
        /// <exception cref="NotSupportedException">The type is not supported.</exception>
        public T GetValue<T>(IFormatProvider provider) =>
            XmlValue.Parse<T>(Value, ValueSource, provider ?? throw new ArgumentNullException(nameof(provider)));

        /// <summary>Reads <see cref="Value"/> with your own function, for any type or format.</summary>
        /// <typeparam name="T">The type to read.</typeparam>
        /// <param name="parse">Turns the text into the value. Not called if there is no value.</param>
        /// <returns>The value; <c>null</c> if there is none and the type allows it.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="parse"/> is <c>null</c>.</exception>
        /// <exception cref="InvalidOperationException">There is no value and the type cannot be <c>null</c>.</exception>
        /// <exception cref="FormatException"><paramref name="parse"/> did not accept the text.</exception>
        public T GetValue<T>(Func<string, T> parse) =>
            XmlValue.Parse(Value, ValueSource, parse ?? throw new ArgumentNullException(nameof(parse)));

        /// <summary>Sets <see cref="Value"/> to a typed value, written the xml way. See <see cref="GetValue{T}()"/> for the types.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The value.</param>
        /// <returns>This entry, so that calls can be chained.</returns>
        /// <exception cref="NotSupportedException">The type is not supported.</exception>
        public XmlEntry SetValue<T>(T value)
        {
            Value = XmlValue.Format(value);
            return this;
        }

        /// <summary>Sets <see cref="Value"/> to a value in a .NET format, such as <c>dd/MM/yyyy</c> or <c>N2</c>.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The value.</param>
        /// <param name="format">A .NET format string, or <c>null</c> for the default format.</param>
        /// <param name="provider">The culture, or <c>null</c> for the invariant culture.</param>
        /// <returns>This entry, so that calls can be chained.</returns>
        public XmlEntry SetValue<T>(T value, string format, IFormatProvider provider = null)
            where T : IFormattable
        {
            Value = value?.ToString(format, provider ?? CultureInfo.InvariantCulture);
            return this;
        }

        /// <summary>Sets one attribute to a value in a .NET format, such as <c>dd/MM/yyyy</c> or <c>N2</c>.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="name">Attribute name, including any prefix.</param>
        /// <param name="value">The value.</param>
        /// <param name="format">A .NET format string, or <c>null</c> for the default format.</param>
        /// <param name="provider">The culture, or <c>null</c> for the invariant culture.</param>
        /// <returns>This entry, so that calls can be chained.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> is <c>null</c>.</exception>
        public XmlEntry SetAttribute<T>(string name, T value, string format, IFormatProvider provider = null)
            where T : IFormattable
        {
            return SetAttribute(name, value?.ToString(format, provider ?? CultureInfo.InvariantCulture));
        }

        private string ValueSource => "value in '" + Name + "'";

        private string AttributeSource(string attribute) => "attribute '" + attribute + "' on '" + Name + "'";

        private string AttributeText(string attribute)
        {
            if (attribute == null)
            {
                throw new ArgumentNullException("name");
            }

            string text = null;
            attributes?.TryGetValue(attribute, out text);
            return text;
        }

        /// <summary>The attributes without creating the dictionary; may be <c>null</c>.</summary>
        internal IDictionary<string, string> AttributesOrNull => attributes;

        internal XmlEntryPosition Position { get; set; }

        /// <summary>Sets the parent without the checks, which cost time on deep documents.</summary>
        internal void SetParentUnchecked(XmlEntry value) => parent = value;
    }

    /// <summary>
    /// Where an element was read. Linked to its parent's position: storing every path in full
    /// would cost O(depth²) memory.
    /// </summary>
    internal sealed class XmlEntryPosition
    {
        private readonly XmlEntryPosition parent;
        private readonly string segment; // starts with "/"

        public XmlEntryPosition(XmlEntryPosition parent, string segment)
        {
            this.parent = parent;
            this.segment = segment;
        }

        public override string ToString()
        {
            var segments = new List<string>();
            for (XmlEntryPosition current = this; current != null; current = current.parent)
            {
                segments.Add(current.segment);
            }

            segments.Reverse();
            return string.Concat(segments);
        }
    }
}
