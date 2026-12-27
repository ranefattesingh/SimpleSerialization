namespace SimpleDataSerialization
{
    /// <summary>Options for reading xml into a list. By default everything is kept.</summary>
    public sealed class XmlListOptions
    {
        /// <summary>
        /// Whether comments, CDATA sections, processing instructions, the DOCTYPE and entity
        /// references get their own entries. With <c>false</c> they are left out, CDATA is read
        /// as normal text and entity references are replaced by their content.
        /// Default: <c>true</c>.
        /// </summary>
        public bool IncludeNonElementNodes { get; set; } = true;

        /// <summary>
        /// Whether text next to child elements gets its own entries. With <c>false</c> that text
        /// is left out. Text in elements without child elements is always kept.
        /// Default: <c>true</c>.
        /// </summary>
        public bool IncludeMixedText { get; set; } = true;
    }

    /// <summary>Options for writing a list as xml.</summary>
    public sealed class XmlStringOptions
    {
        /// <summary>
        /// Whether special characters in values are encoded, so that any text can be written.
        /// Set to <c>false</c> if the values already contain encoded text or markup.
        /// Default: <c>true</c>.
        /// </summary>
        public bool EscapeValues { get; set; } = true;

        /// <summary>The layout of the text. Default: <see cref="XmlOutputFormatting.None"/>.</summary>
        public XmlOutputFormatting Formatting { get; set; } = XmlOutputFormatting.None;

        /// <summary>
        /// Whether to check that the result is well-formed, and throw
        /// <see cref="System.Xml.XmlException"/> if not. <c>WriteTo</c> then goes over the entries
        /// twice, so that nothing is written if the check fails. Default: <c>true</c>.
        /// </summary>
        public bool Validate { get; set; } = true;
    }

    /// <summary>The layout of written xml.</summary>
    public enum XmlOutputFormatting
    {
        /// <summary>One line with a space between adjacent tags: the layout of version 1.x.</summary>
        SpaceBetweenElements = 0,

        /// <summary>Nothing is added, so the content comes back exactly.</summary>
        None = 1,

        /// <summary>One element per line, indented by two spaces. Mixed content is kept on one line.</summary>
        Indented = 2,
    }
}
