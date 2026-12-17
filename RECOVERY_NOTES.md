# Recovery notes

The original repository was deleted around 2024. This repository was rebuilt on
2026-12-17 from the five versions published to NuGet as `SimpleDataSerialization`
(1.0.0 – 1.0.4). Each release is one commit, tagged `v1.0.x`, dated when that
package was packed (Indian Standard Time, from the timestamps inside each .nupkg).

## Version map

| Tag    | Packed (IST)      | Code in the DLL                    | Release notes (from the nuspec)                                   |
|--------|-------------------|------------------------------------|-------------------------------------------------------------------|
| v1.0.0 | 2021-10-11 23:15  | first version                      | Initial release.                                                  |
| v1.0.1 | 2021-10-14 09:53  | changed: xml header check          | Fixed xml header when not passed.                                 |
| v1.0.2 | 2021-10-14 10:09  | **identical DLL to 1.0.1**         | Fixed xml spacing issue.                                          |
| v1.0.3 | 2021-10-14 10:21  | **identical DLL to 1.0.1**         | Added space between two xml elements                              |
| v1.0.4 | 2021-10-14 11:07  | changed: spacing, formatting, API  | Added space between two xml elements and improved xml formatting  |

1.0.2 and 1.0.3 ship exactly the same DLL as 1.0.1 (same SHA-256), so those
commits change only the nuspec and README. The spacing work described in their
release notes actually shipped in 1.0.4.

## Recovered exactly from the packages
- Namespaces, type, method, parameter and property names, visibility and enum values.
- All method logic, decompiled from the IL. Every package contains a **Debug**
  build, so the code maps closely to what was originally written, including all
  string literals.
- All assembly attributes (`Properties/AssemblyInfo.cs`), including the GUID.
- Each version's nuspec metadata (authors, copyright, tags, description, release
  notes, project URL), exactly as published.

## Facts from the package metadata
- Build paths recorded in the DLLs:
  - 1.0.0: `D:\Dev\SimpleSerialization\src\SimpleSerialization\`
  - 1.0.1–1.0.3: `D:\repos\IHP\src\SimpleSerialization\`
  - 1.0.4: `D:\Dev\SimpleSerialization\SimpleSerialization\`
- Packed with NuGet 5.11 on Windows 11.
- Project URL: https://github.com/ranefattesingh/SimpleSerialization/tree/main/src/SimpleSerialization

## Reconstructed (not in the packages — review these)
- `SimpleSerialization.csproj` is a new SDK-style project that builds with `dotnet`.
  The original was most likely a classic .NET Framework `.csproj`.
- `SimpleSerialization.sln`, `.gitignore`, `README.md` and the nuspec `<files>`
  section are new.
- Comments and local variable names: compiled code keeps neither, so these are new.
- In 1.0.4 `ToXmlString`, the original declared an `XmlDocument` that was never
  used; it has been left out. Behaviour is unchanged.
- Commit times are the package pack times, not the times the original commits were made.

## Not recoverable
- The original commits between releases, tests, sample projects, CI files, and any
  code that was never shipped in a package.

## Changes after the recovery (1.1.0, not yet released)
- The package metadata moved from `SimpleDataSerialization.nuspec` into the csproj, so
  the nuspec file was removed. Its values are unchanged, apart from the version and
  release notes; the old file is still in the history at tag `v1.0.4`.
- `AssemblyFileVersion` is now generated from the package version. `AssemblyVersion`
  stays `1.0.0.0`.
