namespace SimpleDataSerialization
{
    /// <summary>
    /// Options for the <c>ToList</c> and <c>Parse</c> overloads that take them. A new
    /// instance gives the same list as <c>ToList()</c> without options.
    /// </summary>
    public sealed class XmlListOptions
    {
        /// <summary>
        /// List comments, CDATA sections, processing instructions and the DOCTYPE as entries
        /// with their content in <c>Value</c> and a matching <see cref="Models.ElementType"/>,
        /// so they are written back. Default <c>false</c>: they are listed as in 1.0.4,
        /// without content.
        /// </summary>
        public bool IncludeNonElementNodes { get; set; }

        /// <summary>
        /// Keep text that sits next to child elements (<c>&lt;p&gt;Hello &lt;b&gt;World&lt;/b&gt;!&lt;/p&gt;</c>),
        /// and whitespace nodes, as <see cref="Models.ElementType.Text"/> entries, so they are written
        /// back. Default <c>false</c>: such text is dropped, as in 1.0.4.
        /// </summary>
        public bool IncludeMixedText { get; set; }
    }

    /// <summary>
    /// Options for the <c>ToXmlString</c>, <c>ToXmlDocument</c>, <c>ToXDocument</c> and
    /// <c>WriteTo</c> overloads that take them. A new instance writes exactly the same
    /// text as <c>ToXmlString()</c> without options.
    /// </summary>
    public sealed class XmlStringOptions
    {
        /// <summary>
        /// Encode <c>&amp;</c>, <c>&lt;</c>, <c>&gt;</c> and <c>"</c> (and line breaks in attributes)
        /// in values and attribute values. Use it when values hold plain text, as they do after
        /// <c>ToList</c>. Default <c>false</c>: values are written as they are, as in 1.0.4.
        /// </summary>
        public bool EscapeValues { get; set; }

        /// <summary>How the output is laid out. Default <see cref="XmlOutputFormatting.SpaceBetweenElements"/> (1.0.4 style).</summary>
        public XmlOutputFormatting Formatting { get; set; } = XmlOutputFormatting.SpaceBetweenElements;

        /// <summary>
        /// Write the <c>Value</c> of an <see cref="Models.ElementType.Empty"/> entry, as
        /// <c>&lt;a&gt;value&lt;/a&gt;</c>. Default <c>false</c>: such a value is dropped and
        /// <c>&lt;a /&gt;</c> is written, as in 1.0.4.
        /// </summary>
        public bool WriteValueOfEmptyElements { get; set; }

        /// <summary>
        /// Check that the result is well-formed xml and throw <see cref="System.Xml.XmlException"/>
        /// if not. Default <c>true</c>. <c>ToXmlDocument</c> and <c>ToXDocument</c> always parse
        /// the result. <c>WriteTo</c> streams the output only when this is <c>false</c>.
        /// </summary>
        public bool Validate { get; set; } = true;
    }

    /// <summary>Layout of the xml written by the overloads that take <see cref="XmlStringOptions"/>.</summary>
    public enum XmlOutputFormatting
    {
        /// <summary>
        /// One line with a space between adjacent tags: <c>&lt;a&gt; &lt;b /&gt; &lt;/a&gt;</c>. The 1.0.4 style.
        /// Like 1.0.4, it puts a space between every <c>&gt;</c> directly followed by <c>&lt;</c>, also
        /// inside values that are not escaped.
        /// </summary>
        SpaceBetweenElements = 0,

        /// <summary>One line, nothing added: <c>&lt;a&gt;&lt;b /&gt;&lt;/a&gt;</c>.</summary>
        None = 1,

        /// <summary>One element per line, indented by two spaces. Needs well-formed output.</summary>
        Indented = 2,
    }
}
