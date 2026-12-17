# Known issues

Every issue below was reproduced against the 1.0.4 code and is pinned by a test in
`tests/SimpleSerialization.Tests/KnownIssuesTests.cs`.

1.x never changes a result that 1.0.4 returned without an error (see the
[roadmap](roadmap.md#compatibility-rules)). So an issue is either **fixed** (the
input used to throw or crash and now works) or **fixed by an option** (the default
stays as in 1.0.4 and a 1.1 option gives the corrected behaviour).

| # | Issue | Status in 1.1.0 |
|---|---|---|
| 1 | [A list can be serialized only once](#1-a-list-can-be-serialized-only-once) | ✅ Fixed |
| 2 | [Special characters are not escaped](#2-special-characters-are-not-escaped) | ⚙️ `XmlStringOptions.EscapeValues` |
| 3 | [Comments, CDATA, processing instructions and DOCTYPE](#3-comments-cdata-processing-instructions-and-doctype) | ⚙️ `XmlListOptions.IncludeNonElementNodes` |
| 4 | [Whitespace nodes](#4-whitespace-nodes) | ⚙️ `XmlListOptions.IncludeMixedText` |
| 5 | [Mixed content loses text](#5-mixed-content-loses-text) | ⚙️ `XmlListOptions.IncludeMixedText` |
| 6 | [Value of an empty element is dropped](#6-value-of-an-empty-element-is-dropped) | ⚙️ `XmlStringOptions.WriteValueOfEmptyElements` |
| 7 | [The structure cannot be changed through the list](#7-the-structure-cannot-be-changed-through-the-list) | ⚙️ Structure helpers |
| 8 | [`Attributes` is `null` for elements without attributes](#8-attributes-is-null-for-elements-without-attributes) | ⚙️ `SetAttribute` |
| 9 | [Very deep documents crash the process](#9-very-deep-documents-crash-the-process) | ✅ Fixed |
| 10 | [Output formatting, and text ending in `>`](#10-output-formatting-and-text-ending-in-) | ⚙️ `EscapeValues` or `XmlOutputFormatting.None` |
| 11 | [Null arguments](#11-null-arguments) | Kept as in 1.0.4 |

## 1. A list can be serialized only once

**Fixed in 1.1.0.** A list can now be written any number of times, and from
several threads at once.

In 1.0.4, `ToXmlString` counted down a hidden per-element child counter **on the
entries themselves** while it wrote. After one call every counter was zero, so a
second call closed the root element at once and wrote the other elements as extra
roots:

```csharp
var list = doc.ToList();
string xml = list.ToXmlString();       // OK
XmlDocument d = list.ToXmlDocument();  // 1.0.4: XmlException: There are multiple root elements
```

**Workaround on 1.0.4:** call `ToXmlString` *or* `ToXmlDocument`, once, or build a
fresh list with `doc.ToList()` for each call.

## 2. Special characters are not escaped

**Fixed by an option in 1.1.0:** `new XmlStringOptions { EscapeValues = true }`.
The default stays as in 1.0.4, because some callers escape values themselves (the
workaround below) and would otherwise get double escaping.

`ToList` decodes entities (`&amp;` → `&`), but `ToXmlString` writes values back
without encoding them. Any of these throw `XmlException`:

| Input | Error |
|---|---|
| `<a>Tom &amp; Jerry</a>` | An error occurred while parsing EntityName |
| `<a>1 &lt; 2</a>` | Name cannot begin with the ' ' character |
| `<a t='say &quot;hi&quot;'/>` | 'hi' is an unexpected token |
| setting `Value = "R&D"` | An error occurred while parsing EntityName |

`>`, `'` and non-ASCII characters (`©`) are fine.

**Workaround on 1.0.4:** escape values yourself before serializing, for example with
`System.Security.SecurityElement.Escape(value)`:

```csharp
foreach (var e in list)
{
    if (e.Name != "xml" && e.Value != null)
        e.Value = SecurityElement.Escape(e.Value);
    if (e.Attributes != null)
        foreach (var key in e.Attributes.Keys.ToList())
            e.Attributes[key] = SecurityElement.Escape(e.Attributes[key]);
}
```

Do not escape the `xml` declaration entry. Do not combine this workaround with
`EscapeValues`.

## 3. Comments, CDATA, processing instructions and DOCTYPE

**Fixed by an option in 1.1.0:** `new XmlListOptions { IncludeNonElementNodes = true }`
lists them with their content and a matching `ElementType`, and every writing
method writes them back.

By default these nodes become entries with names that are not element names, and
their content is lost:

| Node | Entry from `ToList` | `ToXmlString` |
|---|---|---|
| `<!-- note -->` | `#comment`, `Value = null` | throws `XmlException` (Name cannot begin with '#') |
| `<![CDATA[…]]>` | `#cdata-section`, `Value = null` | throws `XmlException` |
| `<?pi data?>` inside an element | `pi`, `Value = null` | **silently writes `<pi> </pi>`** as an element |
| `<!DOCTYPE a>` | an element `a` | throws `XmlException` (multiple root elements) |

**Workaround on 1.0.4:** remove these nodes from the `XmlDocument` before calling
`ToList` (see the [guide](guide.md#documents-with-comments)).

## 4. Whitespace nodes

**Fixed by an option in 1.1.0:** with `IncludeMixedText = true` whitespace nodes
become `Text` entries and are written back.

By default, with `XmlDocument.PreserveWhitespace = true`, or inside an element with
`xml:space="preserve"`, whitespace becomes `#whitespace` or
`#significant-whitespace` entries and `ToXmlString` throws.

**Workaround on 1.0.4:** load with `PreserveWhitespace = false` (the default) and
avoid `xml:space="preserve"`.

## 5. Mixed content loses text

**Fixed by an option in 1.1.0:** `IncludeMixedText = true` keeps the text as `Text`
entries. Write with `Formatting = None` to avoid the extra spaces between tags.

By default, in `<p>Hello <b>World</b>!</p>` the text `Hello ` and `!` is not stored
anywhere. `ToXmlString` writes `<p> <b>World</b> </p>`, with no error.

## 6. Value of an empty element is dropped

**Fixed by an option in 1.1.0:** `WriteValueOfEmptyElements = true`. Also,
`AppendChild` turns an empty parent into a non-empty one.

By default, for `<a><b/></a>`, setting `Value = "x"` on `b` still writes `<b />`,
with no error.

**Workaround on 1.0.4:** edit the `XmlDocument` (`node.InnerText = "x"`) and call
`ToList` again.

## 7. The structure cannot be changed through the list

**Fixed in 1.1.0** by the structure helpers `AppendChild`, `InsertSibling` and
`RemoveSubtree`, which keep the child counts right (see the
[guide](guide.md#changing-the-structure)). `NoOfChildren` can now be read.

Adding, removing or reordering entries with plain `List<T>` methods still breaks the
rebuilt tree, because they do not update the child counts. Changing `Parent` has no
effect. For example, `list.RemoveAt(1)` on one child gives
`XmlException: … The following elements are not closed: a`.

## 8. `Attributes` is `null` for elements without attributes

**Kept by default** (a non-null default would change `ToList` results).
`element.SetAttribute("k", "v")` *(1.1)* creates the dictionary when needed.

`element.Attributes["k"] = "v"` throws `NullReferenceException` on such elements.

**Workaround on 1.0.4:** `e.Attributes = e.Attributes ?? new Dictionary<string, string>();`

## 9. Very deep documents crash the process

**Fixed in 1.1.0.** `ToList` is iterative, and handles 100,000 nesting levels in
the tests.

In 1.0.4 `ToList` was recursive. At around 5,000+ nested levels it overflowed the
stack, which .NET cannot catch, so the whole process ended.

**Workaround on 1.0.4:** check depth before calling `ToList` if the xml comes from
an untrusted source.

## 10. Output formatting, and text ending in `>`

**Fixed by an option in 1.1.0:** `EscapeValues = true` writes `>` as `&gt;`, and
`Formatting = XmlOutputFormatting.None` (or `Indented`) adds no spaces at all.

The default output is one line with a space between adjacent tags, and `<a></a>`
becomes `<a />`. This is done by replacing every `><` in the finished text with
`> <`, including where the `>` is part of a value:

- **Text that ends with `>` gains a trailing space, with no error.** `<a>x&gt;</a>`
  is written as `<a>x> </a>`, so its value becomes `"x> "`. (Found by the random
  round-trip test.)
- A value set to raw markup on purpose (`Value = "<b/><c/>"`) gets spaces between
  its tags. Other values that contain `<` are already invalid (issue 2).

The default is kept because it is the documented 1.0.4 output.

## 11. Null arguments

**Kept as in 1.0.4.** `ToList(null)` and `ToXmlString(null)` throw
`NullReferenceException` instead of `ArgumentNullException`. Changing the exception
type could break a `catch (NullReferenceException)`. The methods new in 1.1 throw
`ArgumentNullException`.
