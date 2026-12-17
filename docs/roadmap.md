# Roadmap

The package stays on **major version 1** for as long as changes are compatible. Every
1.x release must keep existing code compiling and behaving the same. (The publish
workflow refuses any version that does not start with `1.`.) Anything that would
break this is collected under [Candidates for 2.0](#candidates-for-20).

## Compatibility rules

A change is allowed in 1.x only if all of these hold:

1. **Source and binary compatible.** No public type, method, property, parameter or
   enum value is renamed, removed or has its type or visibility reduced.
   `AssemblyVersion` stays `1.0.0.0` so .NET Framework binding redirects keep working.
2. **Same output for input that works today.** If 1.0.4 returns a result for some
   input, the next version returns the same result: the same list contents from
   `ToList`, the same string from `ToXmlString`, including the `> <` spacing.
3. **Fixes only where 1.0.4 throws.** A bug fix may turn an exception into a correct
   result. It may not change a result that 1.0.4 returned without an error. Those
   changes must be **opt-in**, through a new overload or an options object.
4. **No new name may hide or be hidden by an existing one.** For example, a
   `ToList(this string)` extension would clash with LINQ's `ToList()` on
   `string`, and an extension named `RemoveAt` on `List<XmlElement>` would never
   run, because the instance method wins.

These rules are checked by the build, not by memory:

| Guard rail | What it catches |
|---|---|
| **Package validation** (`EnablePackageValidation`, baseline 1.0.4, in the csproj) | `dotnet pack` fails if any 1.0.4 public API is missing or changed (rule 1). |
| **Golden tests** (`ToXmlStringTests`) | The exact 1.0.4 output text (rule 2). |
| **Known-issue tests** (`KnownIssuesTests`) | Each 1.0.4 quirk that is kept by default (rules 2 and 3). |
| **Public API tests** (`PublicApiTests`) | Signatures, parameter names, enum values, `AssemblyVersion`, and rule 4. |
| **Options tests** (`OptionsTests`) | A new options object gives exactly the 1.0.4 list and text, on 300 random documents. |

Before 1.1.0 was prepared, the new build was also compared with the published 1.0.4
DLL. 80,000 random documents were run with random edits, on both targets: same lists,
same output text, same exceptions and messages. The only difference is that a second
write of the same list now works.

---

## 1.1.0 — done (not yet released)

Everything below is in the working tree and covered by tests. See the
[change log](../CHANGELOG.md).

**Fixes** (only inputs that used to throw or crash):

- [x] A list can be written any number of times, also from several threads (issue 1).
- [x] `ToList` is iterative: no stack overflow on deep documents (issue 9).
- [x] `ToList` uses O(n) memory instead of O(n × depth).
- [x] `ToXmlDocument` parses the xml once instead of twice.

**Opt-in features** (new overloads and members only):

- [x] `XmlListOptions` (`IncludeNonElementNodes`, `IncludeMixedText`) and
  `XmlStringOptions` (`EscapeValues`, `Formatting`, `WriteValueOfEmptyElements`,
  `Validate`), and `XmlOutputFormatting` (`SpaceBetweenElements`, `None`, `Indented`).
- [x] New `ElementType` members `Comment`, `CData`, `ProcessingInstruction`,
  `DocumentType`, `Text`. Only the options produce them.
- [x] `NoOfChildren` and `ElementType` readable; new `Depth` and `Path`.
- [x] Structure helpers `AppendChild`, `InsertSibling`, `RemoveSubtree`, `GetChildren`,
  `GetSubtree`, plus `Clone` and `SetAttribute`. New constructors `XmlElement(name)`
  and `XmlElement(name, value)`.
- [x] `ToList(XmlNode)`, `ToList(XDocument)`, `ToXDocument`, static `Parse(string)`.
- [x] `WriteTo(TextWriter / Stream)`, streaming when `Validate = false`.

**Packaging and project health:**

- [x] `netstandard2.0` target next to `net45`.
- [x] Package metadata moved from the nuspec into the csproj (single version source:
  `<Version>`). Fixes NU5128. Package README, repository and commit in the nuspec.
- [x] XML documentation file in the package, `.snupkg` symbols, Source Link,
  deterministic CI builds.
- [x] Package validation against 1.0.4.
- [x] `AssemblyFileVersion` / `AssemblyInformationalVersion` generated per release;
  `AssemblyVersion` stays `1.0.0.0`.
- [x] `LICENSE`, `CHANGELOG.md`, `CONTRIBUTING.md`, issue and pull request templates,
  Dependabot for GitHub Actions.

## Possible later 1.x work

Ideas that fit the rules. None is planned yet.

- A package icon (`<PackageIcon>`), once there is an image.
- Trusted Publishing on nuget.org instead of the `NUGET_API_KEY` secret (see
  [releasing](releasing.md#keyless-alternative)).
- A `Path`-based lookup helper, e.g. `list.FindByPath("/books/book[2]/title")`.
- Async `WriteToAsync` for streams.

## Candidates for 2.0

These would change behaviour or the API for existing callers, so they wait for a
major version. They are listed so they are not proposed for 1.x by accident.

- Renaming `Models.XmlElement` to avoid the clash with `System.Xml.XmlElement`.
- `Attributes` never `null` by default.
- Escaping values, writing comments/CDATA/mixed text, or no `> <` spacing **by
  default** (that is, the 1.1 options becoming the defaults).
- `ArgumentNullException` instead of `NullReferenceException` from the 1.0 methods (issue 11).
- `Parent` becoming an object reference, or removing `ElementType.Useless`.
- A tree model with mixed content as the default `ToList` result.
- Making `ToXmlString` / `ToXmlDocument` take `IEnumerable<XmlElement>` instead of
  `List<XmlElement>` (binary breaking).
- Dropping `net45` in favour of `net462` or later.
