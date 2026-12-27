# SimpleDataSerialization

Converts a `System.Xml.XmlDocument` into a flat `List<XmlEntry>` that is easy to
read and modify, and turns that list back into xml.

NuGet: `SimpleDataSerialization` · Targets: .NET Framework 4.6.2+, .NET Standard 2.0 (.NET Core, .NET 5+) · License: [MIT](LICENSE)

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

var doc = new XmlDocument();
doc.LoadXml("<books><book id=\"1\"><title>Dune</title></book></books>");

List<XmlEntry> list = doc.ToList();

XmlEntry book = list.First(e => e.Name == "book");
book.Attributes["id"] = "2";
list.First(e => e.Name == "title").Value = "Dune & Messiah";
list.Add(new XmlEntry("year", "1969") { Parent = book });

string xml = list.ToXmlString();
// <books><book id="2"><title>Dune &amp; Messiah</title><year>1969</year></book></books>
```

Each `XmlEntry` has a `Kind`, `Name`, `Value`, `Attributes` and `Parent` (the parent entry).
Entries are in document order. Add, remove and filter them with the normal `List<T>` and LINQ
methods.

Upgrading from 1.x? Version 2.0 has breaking changes: see
[Migrating to 2.0](docs/migrating-to-2.0.md).

## Documentation

| Document | Contents |
|---|---|
| [User guide](docs/guide.md) | How the list is built, what you can edit, how xml is written back, recipes |
| [Migrating to 2.0](docs/migrating-to-2.0.md) | What to change when upgrading from 1.x |
| [API reference](docs/api-reference.md) | Every public type, method and property |
| [Known issues](docs/known-issues.md) | Limits of 2.0 |
| [Change log](CHANGELOG.md) | What changed in each version |
| [Roadmap](docs/roadmap.md) | Compatibility rules for 2.x, ideas |
| [Releasing](docs/releasing.md) | Building, packing and publishing to NuGet with GitHub Actions |
| [Contributing](CONTRIBUTING.md) | How to propose changes without breaking 2.x |

## Build

```bash
dotnet build -c Release src/SimpleSerialization/SimpleSerialization.csproj
dotnet pack  -c Release src/SimpleSerialization/SimpleSerialization.csproj
dotnet test  -c Release SimpleSerialization.sln
```

Any .NET SDK 8 or later builds both targets, on Windows, Linux or macOS, through the
`Microsoft.NETFramework.ReferenceAssemblies` package.

## Release notes

- 2.0.0 (unreleased) — New `XmlEntry` with parent references; escaping and lossless reading by
  default; needs .NET Framework 4.6.2+. See [Migrating to 2.0](docs/migrating-to-2.0.md).
- 1.1.0 — Fixes for writing a list twice and for deep documents; opt-in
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
