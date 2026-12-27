# Roadmap

## Compatibility rules for 2.x

A 2.x release must keep code written for 2.0 compiling and giving the same results:

1. No public member is renamed, removed or changed. `AssemblyVersion` stays `2.0.0.0`.
2. The same input gives the same list and the same text. A fix may turn an exception into
   a correct result; any other change in results is opt-in.
3. No new name may hide or be hidden by a `List<T>` or LINQ method.

After 2.0.0 is on nuget.org, set `PackageValidationBaselineVersion` to `2.0.0` in the
csproj, so that `dotnet pack` checks rule 1.

## Later 2.x ideas

None is planned yet.

- A package icon, once there is an image.
- Trusted Publishing on nuget.org instead of the `NUGET_API_KEY` secret (see
  [releasing](releasing.md#keyless-alternative)).
