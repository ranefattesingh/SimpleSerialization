namespace SimpleDataSerialization
{
    /// <summary>What kind of xml node an <see cref="XmlEntry"/> stands for.</summary>
    public enum XmlEntryKind
    {
        /// <summary>An element. The only kind that can have attributes and children.</summary>
        Element = 0,

        /// <summary>The xml declaration. <c>Value</c> is its content, such as <c>version="1.0"</c>.</summary>
        Declaration = 1,

        /// <summary>Text next to other nodes. Text that is an element's only content is its <c>Value</c> instead.</summary>
        Text = 2,

        /// <summary>A CDATA section.</summary>
        CData = 3,

        /// <summary>A comment.</summary>
        Comment = 4,

        /// <summary>A processing instruction. <c>Name</c> is its target, <c>Value</c> its data.</summary>
        ProcessingInstruction = 5,

        /// <summary>The DOCTYPE. <c>Name</c> is the root element's name, <c>Value</c> everything after it.</summary>
        DocumentType = 6,

        /// <summary>A reference to an entity declared in the DOCTYPE. <c>Name</c> is the entity's name.</summary>
        EntityReference = 7,
    }
}
