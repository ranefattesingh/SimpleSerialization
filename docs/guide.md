# User guide

This guide describes **SimpleDataSerialization 2.0**. Coming from 1.x? See
[Migrating to 2.0](migrating-to-2.0.md).

- [Concepts](#concepts)
- [Reading](#reading)
- [Finding](#finding)
- [Editing](#editing)
- [Typed values](#typed-values)
- [Writing](#writing)
- [Recipes](#recipes)

## Concepts

The library turns xml into a **flat list** with one `XmlEntry` per node, in document
order: each element is followed by its descendants.

```xml
<?xml version="1.0"?>
<books>
  <book id="1"><title>Dune</title></book>
  <book id="2" />
</books>
```

| # | `Kind` | `Name` | `Value` | `Attributes` | `Parent` | `Depth` | `Path` |
|---|---|---|---|---|---|---|---|
| 0 | `Declaration` | `xml` | `version="1.0"` | | `null` | 0 | `null` |
| 1 | `Element` | `books` | `null` | | `null` | 0 | `/books` |
| 2 | `Element` | `book` | `null` | `id=1` | entry 1 | 1 | `/books/book[1]` |
| 3 | `Element` | `title` | `Dune` | | entry 2 | 2 | `/books/book[1]/title` |
| 4 | `Element` | `book` | `null` | `id=2` | entry 1 | 1 | `/books/book[2]` |

Two rules explain how a list becomes xml again:

1. **`Parent` decides where an entry goes.** It refers to the parent entry, and is `null`
   at the top level.
2. **The order of the list decides the order of siblings.**

An entry is written only if its parent is in the list too. So when you remove an
element, its descendants disappear from the xml with it.

## Reading

```csharp
List<XmlEntry> file = SerializationExtensions.Load("books.xml"); // file or Stream
List<XmlEntry> list = doc.ToList();                              // XmlDocument
List<XmlEntry> part = doc.DocumentElement.ToList();              // one element and its descendants
List<XmlEntry> linq = xdocument.ToList();                        // XDocument
List<XmlEntry> text = SerializationExtensions.Parse(xmlText);    // string
```

- **Text** is the `Value` of its element, decoded (`&amp;` becomes `&`). `<a></a>` has the
  value `""`, and `<a />` has `null`.
- **Mixed content** gets `Text` entries: `<p>Hello <b>you</b></p>` gives `p`, `#text`
  (`"Hello "`) and `b`.
- **Comments, CDATA, processing instructions, the DOCTYPE and entity references** get
  their own entries. Check `Kind` to tell them apart.
- **Whitespace** between tags is ignored, unless the `XmlDocument` was loaded with
  `PreserveWhitespace = true`.
- External DTDs and entities are never fetched when the library itself parses xml.

If you only want the data, leave the rest out:

```csharp
var data = doc.ToList(new XmlListOptions
{
    IncludeNonElementNodes = false, // no comments etc.; CDATA is read as normal text
    IncludeMixedText = false,       // no text next to child elements
});
```

## Finding

Use LINQ, or a path of element names:

```csharp
XmlEntry title = list.FindByPath("/books/book[2]/title");        // first match, or null
List<XmlEntry> titles = list.FindAllByPath("/books/book/title"); // the titles of all books
```

`[n]` selects the n-th child with that name, from 1. Without it, all of them match. The path is compared with where elements are **now**, while
the `Path` property tells where an element was read.

For anything more, use **XPath** 1.0. The expression must select elements:

```csharp
var found = list.SelectByXPath("//book[@id='2' and price > 10]/title");
```

Prefixes declared on the root element can be used directly. For a default namespace, pass an
`XmlNamespaceManager` that gives it a prefix.

**Searching many times.** Each call above goes through the whole list, and XPath also builds a
temporary document. For lookups in a loop, make an index once:

```csharp
XmlListIndex index = list.CreateIndex();
foreach (string path in paths)
    Use(index.FindByPath(path));   // also FindAllByPath, GetChildren, GetSubtree
```

The index does not notice entries that are added, removed, moved or renamed later: make a new
one after that. Values and attributes can be changed freely. To look up by an attribute, use a
dictionary: `list.Where(e => e.Name == "book").ToDictionary(e => e.Attributes["id"])`.

## Editing

Change `Name`, `Value` and `Attributes` directly. `Attributes` is never `null`, and
`SetAttribute` can be chained:

```csharp
var list = SerializationExtensions.Parse("<books><book><title>Dune</title></book></books>");
XmlEntry books = list[0];

list.First(e => e.Name == "title").Value = "Dune & Messiah";
list.First(e => e.Name == "book").SetAttribute("id", "1").SetAttribute("lang", "en");
```

Change the structure with the normal list methods. Set `Parent` on new entries:

```csharp
var emma = new XmlEntry("book") { Parent = books };
list.Add(emma);                                          // last child of books
list.Add(new XmlEntry("title", "Emma") { Parent = emma });

string xml = list.ToXmlString();
// <books><book id="1" lang="en"><title>Dune &amp; Messiah</title></book><book><title>Emma</title></book></books>

list.RemoveAll(e => e.Name == "title");                  // <books><book id="1" lang="en" /><book /></books>
```

To **move** an entry with its descendants, set its `Parent`.

These helpers also keep the list itself in document order and free of leftovers:

| Method | Does |
|---|---|
| `AppendChild(parent, child)` | Adds `child` as the last child, placed after the parent's descendants |
| `InsertSibling(sibling, entry)` | Inserts `entry` just before `sibling` |
| `RemoveSubtree(entry)` | Removes the entry **and** its descendants from the list |
| `GetChildren(entry)`, `GetSubtree(entry)` | The direct children; the entry with all descendants |
| `Clone()` | A deep copy |

Each helper goes through the whole list. When adding thousands of entries, use `Add`.

If an element has both a `Value` and children, the value is written before the children.
Use `XmlEntry.Text(…)` to put text anywhere else.

## Typed values

These read and write values in the xml format, whatever the computer's culture is:

```csharp
decimal price = entry.GetValue<decimal>();      // "9.95"
DateTime? sold = entry.GetValue<DateTime?>();   // null if there is no value
int id = entry.GetAttribute<int>("id");

entry.SetValue(price * 2);                      // "19.90"
entry.SetAttribute("inStock", true);            // "true"
```

Supported are the number types, `bool`, `char`, `string`, `Guid`, `DateTime`, `DateTimeOffset`,
`TimeSpan`, enums, and nullable versions of them. Formats are those of xml: `true` or `1` but not
`True`, dates as `2024-05-31T10:00:00Z`, and a `TimeSpan` as `PT1H30M`.

A missing value gives `null` for a nullable type or `string`, and otherwise an
`InvalidOperationException`. Text of the wrong format, also empty text, gives a `FormatException`.

If the xml uses **other formats**, pass the culture it was written in, or your own function:

```csharp
bool b = entry.GetValue<bool>(CultureInfo.InvariantCulture);           // "True"
decimal d = entry.GetValue<decimal>(CultureInfo.GetCultureInfo("de")); // "1.234,50"
DateTime day = entry.GetValue(s => DateTime.ParseExact(s, "dd/MM/yyyy", CultureInfo.InvariantCulture));
Version v = entry.GetValue(Version.Parse);                             // any type

entry.SetValue(day, "dd/MM/yyyy");                                     // format, and optionally a culture
```

`GetAttribute` and `SetAttribute` have the same variants. With a culture, text is read by the
`Parse` methods of .NET. Pass the right one: `1,5` is one and a half in German, but fifteen in
the invariant culture.

## Writing

```csharp
string xml = list.ToXmlString();
XmlDocument doc = list.ToXmlDocument();
XDocument xdoc = list.ToXDocument();
list.WriteTo(textWriterOrStream);
await list.WriteToAsync(textWriterOrStream);
```

These work on any `IEnumerable<XmlEntry>` and do not change the entries. All of them
take an optional `XmlStringOptions`:

| Option | Default | Meaning |
|---|---|---|
| `EscapeValues` | `true` | Encode `&`, `<`, `>` and `"`. Turn off only if the values already hold encoded text or markup. |
| `Formatting` | `None` | `None` adds nothing. `Indented` puts each element on its own line. `SpaceBetweenElements` is the 1.x layout. |
| `Validate` | `true` | Throw `XmlException` if the result is not well-formed. Nothing is written then. Turning it off makes writing faster. |

**Encoding.** Streams get the encoding that the xml declaration names, or UTF-8. Characters
that the encoding lacks are written as character references in text and attribute values. In
names, comments and CDATA that is not possible, so there they give an `XmlException`. On .NET
Core and .NET 5+, encodings such as `windows-1252` must first be made available with
`Encoding.RegisterProvider(CodePagesEncodingProvider.Instance)`. A `TextWriter` has its own
encoding: the declaration should match it.

**Large documents.** `WriteTo` and `WriteToAsync` stream the xml in small pieces instead of
building it in memory. With `Validate`, they first check it in a separate pass. Only `Indented`
still needs the whole text in memory. `WriteToAsync` never writes to the stream synchronously, so
it works with ASP.NET Core responses. Do not change the entries until its task completes.

What is not kept: attributes always get double quotes, `<a/>` is written as `<a />`, and
character references such as `&#169;` become the character itself.

## Recipes

**Build a document from nothing**

```csharp
var root = new XmlEntry("books");
var list = new List<XmlEntry>
{
    XmlEntry.Declaration("version=\"1.0\""),
    root,
    new XmlEntry("book", "Dune") { Parent = root },
};
// <?xml version="1.0"?><books><book>Dune</book></books>
```

**Read settings into a dictionary**

```csharp
var settings = list.Where(e => e.Kind == XmlEntryKind.Element && e.Value != null)
                   .ToDictionary(e => e.Path, e => e.Value);
```

**Write without comments**

```csharp
string xml = list.Where(e => e.Kind != XmlEntryKind.Comment).ToXmlString();
```

**Copy a subtree to another place or list**

```csharp
var copy = list.GetSubtree(book).Clone(); // the copied book has no parent
copy[0].Parent = otherParent;
otherList.AddRange(copy);
```
