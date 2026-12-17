# Changelog

All notable changes to the `SimpleDataSerialization` NuGet package. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses
[Semantic Versioning](https://semver.org/). Every 1.x release is a drop-in update:
see the [compatibility rules](docs/roadmap.md#compatibility-rules).

## [1.1.0] — Unreleased

Existing calls compile and behave as in 1.0.4. The only results that change are for
inputs that used to throw or crash. All new behaviour is opt-in.

### Fixed

- A list can be written with `ToXmlString` / `ToXmlDocument` any number of times,
  also from several threads at once. 1.0.4 changed hidden state on the entries, so a
  second call threw `XmlException: There are multiple root elements`
  ([issue 1](docs/known-issues.md#1-a-list-can-be-serialized-only-once)). The first
  call's output is unchanged.
- `ToList` no longer crashes the process with a stack overflow on documents nested
  more than about 5,000 levels ([issue 9](docs/known-issues.md#9-very-deep-documents-crash-the-process)).
- `ToList` uses O(n) memory instead of O(n × depth).
- `ToXmlDocument` parses the xml once instead of twice.

### Added

- `XmlStringOptions` for the new `ToXmlString`, `ToXmlDocument`, `ToXDocument` and
  `WriteTo` overloads: `EscapeValues` (issue 2), `Formatting` (`SpaceBetweenElements`,
  `None`, `Indented`; issue 10), `WriteValueOfEmptyElements` (issue 6) and `Validate`.
  These overloads accept any `IEnumerable<XmlElement>`.
- `XmlListOptions` for the new `ToList` and `Parse` overloads: `IncludeNonElementNodes`
  keeps comments, CDATA, processing instructions and the DOCTYPE (issue 3);
  `IncludeMixedText` keeps text next to child elements and whitespace (issues 4, 5).
- `ElementType` members `Comment`, `CData`, `ProcessingInstruction`, `DocumentType`
  and `Text`, produced only with `XmlListOptions`.
- Structure helpers on `List<XmlElement>`: `AppendChild`, `InsertSibling`,
  `RemoveSubtree`, `GetChildren`, `GetSubtree` (issue 7); `Clone`; and
  `SetAttribute` on `XmlElement` (issue 8).
- `XmlElement` constructors `XmlElement(name)` and `XmlElement(name, value)`.
- `XmlElement.NoOfChildren` and `XmlElement.ElementType` can now be read. New
  read-only `Depth` and `Path` (such as `/books/book[2]/title`).
- `ToList(XmlNode)` for an element's subtree, `ToList(XDocument)`, `ToXDocument()`,
  and a static `SerializationExtensions.Parse(string)`.
- `WriteTo(TextWriter)` and `WriteTo(Stream)`, streaming when `Validate` is `false`.
- A `netstandard2.0` build next to `net45`, so .NET Core / .NET 5+ projects no longer
  get the NU1701 compatibility warning.
- XML documentation (IntelliSense), a symbols package (`.snupkg`) and Source Link.

### Changed

- Packages are built in Release mode; 1.0.x contained Debug builds.
- `AssemblyFileVersion` follows the package version. `AssemblyVersion` stays
  `1.0.0.0`, so no binding redirects are needed.
- The package now declares a framework reference to `System.Xml.Linq` for `net45`,
  used by the `XDocument` methods.

## [1.0.4] — 2021-10-14

- Added space between two xml elements and improved xml formatting.

## [1.0.3] — 2021-10-14

- Added space between two xml elements. (Same DLL as 1.0.1; the change shipped in 1.0.4.)

## [1.0.2] — 2021-10-14

- Fixed xml spacing issue. (Same DLL as 1.0.1; the change shipped in 1.0.4.)

## [1.0.1] — 2021-10-14

- Fixed xml header when not passed.

## [1.0.0] — 2021-10-11

- Initial release.

[1.1.0]: https://github.com/ranefattesingh/SimpleSerialization/compare/v1.0.4...HEAD
[1.0.4]: https://github.com/ranefattesingh/SimpleSerialization/compare/v1.0.3...v1.0.4
[1.0.3]: https://github.com/ranefattesingh/SimpleSerialization/compare/v1.0.2...v1.0.3
[1.0.2]: https://github.com/ranefattesingh/SimpleSerialization/compare/v1.0.1...v1.0.2
[1.0.1]: https://github.com/ranefattesingh/SimpleSerialization/compare/v1.0.0...v1.0.1
[1.0.0]: https://github.com/ranefattesingh/SimpleSerialization/releases/tag/v1.0.0
