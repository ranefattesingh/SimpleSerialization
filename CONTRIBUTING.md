# Contributing

Thanks for helping. Bug reports, fixes, tests and documentation are all welcome.

## The one rule: no breaking changes in 2.x

Every 2.x release must keep existing code compiling **and** returning the same results.
Read the [compatibility rules](docs/roadmap.md#compatibility-rules-for-2x) before you
start. Put new behaviour behind a new method or an option, with the old behaviour as the
default.

## Building and testing

Any .NET SDK 8 or later.

```bash
dotnet test SimpleSerialization.sln -c Release      # Windows: .NET Framework 4.8 and .NET 10
dotnet test SimpleSerialization.sln -c Release -f net10.0   # Linux / macOS
dotnet pack src/SimpleSerialization/SimpleSerialization.csproj -c Release -o artifacts
```

See [docs/releasing.md](docs/releasing.md) for what each test file covers.

## Pull requests

1. Add or change tests with every behaviour change.
2. Update the docs that describe the behaviour (`docs/guide.md`,
   `docs/api-reference.md`) and add a line under *Unreleased* in `CHANGELOG.md`.
3. Add `///` documentation to every new public member. The build generates the XML
   documentation file, and missing comments show as warnings.
4. Keep the `net462` target building: no APIs newer than .NET Framework 4.6.2 and
   .NET Standard 2.0.

## Reporting a bug

Open an issue with the xml (shortened if you can), the code you ran, what you
expected and what happened, including the exception message. Please say which
package version and .NET version you use.
