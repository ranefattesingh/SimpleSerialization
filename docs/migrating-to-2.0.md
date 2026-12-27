# Migrating from 1.x to 2.0

Version 2.0 needs .NET Framework 4.6.2 or later, or .NET Standard 2.0. If you cannot
upgrade, stay on 1.1.0: it keeps working.

Fix the compile errors first. Then read [what changes without an error](#changes-without-a-compile-error),
because the compiler cannot find those for you.

## Changes the compiler finds

| 1.x | 2.0 |
|---|---|
| `SimpleDataSerialization.Models.XmlElement` | `SimpleDataSerialization.XmlEntry`. Remove `using SimpleDataSerialization.Models;` and the `using XmlElement = …` alias. |
| `e.Parent == "book"` | `e.Parent?.Name == "book"` |
| `e.Parent == "#document"` | `e.Parent == null` |
| `e.ElementType` | `e.Kind`, of type `XmlEntryKind` |
| `ElementType.Document` | `XmlEntryKind.Declaration` |
| `ElementType.Empty`, `NotEmpty` | `XmlEntryKind.Element`. The writer works out whether the element is empty. |
| `ElementType.Useless` | Gone |
| `e.NoOfChildren` | `list.GetChildren(e).Count` |
| `new XmlElement(name, value, attributes, parent, noOfChildren, type)` | `new XmlEntry(name, value) { Attributes = …, Parent = … }`, or `XmlEntry.Declaration(…)`, `Text`, `Comment`, `CData`, `ProcessingInstruction` |
| `list.AppendChild(index, child)` returns an index | `list.AppendChild(parent, child)` returns `child` |
| `list.InsertSibling(index, entry)` | `list.InsertSibling(sibling, entry)` returns `entry` |
| `list.RemoveSubtree(index)`, `GetChildren(index)`, `GetSubtree(index)` | The same with an entry instead of an index |
| `XmlStringOptions.WriteValueOfEmptyElements` | Gone: the value is always written |

## Changes without a compile error

**Values are escaped.** If you escape values yourself, for example with
`SecurityElement.Escape`, remove that code. Otherwise `&` ends up as `&amp;amp;`. If
values contain markup on purpose, write with `new XmlStringOptions { EscapeValues = false }`.

**No spaces between tags.** `<a> <b /> </a>` is now `<a><b /></a>`. Code that compares
the text, or stored copies of it, will see a difference. For the old layout use
`new XmlStringOptions { Formatting = XmlOutputFormatting.SpaceBetweenElements }`.

**The list has more entries** if the xml has comments, CDATA, processing instructions,
a DOCTYPE, or text next to child elements. Do not rely on positions such as `list[1]`;
use `list.First(e => e.Name == "books")`, and `e.Kind == XmlEntryKind.Element` for
elements only. To read just the data, turn both options off:

```csharp
var list = doc.ToList(new XmlListOptions { IncludeNonElementNodes = false, IncludeMixedText = false });
```

**CDATA is not a `Value` by default.** For `<a><![CDATA[x]]></a>` the text is in a `CData`
entry below `a`. With `IncludeNonElementNodes = false` it is the `Value` of `a`.

**`Attributes` is never `null`.** Replace `e.Attributes == null` with `e.Attributes.Count == 0`.

**`<a></a>` is no longer the same as `<a />`.** Its `Value` is `""`, not `null`, and it is
written back as `<a></a>`.

**Text comes before children.** An element with both a `Value` and children is written as
`<a>text<b /></a>`. In 1.x the text came last.

**Streams use the declared encoding.** `WriteTo(stream)` always wrote UTF-8 in 1.1. Now a
declaration with `encoding="utf-16"` gives UTF-16.

**`Remove`, `Add`, `Insert`, `Sort` and LINQ filters now work** for changing the structure.
In 1.x they broke the output. Entries whose parent is not in the list are left out.

**`Depth` follows `Parent`**, so it changes when an entry is moved. `Path` still describes
where the entry was read.

**Exceptions.** `null` arguments throw `ArgumentNullException`, not `NullReferenceException`.
A list that contains `null`, or the same entry twice, throws `ArgumentException`.
