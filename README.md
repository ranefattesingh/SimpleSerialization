# SimpleDataSerialization

Converts a `System.Xml.XmlDocument` into a flat `List<XmlElement>` that is easy to
read and modify, and turns that list back into xml.

NuGet: `SimpleDataSerialization` · Target: .NET Framework 4.5 · License: MIT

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

string xml = elements.ToXmlString();
XmlDocument updated = elements.ToXmlDocument();
```

Each `XmlElement` has `Name`, `Value`, `Attributes` (name → value) and `Parent`
(the parent element's name). Elements are listed in document order.

## Build

```bash
dotnet build -c Release src/SimpleSerialization/SimpleSerialization.csproj
dotnet pack  -c Release src/SimpleSerialization/SimpleSerialization.csproj
```

## Release notes

- 1.0.4 — Added space between two xml elements and improved xml formatting
- 1.0.3 — Added space between two xml elements
- 1.0.2 — Fixed xml spacing issue.
- 1.0.1 — Fixed xml header when not passed.
- 1.0.0 — Initial release.
