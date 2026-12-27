# Known issues

The issues listed for 1.x are fixed in 2.0. For 1.x, see
[the 1.1.0 list](https://github.com/ranefattesingh/SimpleSerialization/blob/v1.1.0/docs/known-issues.md).

Limits of 2.0:

- **Descendants stay in the list after `Remove`.** They are not written, but a search such
  as `list.Any(e => e.Name == "title")` still finds them. Use `RemoveSubtree` to remove both.
- **Whitespace between tags is lost by `Parse`** and by a normally loaded `XmlDocument`,
  also between inline elements: `<b>a</b> <i>b</i>`. Load the document with
  `PreserveWhitespace = true` if it matters.
- **An element listed on its own may lack namespace declarations** that are on its
  ancestors. Writing it then throws `XmlException` for an undeclared prefix.
