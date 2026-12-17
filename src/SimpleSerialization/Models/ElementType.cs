namespace SimpleDataSerialization.Models
{
    /// <summary>
    /// What kind of node an <see cref="XmlElement"/> entry stands for. Decides how
    /// the entry is written back to xml.
    /// </summary>
    public enum ElementType
    {
        /// <summary>An element with no content, written as <c>&lt;name /&gt;</c>.</summary>
        Empty = 0,

        /// <summary>An element with text or child elements, written as <c>&lt;name&gt;…&lt;/name&gt;</c>.</summary>
        NotEmpty = 1,

        /// <summary>The xml declaration (<c>&lt;?xml …?&gt;</c>). Its <see cref="XmlElement.Value"/> holds the declaration's content.</summary>
        Document = 2,

        /// <summary>The document node itself. Used internally and never returned by <c>ToList</c>.</summary>
        Useless = 3,

        /// <summary>
        /// A comment. <see cref="XmlElement.Value"/> holds the comment text. Returned only
        /// with <see cref="XmlListOptions.IncludeNonElementNodes"/>.
        /// </summary>
        Comment = 4,

        /// <summary>
        /// A CDATA section. <see cref="XmlElement.Value"/> holds its content. Returned only
        /// with <see cref="XmlListOptions.IncludeNonElementNodes"/>.
        /// </summary>
        CData = 5,

        /// <summary>
        /// A processing instruction. <see cref="XmlElement.Name"/> is the target and
        /// <see cref="XmlElement.Value"/> the data. Returned only with
        /// <see cref="XmlListOptions.IncludeNonElementNodes"/>.
        /// </summary>
        ProcessingInstruction = 6,

        /// <summary>
        /// A DOCTYPE declaration. <see cref="XmlElement.Name"/> is the document type name and
        /// <see cref="XmlElement.Value"/> the rest (public and system id, internal subset).
        /// Returned only with <see cref="XmlListOptions.IncludeNonElementNodes"/>.
        /// </summary>
        DocumentType = 7,

        /// <summary>
        /// Text that sits next to child elements (mixed content), or whitespace.
        /// <see cref="XmlElement.Value"/> holds the text. Returned only with
        /// <see cref="XmlListOptions.IncludeMixedText"/>.
        /// </summary>
        Text = 8,
    }
}
