# Building and releasing

## Local build

Requires any recent .NET SDK (8 or later). The `net45` target builds on Windows,
Linux and macOS through the `Microsoft.NETFramework.ReferenceAssemblies` package.

```bash
dotnet build -c Release src/SimpleSerialization/SimpleSerialization.csproj
dotnet pack  -c Release src/SimpleSerialization/SimpleSerialization.csproj -o artifacts
```

All package metadata (id, version, release notes, authors, license) is in
`src/SimpleSerialization/SimpleSerialization.csproj`. `<Version>` there is the only
place the version is set. The package holds `lib/net45` and `lib/netstandard2.0`, each
with its XML documentation file, and `src/SimpleSerialization/PACKAGE.md` as the
nuget.org README (its links must be absolute). A `.snupkg` symbol package is made next
to it.

`dotnet pack` also runs **package validation**: it downloads the published 1.0.4
package from nuget.org and fails if any public API from it is missing or changed. To
pack offline, add `-p:EnablePackageValidation=false`, but never for a release.

## Tests

```bash
dotnet test SimpleSerialization.sln -c Release
```

The xUnit project `tests/SimpleSerialization.Tests` runs every test twice: on
**.NET Framework 4.8** (`net48`, needs Windows) and on **.NET 10** (`net10.0`).
On .NET Framework the tests use the `net45` DLL, on .NET 10 the `netstandard2.0` DLL:
the same assets consumers get. On Linux or macOS run
`dotnet test -f net10.0`.

| File | What it checks |
|---|---|
| `ToListTests.cs` | Entry order, names, values, attributes, parents, entity decoding, namespaces; the document is not changed. |
| `ToXmlStringTests.cs` | **Golden tests:** the exact 1.0.4 output text, plus `ToXmlDocument`. A failure here means existing users would get different output. |
| `EditingTests.cs` | Every edit the user guide calls supported, the README and guide examples, lists built by hand. |
| `RoundTripTests.cs` | Read → write → read gives an equivalent document, including 300 random documents from a fixed seed. |
| `KnownIssuesTests.cs` | Pins each defect in [known-issues.md](known-issues.md). When a fix lands, change its test in the same commit. |
| `PublicApiTests.cs` | Every 1.0.4 public type, member, signature, parameter name and enum value still exists, and `AssemblyVersion` is still `1.0.0.0`, and that new names do not clash with `List<T>` or LINQ. |
| `OptionsTests.cs` | The 1.1 options, inputs and outputs. A new options object must give exactly the 1.0.4 list and text. |
| `EditingHelpersTests.cs` | `AppendChild`, `InsertSibling`, `RemoveSubtree`, `GetChildren`, `GetSubtree`, `Clone`, `SetAttribute`. |
| `GuideExamplesTests.cs` | Every 1.1 example in the guide and the package README, with its documented output. |

When you change behaviour on purpose, update the test **and** the matching docs
in the same change. A golden or public-API test failing for any other reason
means the change would break users of 1.x.

## GitHub Actions

| Workflow | Trigger | What it does |
|---|---|---|
| `.github/workflows/ci.yml` | Push to `main`, every pull request | Restore, build (Release), run the tests, pack (with package validation), and upload the test results and packages as build artifacts. |
| `.github/workflows/publish.yml` | Push of a tag `v*.*.*` | Checks the tag against the csproj version, builds, runs the tests, packs (with package validation), pushes the `.nupkg` and `.snupkg` to nuget.org, and creates a GitHub release with the packages attached. Nothing is published if a test fails. |

### One-time setup

1. **Create a NuGet API key.** On nuget.org go to *API Keys → Create*, choose scope
   **Push** (or *Push only new package versions*), and use the glob pattern
   `SimpleDataSerialization`. Keys expire, at most after 365 days: note the date.
2. **Add the secret.** In the GitHub repository go to *Settings → Secrets and variables →
   Actions → New repository secret*. Name it `NUGET_API_KEY` and paste the key.
3. **(Optional) Require approval.** `publish.yml` runs in the environment `nuget`.
   GitHub creates it on the first run. Under *Settings → Environments → nuget* you
   can add required reviewers, so every release waits for a click before it is pushed.
   You can also move the secret into that environment so only approved runs can read it.

### Releasing a version

1. Make the change, update the docs, and move the *Unreleased* notes in `CHANGELOG.md`
   under the new version. Add a line to the release notes in `README.md`.
2. In `src/SimpleSerialization/SimpleSerialization.csproj`, set `<Version>` (for example
   `1.1.1`) and `<PackageReleaseNotes>`. Leave `AssemblyVersion` in
   `Properties/AssemblyInfo.cs` at `1.0.0.0`.
3. Commit and push to `main`, and wait for CI to pass.
4. Tag that commit and push the tag:

   ```bash
   git tag v1.1.0
   git push origin v1.1.0
   ```

5. Watch the *Publish to NuGet* run under the *Actions* tab. nuget.org takes a few
   minutes to index the new version before it shows in searches.

### Safety checks in `publish.yml`

- **Tag must match the csproj.** `v1.1.1` with `<Version>1.1.0</Version>` fails before
  anything is built.
- **Major version 1 only.** Any version not starting with `1.` is refused, because
  the package stays on 1.x without breaking changes. Remove that check on purpose
  if this ever changes.
- **`--skip-duplicate`.** Re-running the workflow for a version that is already on
  nuget.org does not fail. nuget.org never allows a version to be replaced, so to
  fix a bad release, publish the next patch version and unlist the bad one on nuget.org.

### Troubleshooting

| Symptom | Cause / fix |
|---|---|
| `Tag vX does not match csproj version Y` | Update `<Version>` in the csproj, commit, delete and recreate the tag (`git tag -d vX; git push origin :refs/tags/vX`). |
| `403 Forbidden` on push | API key expired, wrong scope, or its glob does not include `SimpleDataSerialization`. Make a new key and update the secret. |
| `409 Conflict` | The version already exists. Bump the version. |
| `gh release create` fails with "already exists" | A release with that tag was made by hand. Delete it or skip the step. The package is already pushed. |

### Keyless alternative

nuget.org also supports *Trusted Publishing*: GitHub Actions gets a short-lived key
through OIDC, so no long-lived `NUGET_API_KEY` secret is needed. To switch, set up a
trusted publishing policy for this repository and workflow on nuget.org, then
replace the API-key secret with the login step described in the NuGet
documentation (it needs `permissions: id-token: write`).
