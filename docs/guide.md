# User guide

This guide describes **SimpleDataSerialization 1.1**. Everything that worked in
1.0.4 works the same way. New features are opt-in through new overloads and
options. They are marked *(1.1)*.

- [Concepts](#concepts)
- [Reading xml into a list](#reading-xml-into-a-list)
- [Editing the list](#editing-the-list)
- [Changing the structure](#changing-the-structure) *(1.1)*
- [Writing the list back to xml](#writing-the-list-back-to-xml)
- [Options](#options) *(1.1)*
- [Building a list by hand](#building-a-list-by-hand)
- [Recipes](#recipes)
- [Supported xml at a glance](#supported-xml-at-a-glance)

## Concepts

The library turns a tree of xml nodes into a **flat list**, one entry per node, in
document order (parent first, then its children, depth first). Each entry is a
`SimpleDataSerialization.Models.XmlElement`:

| Property | Meaning |
|---|---|
| `Name` | Element name, including any prefix (`p:item`). `"xml"` for the xml declaration. |
| `Value` | The element's text, when its only child is text. Otherwise `null`. |
| `Attributes` | `IDictionary<string, string>` of attribute name → value, or `null` if there are none. |
| `Parent` | The **name** of the parent node. Top-level entries have `"#document"`. |
| `NoOfChildren` | *(1.1, read-only)* How many direct child entries follow this one. |
| `ElementType` | *(1.1, read-only)* `Empty`, `NotEmpty`, `Document` (the declaration), and with options `Comment`, `CData`, … |
| `Depth`, `Path` | *(1.1, read-only)* Where the entry was when the list was made, e.g. `1` and `/books/book[2]`. |

**The list's order and `NoOfChildren` define the tree.** `Parent` is only for
reading: changing it does not move the element. To add or remove elements, use the
[structure helpers](#changing-the-structure), which keep the counts right.

### Name clash with `System.Xml.XmlElement`

`System.Xml` also has a type named `XmlElement`. When you import both namespaces,
add an alias:

```csharp
using System.Xml;
using SimpleDataSerialization;
using XmlElement = SimpleDataSerialization.Models.XmlElement;
```

## Reading xml into a list

```csharp
var doc = new XmlDocument();
doc.Load("books.xml");          // or doc.LoadXml(string)
List<XmlElement> list = doc.ToList();

// 1.1: other sources
List<XmlElement> fromText = SerializationExtensions.Parse(xmlText);
List<XmlElement> fromXDoc = xdocument.ToList();              // System.Xml.Linq.XDocument
List<XmlElement> subtree  = someSystemXmlElement.ToList();   // one element and its descendants
```

For

```xml
<?xml version="1.0" encoding="utf-8"?>
<books>
  <book id="1" lang="en"><title>Dune</title><author>Frank Herbert</author></book>
  <book id="2" />
</books>
```

`ToList()` returns:

| # | Name | Value | Attributes | Parent | Path |
|---|---|---|---|---|---|
| 0 | `xml` | `version="1.0" encoding="utf-8"` | `null` | `#document` | `null` |
| 1 | `books` | `null` | `null` | `#document` | `/books` |
| 2 | `book` | `null` | `id=1, lang=en` | `books` | `/books/book[1]` |
| 3 | `title` | `Dune` | `null` | `book` | `/books/book[1]/title` |
| 4 | `author` | `Frank Herbert` | `null` | `book` | `/books/book[1]/author` |
| 5 | `book` | `null` | `id=2` | `books` | `/books/book[2]` |

Points to note:

- The **xml declaration** becomes an entry named `xml` whose `Value` is the text
  between `<?xml` and `?>`. It is absent if the document has no declaration.
- **Text** is not an entry of its own. An element gets a `Value` only when it has
  exactly one child and that child is text. Entities are decoded: `&amp;` becomes `&`.
  Text next to child elements (mixed content) is dropped, unless you use
  [`IncludeMixedText`](#options).
- **Whitespace** between elements is dropped as long as `XmlDocument.PreserveWhitespace`
  is `false` (the default). Keep it that way, or use `IncludeMixedText`. See
  [known issues](known-issues.md#4-whitespace-nodes).
- Comments, CDATA sections, processing instructions and `<!DOCTYPE>` become entries
  without content (`#comment`, `#cdata-section`, …) that cannot be written back.
  With [`IncludeNonElementNodes`](#options) they keep their content and are written back.

## Editing the list

You can safely:

- **Change `Value`** of an element that had text, or of an element that has
  children (the text is then written after the children).
- **Change `Name`**: the opening and closing tags both use the new name.
- **Change, add or remove attributes**. `SetAttribute` *(1.1)* creates the
  dictionary when the element had no attributes:

  ```csharp
  list.First(e => e.Name == "title").SetAttribute("lang", "en");
  ```

- **Change the declaration**, for example
  `list[0].Value = "version=\"1.0\" encoding=\"utf-16\"";`.

Watch out for:

- **`&`, `<` or `"` in values.** By default values are written as they are,
  without escaping, so the result is invalid xml and `ToXmlString` throws. Write
  with `new XmlStringOptions { EscapeValues = true }`. See
  [known issues](known-issues.md#2-special-characters-are-not-escaped).
- **Setting `Value` on an element that was empty** (`<b/>`). It is written as `<b />`
  and the value is dropped, unless you write with `WriteValueOfEmptyElements = true`.
- **Plain `List<T>` methods** (`Add`, `Insert`, `Remove`, `RemoveAt`, `Sort`) do not
  update `NoOfChildren`. Use the structure helpers below.

## Changing the structure

*(1.1)* These extension methods on `List<XmlElement>` add and remove entries and keep
every `NoOfChildren` right:

| Method | Does |
|---|---|
| `AppendChild(parentIndex, child)` | Adds `child` as the last child of the entry at `parentIndex`. Returns its index. |
| `InsertSibling(index, element)` | Inserts `element` just before the entry at `index`, under the same parent. |
| `RemoveSubtree(index)` | Removes the entry and all its descendants. Returns how many were removed. |
| `GetChildren(index)` | The direct children of the entry. |
| `GetSubtree(index)` | The entry and all its descendants. |
| `Clone()` | A deep copy of the whole list. |

```csharp
var list = SerializationExtensions.Parse("<books><book id=\"1\"><title>Dune</title></book></books>");

int book = list.AppendChild(0, new XmlElement("book").SetAttribute("id", "2"));
list.AppendChild(book, new XmlElement("title", "Emma"));
list.AppendChild(book, new XmlElement("year", "1815"));

list.RemoveSubtree(list.FindIndex(e => e.Name == "book")); // removes the first book and its title

string xml = list.ToXmlString();
// <books> <book id="2"> <title>Emma</title> <year>1815</year> </book> </books>
```

Indexes change after an insert or removal, so look entries up again (for example
with `FindIndex`) instead of reusing old indexes. `Path` and `Depth` describe the
position when the list was made; they are not updated by edits.

## Writing the list back to xml

```csharp
string xml = list.ToXmlString();          // string
XmlDocument doc2 = list.ToXmlDocument();  // parsed document
```

Since 1.1 a list can be written any number of times, also from several threads.
1.0.4 could write a list only once (it threw "multiple root elements" on the second call).

How the xml is written:

1. If the list contains the declaration (`Name == "xml"` with a non-blank `Value`),
   it is written as `<?xml {Value}?>`.
2. Each element is written as `<Name attr="value" …>`, with attributes in the
   dictionary's order. An element that was empty is written as `<Name … />`.
3. After an element's children, its `Value` (if any) and `</Name>` are written.
4. Each `><` in the result is replaced by `> <`, so there is one space between
   adjacent tags. This is the "space between xml elements" added in 1.0.4.
5. The result is parsed with `XmlDocument.LoadXml` to check it is well formed.
   If it is not, an `XmlException` is thrown and nothing is returned.

Example output:

```xml
<?xml version="1.0" encoding="utf-8"?> <books> <book id="1" lang="en"> <title>Dune</title> <author>Frank Herbert</author> </book> <book id="2" /> </books>
```

Formatting differences from the input:

- No line breaks or indentation, unless you use `XmlOutputFormatting.Indented`.
- `<a></a>` is written as `<a />`.
- Attributes always use double quotes.

## Options

*(1.1)* The overloads that take options change only what the options say. A new,
unchanged options object gives exactly the 1.0.4 result.

**Reading** with `XmlListOptions`:

```csharp
var all = new XmlListOptions
{
    IncludeNonElementNodes = true, // comments, CDATA, processing instructions, DOCTYPE
    IncludeMixedText = true,       // text around child elements, whitespace nodes
};
List<XmlElement> list = doc.ToList(all);
```

**Writing** with `XmlStringOptions`:

```csharp
var options = new XmlStringOptions
{
    EscapeValues = true,                         // & < > " are encoded
    Formatting = XmlOutputFormatting.Indented,   // or None, or SpaceBetweenElements (default)
    WriteValueOfEmptyElements = true,            // <b/> with a Value is written as <b>value</b>
    Validate = true,                             // default: throw XmlException if not well-formed
};
string xml = list.ToXmlString(options);
XmlDocument doc2 = list.ToXmlDocument(options);
XDocument xdoc = list.ToXDocument(options);
list.WriteTo(textWriterOrStream, options);
```

`Indented` output:

```xml
<?xml version="1.0" encoding="utf-8"?>
<books>
  <book id="1" lang="en">
    <title>Dune</title>
    <author>Frank Herbert</author>
  </book>
  <book id="2" />
</books>
```

For the most faithful round trip, read with both list options and write with
`EscapeValues = true`, `Formatting = None`. The document then comes back with the
same content. Only the spelling can differ: attributes get double quotes, `<a></a>`
becomes `<a />`, and character references such as `&#169;` are written as the
character itself.

For large documents, `WriteTo` with `Validate = false` streams the xml to a file or
network stream without building one big string.

## Building a list by hand

The `XmlElement` constructor is public, so you can build a list without an
`XmlDocument`. The easiest way *(1.1)* is to start from a root and use `AppendChild`:

```csharp
var list = new List<XmlElement>
{
    new XmlElement("xml", "version=\"1.0\"", null, "#document", 0, ElementType.Document),
    new XmlElement("books"),
};
list.AppendChild(1, new XmlElement("book", "Dune").SetAttribute("id", "1"));
list.AppendChild(1, new XmlElement("book"));

string xml = list.ToXmlString();
// <?xml version="1.0"?> <books> <book id="1">Dune</book> <book /> </books>
```

With the full constructor, pass the number of **direct child entries** as
`noOfChildren` and the right `ElementType`:

| `ElementType` | Use for |
|---|---|
| `Document` | The xml declaration entry (`Name = "xml"`). |
| `NotEmpty` | An element with text or children. |
| `Empty` | An element written as `<name />`. |
| `Comment`, `CData`, `ProcessingInstruction`, `DocumentType`, `Text` | *(1.1)* Other nodes, see the [API reference](api-reference.md#elementtype). |
| `Useless` | Not for use: `ToList` uses it internally and removes such entries. |

```csharp
var list = new List<XmlElement>
{
    new XmlElement("xml",   "version=\"1.0\"", null, "#document", 0, ElementType.Document),
    new XmlElement("books", null,   null, "#document", 2, ElementType.NotEmpty),
    new XmlElement("book",  "Dune", new Dictionary<string, string> { ["id"] = "1" }, "books", 0, ElementType.NotEmpty),
    new XmlElement("book",  null,   null, "books", 0, ElementType.Empty),
};
```

## Recipes

### Update every element with a given name

```csharp
foreach (var price in list.Where(e => e.Name == "price"))
    price.Value = (decimal.Parse(price.Value, CultureInfo.InvariantCulture) * 1.1m)
        .ToString(CultureInfo.InvariantCulture);
```

### Read values into a dictionary

```csharp
// Works when the element names are unique. With duplicate names, key by Path instead.
var settings = doc.ToList()
    .Where(e => e.Value != null && e.Name != "xml")
    .ToDictionary(e => e.Path, e => e.Value);
```

### Write user input safely

```csharp
list.First(e => e.Name == "company").Value = "Smith & Sons <Ltd>";
string xml = list.ToXmlString(new XmlStringOptions { EscapeValues = true });
// <company>Smith &amp; Sons &lt;Ltd&gt;</company>
```

### Pretty printing

```csharp
string pretty = list.ToXmlString(new XmlStringOptions { Formatting = XmlOutputFormatting.Indented });
```

### Documents with comments

```csharp
var list = doc.ToList(new XmlListOptions { IncludeNonElementNodes = true });
string xml = list.ToXmlString(new XmlStringOptions()); // comments are written back
```

On 1.0.4, remove them before calling `ToList` instead:

```csharp
foreach (XmlNode c in doc.SelectNodes("//comment()").Cast<XmlNode>().ToList())
    c.ParentNode.RemoveChild(c);
```

### Try out changes on a copy

```csharp
var draft = list.Clone();
draft.RemoveSubtree(3);
if (Accept(draft.ToXmlString())) list = draft;
```

## Supported xml at a glance

| Input | Default (as 1.0.4) | With 1.1 options |
|---|---|---|
| Elements, nested elements, attributes, namespaces | ✅ round trip | ✅ |
| Xml declaration | ✅ | ✅ |
| Text with `&`, `<`, `"` (from entities) | ❌ `ToXmlString` throws `XmlException` | ✅ `EscapeValues` |
| Text ending in `>` | ⚠️ gains a trailing space ([issue 10](known-issues.md#10-output-formatting-and-text-ending-in-)) | ✅ `EscapeValues` or `Formatting = None` |
| Mixed content `<p>a <b>b</b> c</p>` | ⚠️ text around children is dropped | ✅ `IncludeMixedText` |
| Comments, CDATA | ⚠️ listed without content; writing throws | ✅ `IncludeNonElementNodes` |
| Processing instructions inside elements | ⚠️ silently turned into elements | ✅ `IncludeNonElementNodes` |
| `<!DOCTYPE>` | ⚠️ listed as an element; writing throws | ✅ `IncludeNonElementNodes` |
| `PreserveWhitespace = true`, `xml:space="preserve"` | ⚠️ `#whitespace` entries; writing throws | ✅ `IncludeMixedText` |
| Value set on an empty element | ⚠️ dropped | ✅ `WriteValueOfEmptyElements` |
| Adding / removing elements | ❌ with `List<T>` methods | ✅ structure helpers |
| Very deep nesting (100,000+ levels) | ✅ since 1.1 (1.0.4 crashed) | ✅ |
| Writing the same list twice | ✅ since 1.1 (1.0.4 threw) | ✅ |
