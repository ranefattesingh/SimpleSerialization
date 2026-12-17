## What this changes

<!-- One or two sentences. Link the issue if there is one. -->

## Checklist

- [ ] No breaking change: existing calls compile and return the same results ([rules](../docs/roadmap.md#compatibility-rules)).
- [ ] New behaviour is opt-in (new overload or option), with tests.
- [ ] Fixes for input that used to throw: matching `KnownIssuesTests` test and `docs/known-issues.md` updated.
- [ ] Docs updated (`docs/guide.md`, `docs/api-reference.md`) and a line under *Unreleased* in `CHANGELOG.md`.
- [ ] `dotnet test` and `dotnet pack` pass locally.
