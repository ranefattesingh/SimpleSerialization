# SimpleDataSerialization

Converts a `System.Xml.XmlDocument` into a flat `List<XmlElement>` that is easy to
read and modify, and turns that list back into xml.

NuGet: `SimpleDataSerialization` · Targets: .NET Framework 4.5+, .NET Standard 2.0 (.NET Core, .NET 5+) · License: [MIT](LICENSE)

## Install

```bash
dotnet add package SimpleDataSerialization
```

or in the Package Manager Console: `Install-Package SimpleDataSerialization`

## Usage

```csharp
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using SimpleDataSerialization;
using XmlElement = SimpleDataSerialization.Models.XmlElement;

var doc = new XmlDocument();
doc.LoadXml("<?xml version=\"1.0\"?><books><book id=\"1\"><title>Dune</title></book></books>");

List<XmlElement> elements = doc.ToList();

elements.First(e => e.Name == "title").Value = "Dune Messiah";
elements.First(e => e.Name == "book").Attributes["id"] = "2";

string xml = elements.ToXmlString();
// <?xml version="1.0"?> <books> <book id="2"> <title>Dune Messiah</title> </book> </books>
```

Each `XmlElement` has `Name`, `Value`, `Attributes` (name → value, `null` when the
element has none) and `Parent` (the parent element's name). Elements are listed in
document order.

```csharp
XmlDocument updated = doc.ToList().ToXmlDocument();
```

### New in 1.1 (opt-in)

```csharp
// Escape &, < and " in values, and choose the layout
string safe = elements.ToXmlString(new XmlStringOptions
{
    EscapeValues = true,
    Formatting = XmlOutputFormatting.Indented,
});

// Keep comments, CDATA and text around child elements
var all = doc.ToList(new XmlListOptions { IncludeNonElementNodes = true, IncludeMixedText = true });

// Add and remove elements without breaking the structure
int book = elements.AppendChild(1, new XmlElement("book").SetAttribute("id", "3"));
elements.AppendChild(book, new XmlElement("title", "Emma"));
elements.RemoveSubtree(2);
```

Existing code keeps working exactly as with 1.0.4: the new behaviour is only used
when you ask for it. A list can now be written more than once (1.0.4 threw on the
second call), and very deep documents no longer crash `ToList`. See the
[change log](CHANGELOG.md).

## Documentation

| Document | Contents |
|---|---|
| [User guide](docs/guide.md) | How the list is built, what you can edit, how xml is written back, recipes |
| [API reference](docs/api-reference.md) | Every public type, method and property |
| [Known issues](docs/known-issues.md) | 1.0.4 limits, and the 1.1 fix or option for each |
| [Change log](CHANGELOG.md) | What changed in each version |
| [Roadmap](docs/roadmap.md) | Compatibility rules for 1.x, ideas, candidates for 2.0 |
| [Releasing](docs/releasing.md) | Building, packing and publishing to NuGet with GitHub Actions |
| [Contributing](CONTRIBUTING.md) | How to propose changes without breaking 1.x |

## Build

```bash
dotnet build -c Release src/SimpleSerialization/SimpleSerialization.csproj
dotnet pack  -c Release src/SimpleSerialization/SimpleSerialization.csproj
dotnet test  -c Release SimpleSerialization.sln
```

Any .NET SDK 8 or later builds both targets, on Windows, Linux or macOS, through the
`Microsoft.NETFramework.ReferenceAssemblies` package.

## Release notes

- 1.1.0 (unreleased) — Fixes for writing a list twice and for deep documents; opt-in
  options, editing helpers, `netstandard2.0`. See [CHANGELOG.md](CHANGELOG.md).
- 1.0.4 — Added space between two xml elements and improved xml formatting
- 1.0.3 — Added space between two xml elements
- 1.0.2 — Fixed xml spacing issue.
- 1.0.1 — Fixed xml header when not passed.
- 1.0.0 — Initial release.

1.0.2 and 1.0.3 contain the same DLL as 1.0.1; the spacing changes shipped in
1.0.4. See [RECOVERY_NOTES.md](RECOVERY_NOTES.md).

## License

[MIT](LICENSE)
