# API reference — SimpleDataSerialization 1.1.0

Assembly: `SimpleDataSerialization.dll` (`AssemblyVersion` 1.0.0.0, the same in every 1.x release)
· Targets: `net45`, `netstandard2.0` · Dependencies: none (only `System.Xml` and `System.Xml.Linq`)

Members marked **1.1** are new in 1.1.0. Everything else exists since 1.0.x and
keeps its 1.0.4 behaviour, except where noted under *Changed in 1.1*.

| Namespace | Types |
|---|---|
| `SimpleDataSerialization` | [`SerializationExtensions`](#serializationextensions), [`XmlListOptions`](#xmllistoptions) **1.1**, [`XmlStringOptions`](#xmlstringoptions) **1.1**, [`XmlOutputFormatting`](#xmloutputformatting) **1.1** |
| `SimpleDataSerialization.Models` | [`XmlElement`](#xmlelement), [`ElementType`](#elementtype) |

---

## SerializationExtensions

```csharp
public static class SerializationExtensions
```

| Group | Members |
|---|---|
| Read | [`ToList(XmlDocument)`](#tolistxmldocument), [`ToList(XmlNode[, XmlListOptions])`](#tolistxmlnode-xmllistoptions) **1.1**, [`ToList(XDocument[, XmlListOptions])`](#tolistxdocument-xmllistoptions) **1.1**, [`Parse(string[, XmlListOptions])`](#parsestring-xmllistoptions) **1.1** |
| Write | [`ToXmlString(List)`](#toxmlstringlist), [`ToXmlDocument(List)`](#toxmldocumentlist), [`ToXmlString` / `ToXmlDocument` with options](#toxmlstring--toxmldocument-with-options) **1.1**, [`ToXDocument`](#toxdocument) **1.1**, [`WriteTo`](#writeto) **1.1** |
| Edit | [`AppendChild`](#appendchild), [`InsertSibling`](#insertsibling), [`RemoveSubtree`](#removesubtree), [`GetChildren` / `GetSubtree`](#getchildren--getsubtree), [`Clone`](#clone), [`SetAttribute`](#setattribute), all **1.1** |

The methods that exist since 1.0.x keep their 1.0.4 exceptions, including
`NullReferenceException` for `null` arguments. The methods new in 1.1 throw
`ArgumentNullException` and `ArgumentException` instead.

### ToList(XmlDocument)

```csharp
public static List<XmlElement> ToList(this XmlDocument xmlDocument)
```

Flattens the document into a list of entries in document order (depth first, a
parent before its children).

**Returns:** a new list. Contains one entry for the xml declaration (if any), one
for every element, and one for every comment, CDATA section, processing
instruction, document type or whitespace node. Text nodes are not entries: they
become the `Value` of their element when they are its only child.

| Exception | When |
|---|---|
| `NullReferenceException` | `xmlDocument` is `null`. |

**Notes**

- An element's `Value` is the decoded text (`&amp;` → `&`).
- `Attributes` is `null` for nodes without attributes.
- The `#document` node itself is not included. The document is not changed.
- *Changed in 1.1:* works at any depth (1.0.4 crashed the process with a stack
  overflow beyond about 5,000 levels), and uses O(n) memory instead of
  O(n × depth). Also sets the new `Depth` and `Path` properties. The entries are
  otherwise the same.

### ToList(XmlNode[, XmlListOptions])

```csharp
public static List<XmlElement> ToList(this XmlNode node)                          // 1.1
public static List<XmlElement> ToList(this XmlNode node, XmlListOptions options)  // 1.1
```

Flattens an `XmlDocument`, or a `System.Xml.XmlElement` and its descendants. For a
document the result equals `ToList(XmlDocument)`; calls on a variable typed
`XmlDocument` still bind to that overload. For an element, the first entry is that
element; its `Parent` is the name of its real parent and its `Path` and `Depth` are
its position in the whole document.

`doc.ToList(options)` with an `XmlDocument` uses this overload.

| Exception | When |
|---|---|
| `ArgumentNullException` | `node` or `options` is `null`. |
| `ArgumentException` | `node` is not a document or an element. |

### ToList(XDocument[, XmlListOptions])

```csharp
public static List<XmlElement> ToList(this XDocument document)                          // 1.1
public static List<XmlElement> ToList(this XDocument document, XmlListOptions options)  // 1.1
```

Flattens a LINQ to XML document. Same result as loading its text (declaration
included) with `XmlDocument.LoadXml` and calling `ToList`.

### Parse(string[, XmlListOptions])

```csharp
public static List<XmlElement> Parse(string xml)                          // 1.1
public static List<XmlElement> Parse(string xml, XmlListOptions options)  // 1.1
```

A static helper, not an extension method: `SerializationExtensions.Parse(xml)`.
Same as `XmlDocument.LoadXml(xml)` followed by `ToList()`. Throws
`ArgumentNullException` for `null` and `XmlException` for malformed xml.

### ToXmlString(List)

```csharp
public static string ToXmlString(this List<XmlElement> xmlElements)
```

Rebuilds xml text from a list produced by `ToList` (or built by hand, see the
[guide](guide.md#building-a-list-by-hand)).

**Returns:** the xml as a single line. Adjacent tags are separated by one space
(`> <`). An entry named `xml` of type `Document` with a non-blank `Value` is
written as `<?xml {Value}?>`.

| Exception | When |
|---|---|
| `XmlException` | The text produced is not well-formed xml: for example a value contains `&` or `<`, an attribute value contains `"`, the list holds a 1.0.4-style comment or CDATA entry, entries were added or removed without the editing helpers, or the list is empty ("Root element is missing"). |
| `NullReferenceException` | `xmlElements` is `null`, or an entry is `null`. |

**Notes**

- Values and attribute values are written **without escaping**. For escaping use
  the [options overload](#toxmlstring--toxmldocument-with-options).
- `Parent` is ignored. The structure comes from the list order and `NoOfChildren`.
- The result is parsed once with `XmlDocument.LoadXml` to check it is well formed.
- *Changed in 1.1:* the list is no longer changed, so it can be written any number
  of times and from several threads at once. 1.0.4 threw "multiple root elements"
  on the second call. The first call's result is the same as in 1.0.4.

### ToXmlDocument(List)

```csharp
public static XmlDocument ToXmlDocument(this List<XmlElement> elements)
```

Builds the same text as `ToXmlString` and loads it into a new `XmlDocument`
(`PreserveWhitespace = false`, so the spaces between tags are not kept).
Exceptions as for `ToXmlString`. *Changed in 1.1:* the text is parsed once instead
of twice.

### ToXmlString / ToXmlDocument with options

```csharp
public static string ToXmlString(this IEnumerable<XmlElement> xmlElements, XmlStringOptions options)  // 1.1
public static XmlDocument ToXmlDocument(this IEnumerable<XmlElement> elements, XmlStringOptions options)  // 1.1
```

Write with [`XmlStringOptions`](#xmlstringoptions). They accept any
`IEnumerable<XmlElement>`, such as an array. `new XmlStringOptions()` gives exactly
the same text as the overloads without options. `options` is required, so
`list.ToXmlString()` keeps binding to the 1.0.4 method.

| Exception | When |
|---|---|
| `ArgumentNullException` | An argument is `null`. |
| `ArgumentException` | The sequence contains `null`. |
| `XmlException` | The result is not well-formed. `ToXmlString` checks only when `Validate` is `true` or the formatting is `Indented`; `ToXmlDocument` always parses. |

### ToXDocument

```csharp
public static XDocument ToXDocument(this IEnumerable<XmlElement> elements)                           // 1.1
public static XDocument ToXDocument(this IEnumerable<XmlElement> elements, XmlStringOptions options)  // 1.1
```

Writes into a new LINQ to XML document (whitespace between elements is not kept).
Without options, the defaults apply (no escaping).

### WriteTo

```csharp
public static void WriteTo(this IEnumerable<XmlElement> xmlElements, TextWriter writer, XmlStringOptions options)  // 1.1
public static void WriteTo(this IEnumerable<XmlElement> xmlElements, Stream stream, XmlStringOptions options)      // 1.1
```

Writes the xml to a writer or stream (UTF-8 without a byte order mark). The writer
or stream is flushed, not closed.

- With `Validate = false` and a formatting other than `Indented`, the output is
  **streamed**: the whole text is never held in memory. Malformed output is not
  detected.
- Otherwise the text is built and checked first, and nothing is written if it is
  not well-formed.

### AppendChild

```csharp
public static int AppendChild(this List<XmlElement> list, int parentIndex, XmlElement child)  // 1.1
```

Inserts `child` as the **last child** of the entry at `parentIndex` (after the
parent's existing descendants), adds one to the parent's `NoOfChildren`, and turns an
`Empty` parent into `NotEmpty`. Sets `child.Parent` and `child.Depth`. Returns the
index of the new entry.

`child` must be a new entry without children of its own. To add a subtree, append
its root and then append the children to it.

| Exception | When |
|---|---|
| `ArgumentNullException` | `list` or `child` is `null`. |
| `ArgumentOutOfRangeException` | `parentIndex` is not an index of the list. |
| `ArgumentException` | `child` is already in the list, or has `NoOfChildren` > 0. |
| `InvalidOperationException` | The parent cannot have children (declaration, comment, text, …), or the list's child counts do not match its entries. |

### InsertSibling

```csharp
public static int InsertSibling(this List<XmlElement> list, int index, XmlElement element)  // 1.1
```

Inserts `element` just **before** the entry at `index`, under the same parent, and
adds one to the parent's `NoOfChildren`. At the top level (before the root element)
no count changes, which is how to add a top-level comment or processing
instruction. Returns `index`. Exceptions as for `AppendChild`.

### RemoveSubtree

```csharp
public static int RemoveSubtree(this List<XmlElement> list, int index)  // 1.1
```

Removes the entry at `index` and all its descendants, and subtracts one from the
parent's `NoOfChildren`. Returns the number of entries removed.

### GetChildren / GetSubtree

```csharp
public static List<XmlElement> GetChildren(this List<XmlElement> list, int index)  // 1.1
public static List<XmlElement> GetSubtree(this List<XmlElement> list, int index)   // 1.1
```

`GetChildren` returns the direct children of the entry at `index`; `GetSubtree` the
entry followed by all its descendants. Both return new lists holding the **same**
entry instances.

All five structure helpers work out the tree from `NoOfChildren` exactly as the
writer does, and throw `InvalidOperationException` when the counts do not match
the entries (for example after a plain `List<T>.RemoveAt`).

### Clone

```csharp
public static List<XmlElement> Clone(this List<XmlElement> list)  // 1.1
```

A deep copy: new `XmlElement` instances with copied attribute dictionaries, the same
counts, types, `Depth` and `Path`. Subclasses of `XmlElement` are copied as
`XmlElement`.

### SetAttribute

```csharp
public static XmlElement SetAttribute(this XmlElement element, string name, string value)  // 1.1
```

Sets an attribute, creating `Attributes` first when it is `null`. Returns `element`,
so calls can be chained: `new XmlElement("book").SetAttribute("id", "3")`.

---

## XmlListOptions

```csharp
public sealed class XmlListOptions  // 1.1
```

| Property | Default | Effect |
|---|---|---|
| `IncludeNonElementNodes` | `false` | Comments, CDATA sections, processing instructions and the DOCTYPE become entries of type `Comment`, `CData`, `ProcessingInstruction` and `DocumentType` with their content in `Value`, and are written back. Without it they are listed as in 1.0.4, with no content. |
| `IncludeMixedText` | `false` | Text next to child elements, and whitespace nodes, become `Text` entries (named `#text`, `#whitespace` or `#significant-whitespace`) and are written back. An element whose only child is text still gets it as its `Value`. |

With both set, and writing with `EscapeValues = true` and `Formatting = None`,
documents with mixed content, comments, CDATA, processing instructions, DOCTYPE and
preserved whitespace are written back as they were read.

## XmlStringOptions

```csharp
public sealed class XmlStringOptions  // 1.1
```

| Property | Default | Effect |
|---|---|---|
| `EscapeValues` | `false` | Encode `&`, `<`, `>` (and `"`, tab and line breaks in attributes) in values, attribute values and text entries. Comments, CDATA, processing instructions and the declaration are not changed. |
| `Formatting` | `SpaceBetweenElements` | See [`XmlOutputFormatting`](#xmloutputformatting). |
| `WriteValueOfEmptyElements` | `false` | Write the `Value` of an `Empty` entry as `<a>value</a>` instead of dropping it. |
| `Validate` | `true` | Parse the result and throw `XmlException` if it is not well-formed. |

Recommended for a faithful round trip of plain-text values:

```csharp
var options = new XmlStringOptions
{
    EscapeValues = true,
    Formatting = XmlOutputFormatting.None,
    WriteValueOfEmptyElements = true,
};
```

## XmlOutputFormatting

```csharp
public enum XmlOutputFormatting  // 1.1
```

| Member | Value | Output |
|---|---|---|
| `SpaceBetweenElements` | 0 | One line, one space between adjacent tags: `<a> <b /> </a>`. The 1.0.4 style. Like 1.0.4, the space goes between every `>` that is directly followed by `<`, also inside values that are not escaped. |
| `None` | 1 | One line, nothing added: `<a><b /></a>`. |
| `Indented` | 2 | One element per line, two-space indent, `\n` line breaks. Elements with mixed content are kept on one line. Needs well-formed output. |

---

## XmlElement

```csharp
namespace SimpleDataSerialization.Models
public class XmlElement
```

One entry of the flattened list.

> Not to be confused with `System.Xml.XmlElement`. Use an alias:
> `using XmlElement = SimpleDataSerialization.Models.XmlElement;`

### Constructors

```csharp
public XmlElement(string name, string value, IDictionary<string, string> attributes,
                  string parent, int noOfChildren, ElementType elementType)
public XmlElement(string name)                // 1.1: Empty element, written as <name />
public XmlElement(string name, string value)  // 1.1: NotEmpty element, written as <name>value</name>
```

| Parameter | Description |
|---|---|
| `name` | Element name, with prefix if any. `"xml"` for the declaration. |
| `value` | Text content, or `null`. For the declaration: its contents, e.g. `version="1.0"`. |
| `attributes` | Attributes, or `null`. |
| `parent` | Name of the parent; `"#document"` for top-level entries. Informational only. |
| `noOfChildren` | Number of **direct** child entries that follow this one in the list. |
| `elementType` | See [`ElementType`](#elementtype). |

The short constructors are meant for `AppendChild` and `InsertSibling`, which set
`Parent` and keep the counts right.

### Properties

| Property | Type | Description |
|---|---|---|
| `Name` | `string` | Element name. Used for both the opening and the closing tag. |
| `Value` | `string` | Text written before the closing tag, after any children. Dropped for `Empty` elements unless `WriteValueOfEmptyElements` is set. |
| `Attributes` | `IDictionary<string, string>` | Attributes, written in enumeration order as `name="value"`. `null` when there are none. |
| `Parent` | `string` | Name of the parent node when the list was created. Changing it has no effect on the output. |
| `NoOfChildren` | `int` | **1.1, read-only** (was internal). Number of direct child entries that follow. Kept right by the editing helpers. |
| `ElementType` | `ElementType` | **1.1, read-only** (was internal). How the entry is written. |
| `Depth` | `int` | **1.1, read-only.** Number of element ancestors when the list was made: 0 for the root and the declaration. |
| `Path` | `string` | **1.1, read-only.** Position when the list was made, such as `/books/book[2]/title`. `[n]` is added only when siblings share the name. `null` for non-element entries and entries created by hand. Not updated by edits. |

---

## ElementType

```csharp
namespace SimpleDataSerialization.Models
public enum ElementType
```

| Member | Value | Meaning |
|---|---|---|
| `Empty` | 0 | Element with no content; written as `<name />`. |
| `NotEmpty` | 1 | Element with text and/or children. |
| `Document` | 2 | The xml declaration (`<?xml …?>`). |
| `Useless` | 3 | The `#document` node; removed by `ToList`. Do not use. |
| `Comment` | 4 | **1.1.** `<!--Value-->`. |
| `CData` | 5 | **1.1.** `<![CDATA[Value]]>`. |
| `ProcessingInstruction` | 6 | **1.1.** `<?Name Value?>`. |
| `DocumentType` | 7 | **1.1.** `<!DOCTYPE Name Value>`; `Value` holds the public/system id and internal subset. |
| `Text` | 8 | **1.1.** Text written as it is (escaped with `EscapeValues`). |

Types 4–8 are produced only by `ToList` with [`XmlListOptions`](#xmllistoptions),
and are written back by every writing method. They have no children.
