# Contributing

Bug reports and pull requests are welcome. Please open an issue before you start on a larger change.

**Never post real payment data.** Replace names, IBANs and references in example files first.

## Build and test

You need the .NET 10 SDK or later, and the .NET 8 runtime for the tests.

```
dotnet build
dotnet test
dotnet format --verify-no-changes
```

CI runs the same checks on Linux and Windows. Warnings are errors.

## Guidelines

- The libraries depend on nothing but .NET. Packages are fine in tests and benchmarks.
- Amounts are always `decimal`.
- Take element names from the official schemas in `schemas`, and SEPA rules from the implementation guidelines of the
  European Payments Council. Mention the source in the pull request.
- Keep the public API small. Everything public has an XML comment.
- Use only well-known example IBANs in tests, or generate them. See `ExampleIbans` and `IbanGenerator`.
- Commit messages follow [Conventional Commits](https://www.conventionalcommits.org), for example
  `fix(camt053): accept entries without a date`.

## Add a built-in rule

1. Add a code to `Pain001RuleCodes` or `Camt053RuleCodes`. Published codes never change their meaning.
2. Add the rule in the `Rules` folder and register it: in `BuiltInRules` for pain.001, in
   `Camt053Validator.Create` for camt.053.
3. Test it with valid and invalid messages.
4. Add it to the table in `README.md` and to `CHANGELOG.md`.

## Release

For maintainers:

1. In `CHANGELOG.md`, move the changes from *Unreleased* to a section for the new version.
2. Set `VersionPrefix` in `src/Directory.Build.props` to the same version, and merge both to `main`.
3. Push a tag such as `v0.1.0` on that commit. The release workflow tests, packs and publishes to NuGet. It needs the
   repository secret `NUGET_API_KEY`.
