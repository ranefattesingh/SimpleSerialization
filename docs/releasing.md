# Building and releasing

## Local build

Requires any recent .NET SDK (8 or later). The `net462` target builds on Windows,
Linux and macOS through the `Microsoft.NETFramework.ReferenceAssemblies` package.

```bash
dotnet build -c Release src/SimpleSerialization/SimpleSerialization.csproj
dotnet pack  -c Release src/SimpleSerialization/SimpleSerialization.csproj -o artifacts
```

All package metadata (id, version, release notes, authors, license) is in
`src/SimpleSerialization/SimpleSerialization.csproj`. `<Version>` there is the only
place the version is set. The package holds `lib/net462` and `lib/netstandard2.0`, each
with its XML documentation file, and `src/SimpleSerialization/PACKAGE.md` as the
nuget.org README (its links must be absolute). A `.snupkg` symbol package is made next
to it.

`dotnet pack` also runs **package validation**: it fails if the two targets differ in
public API. After 2.0.0 is on nuget.org, set `PackageValidationBaselineVersion` in the
csproj to `2.0.0`, so that it also fails if a 2.x release breaks the 2.0.0 API.

## Tests

```bash
dotnet test SimpleSerialization.sln -c Release
```

The xUnit project `tests/SimpleSerialization.Tests` runs every test twice: on
**.NET Framework 4.8** (`net48`, needs Windows) and on **.NET 10** (`net10.0`).
On .NET Framework the tests use the `net462` DLL, on .NET 10 the `netstandard2.0` DLL:
the same assets consumers get. On Linux or macOS run
`dotnet test -f net10.0`.

| File | What it checks |
|---|---|
| `ReadingTests.cs` | Entries, parents, paths, options and the different inputs. |
| `WritingTests.cs` | Exact output text, escaping, formatting, validation, streaming, deep documents. |
| `EditingTests.cs` | Plain `List<T>` edits, moving, and the helper methods. |
| `FeatureTests.cs` | `Load`, stream encodings, `FindByPath`, typed values, `WriteToAsync`. |
| `AlternativesTests.cs` | XPath, the index, typed values in other formats, streaming. |
| `RandomDocumentTests.cs` | 1,000 random documents round trip, and random edits match the same edits on an `XmlDocument`. |
| `DocumentationTests.cs` | The examples in the guide and README, with their documented output. |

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
   `2.0.1`) and `<PackageReleaseNotes>`. Leave `AssemblyVersion` in
   `Properties/AssemblyInfo.cs` at `2.0.0.0`.
3. Commit and push to `main`, and wait for CI to pass.
4. Tag that commit and push the tag:

   ```bash
   git tag v2.0.0
   git push origin v2.0.0
   ```

5. Watch the *Publish to NuGet* run under the *Actions* tab. nuget.org takes a few
   minutes to index the new version before it shows in searches.

### Safety checks in `publish.yml`

- **Tag must match the csproj.** `v2.0.1` with `<Version>2.0.0</Version>` fails before
  anything is built.
- **Major version 2 only.** Any version not starting with `2.` is refused, to catch mistakes.
  Release 1.x fixes from a branch made from the tag `v1.1.0`, which has the workflow for 1.x.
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
