# SimpleDataSerialization

Converts a `System.Xml.XmlDocument` into a flat `List<XmlEntry>` that is easy to
read and modify, and turns that list back into xml.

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

**Upgrading from 1.x?** Version 2.0 has breaking changes: see
[Migrating to 2.0](https://github.com/ranefattesingh/SimpleSerialization/blob/main/docs/migrating-to-2.0.md).

## Documentation

- [User guide](https://github.com/ranefattesingh/SimpleSerialization/blob/main/docs/guide.md)
- [API reference](https://github.com/ranefattesingh/SimpleSerialization/blob/main/docs/api-reference.md)
- [Known issues](https://github.com/ranefattesingh/SimpleSerialization/blob/main/docs/known-issues.md)
- [Change log](https://github.com/ranefattesingh/SimpleSerialization/blob/main/CHANGELOG.md)

License: MIT.
