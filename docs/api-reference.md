# API reference — SimpleDataSerialization 2.0

Assembly `SimpleDataSerialization.dll` (`AssemblyVersion` 2.0.0.0 in every 2.x release) ·
Targets `net462`, `netstandard2.0` · No dependencies · Namespace `SimpleDataSerialization`

IntelliSense shows the full documentation of each member. See the [guide](guide.md) for examples.

## SerializationExtensions

Reading. `options` may be left out: everything is then kept.

```csharp
List<XmlEntry> ToList(this XmlNode node, XmlListOptions options = null)          // a document or an element
List<XmlEntry> ToList(this XDocument document, XmlListOptions options = null)
List<XmlEntry> Parse(string xml, XmlListOptions options = null)                  // not an extension method
List<XmlEntry> Load(string path, XmlListOptions options = null)                  // not an extension method
List<XmlEntry> Load(Stream stream, XmlListOptions options = null)                // not an extension method
```

Writing. The entries are not changed.

```csharp
string      ToXmlString(this IEnumerable<XmlEntry> entries, XmlStringOptions options = null)
XmlDocument ToXmlDocument(this IEnumerable<XmlEntry> entries, XmlStringOptions options = null)
XDocument   ToXDocument(this IEnumerable<XmlEntry> entries, XmlStringOptions options = null)
void        WriteTo(this IEnumerable<XmlEntry> entries, TextWriter writer, XmlStringOptions options = null)
void        WriteTo(this IEnumerable<XmlEntry> entries, Stream stream, XmlStringOptions options = null)
Task        WriteToAsync(this IEnumerable<XmlEntry> entries, TextWriter writer, XmlStringOptions options = null, CancellationToken cancellationToken = default)
Task        WriteToAsync(this IEnumerable<XmlEntry> entries, Stream stream, XmlStringOptions options = null, CancellationToken cancellationToken = default)
```

Finding.

```csharp
XmlEntry       FindByPath(this List<XmlEntry> list, string path)      // first match, or null
List<XmlEntry> FindAllByPath(this List<XmlEntry> list, string path)
List<XmlEntry> SelectByXPath(this List<XmlEntry> list, string xpath, XmlNamespaceManager namespaces = null)
XmlListIndex   CreateIndex(this List<XmlEntry> list)                  // for many searches
```

Editing.

```csharp
XmlEntry       AppendChild(this List<XmlEntry> list, XmlEntry parent, XmlEntry child)      // returns child
XmlEntry       InsertSibling(this List<XmlEntry> list, XmlEntry sibling, XmlEntry entry)   // returns entry
int            RemoveSubtree(this List<XmlEntry> list, XmlEntry entry)                     // number removed
List<XmlEntry> GetChildren(this List<XmlEntry> list, XmlEntry entry)
List<XmlEntry> GetSubtree(this List<XmlEntry> list, XmlEntry entry)
List<XmlEntry> Clone(this IEnumerable<XmlEntry> entries)
```

| Exception | When |
|---|---|
| `ArgumentNullException` | An argument other than `options` is `null`. |
| `ArgumentException` | `node` is not a document or element; a list contains `null` or the same entry twice; an entry is not in the list, or is already in it when adding; a new parent is not an element; a path is not valid; an XPath expression selects something other than elements. |
| `XmlException` | The xml read or written is not well-formed. An invalid name, a comment with `--` and a processing instruction with `?>` throw even when `Validate` is `false`. Also when the declared encoding is not available, or lacks a character in a name, comment or CDATA section. |
| `XPathException` | An XPath expression is not valid. |

## XmlListIndex

Made by `list.CreateIndex()`. Holds the structure of the list at that moment. Not for use by
several threads at once.

```csharp
XmlEntry       FindByPath(string path)
List<XmlEntry> FindAllByPath(string path)
List<XmlEntry> GetChildren(XmlEntry entry)
List<XmlEntry> GetSubtree(XmlEntry entry)
```

## XmlEntry

```csharp
public sealed class XmlEntry
```

| Member | Description |
|---|---|
| `XmlEntry(string name)`, `XmlEntry(string name, string value)` | A new element |
| `Declaration(value)`, `Text(value)`, `CData(value)`, `Comment(value)`, `ProcessingInstruction(target, data)` | Static methods that make other kinds |
| `XmlEntryKind Kind { get; }` | What kind of node it is |
| `string Name { get; set; }` | Name with prefix. `#text`, `#comment` and `#cdata-section` for nodes without a name. Never `null` or empty. |
| `string Value { get; set; }` | Text, not escaped. `null` when there is none. |
| `IDictionary<string, string> Attributes { get; set; }` | Never `null`. Setting `null` removes all attributes. |
| `XmlEntry Parent { get; set; }` | `null` at the top level. Throws `InvalidOperationException` when set to the entry itself or a descendant. |
| `int Depth { get; }` | Number of ancestors, following `Parent` |
| `string Path { get; }` | Where the element was read, such as `/books/book[2]`. Not updated by edits. `null` for other kinds and new entries. |
| `XmlEntry SetAttribute(string name, string value)` | Adds or changes an attribute. Returns the entry. |
| `T GetValue<T>()`, `T GetAttribute<T>(string name)` | Reads a [typed value](guide.md#typed-values). `InvalidOperationException` if it is missing and `T` cannot be `null`, `FormatException` if the text does not fit, `NotSupportedException` for other types. |
| `XmlEntry SetValue<T>(T value)`, `XmlEntry SetAttribute<T>(string name, T value)` | Writes a typed value. Returns the entry. |
| `T GetValue<T>(IFormatProvider provider)`, `T GetAttribute<T>(string name, IFormatProvider provider)` | Reads the .NET formats of a culture, such as `True` or `1.234,50` |
| `T GetValue<T>(Func<string, T> parse)`, `T GetAttribute<T>(string name, Func<string, T> parse)` | Reads any type with your own function |
| `XmlEntry SetValue<T>(T value, string format, IFormatProvider provider = null)`, `XmlEntry SetAttribute<T>(string name, T value, string format, IFormatProvider provider = null)` | Writes a .NET format; the culture is invariant by default |

## XmlEntryKind

`Element`, `Declaration`, `Text`, `CData`, `Comment`, `ProcessingInstruction`,
`DocumentType`, `EntityReference`

## XmlListOptions

| Property | Default | With `false` |
|---|---|---|
| `IncludeNonElementNodes` | `true` | Comments, processing instructions and the DOCTYPE are left out, CDATA is read as text, and entity references are replaced by their content. |
| `IncludeMixedText` | `true` | Text next to child elements is left out. |

## XmlStringOptions

| Property | Default | Description |
|---|---|---|
| `EscapeValues` | `true` | Encode special characters in values |
| `Formatting` | `XmlOutputFormatting.None` | `None`, `Indented` or `SpaceBetweenElements` |
| `Validate` | `true` | Throw `XmlException` if the result is not well-formed |
