# SimpleDataSerialization

Converts a `System.Xml.XmlDocument` into a flat `List<XmlElement>` that is easy to
read and modify, and turns that list back into xml.

```csharp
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

For values with `&`, `<` or `"`, write with escaping turned on:

```csharp
string safe = elements.ToXmlString(new XmlStringOptions { EscapeValues = true });
```

Each `XmlElement` has `Name`, `Value`, `Attributes` (name → value, `null` when the
element has none) and `Parent` (the parent element's name), in document order.
Add and remove elements with `AppendChild`, `InsertSibling` and `RemoveSubtree`,
which keep the list's structure right.

## Documentation

- [User guide](https://github.com/ranefattesingh/SimpleSerialization/blob/main/docs/guide.md)
- [API reference](https://github.com/ranefattesingh/SimpleSerialization/blob/main/docs/api-reference.md)
- [Known issues](https://github.com/ranefattesingh/SimpleSerialization/blob/main/docs/known-issues.md)
- [Change log](https://github.com/ranefattesingh/SimpleSerialization/blob/main/CHANGELOG.md)

Every 1.x version is a drop-in update: existing code compiles and gives the same
results. License: MIT.
