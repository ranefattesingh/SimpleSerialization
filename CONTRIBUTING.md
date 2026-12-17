# Contributing

Thanks for helping. Bug reports, fixes, tests and documentation are all welcome.

## The one rule: no breaking changes in 1.x

`SimpleDataSerialization` is used as a drop-in package, so every 1.x release must keep
existing code compiling **and** returning the same results. Read the
[compatibility rules](docs/roadmap.md#compatibility-rules) before you start. In short:

- Do not rename, remove or change any public type, member, parameter or enum value.
- Do not change a result that the current version returns without an error. A fix may
  only turn an exception into a correct result.
- Put new behaviour behind a new overload or an option, with the old behaviour as the default.
- Ideas that would break this go to [Candidates for 2.0](docs/roadmap.md#candidates-for-20).

The build enforces most of this: `dotnet pack` fails if the public API differs from
1.0.4 (package validation), and the golden tests fail if the output text changes.

## Building and testing

Any .NET SDK 8 or later.

```bash
dotnet test SimpleSerialization.sln -c Release      # Windows: .NET Framework 4.8 and .NET 10
dotnet test SimpleSerialization.sln -c Release -f net10.0   # Linux / macOS
dotnet pack src/SimpleSerialization/SimpleSerialization.csproj -c Release -o artifacts
```

See [docs/releasing.md](docs/releasing.md) for what each test file covers.

## Pull requests

1. Add or change tests with every behaviour change:
   - a fix for input that used to throw: turn the matching test in
     `KnownIssuesTests.cs` around and update `docs/known-issues.md`;
   - a new option: test the option, and keep the default's test as it is.
2. Update the docs that describe the behaviour (`docs/guide.md`,
   `docs/api-reference.md`) and add a line under *Unreleased* in `CHANGELOG.md`.
3. Add `///` documentation to every new public member. The build generates the XML
   documentation file, and missing comments show as warnings.
4. Keep the `net45` target building: no APIs newer than .NET Framework 4.5 and
   .NET Standard 2.0.

## Reporting a bug

Open an issue with the xml (shortened if you can), the code you ran, what you
expected and what happened, including the exception message. Please say which
package version and .NET version you use.
