# Contributing to Ninja.Sharp.OpenDb2

Thank you for taking the time to contribute! This guide explains how to propose changes, how the repository is organized, and how releases are made.

## Ways to contribute

- **Report a bug** or **request a feature** by [opening an issue](https://github.com/thesharpninjas/Ninja.Sharp.OpenDb2/issues/new/choose). Please search existing issues first.
- **Improve the documentation**: fixes to the README, XML comments and examples are always welcome.
- **Submit code** through a pull request, as described below.

Security vulnerabilities must **not** be reported in public issues: follow [SECURITY.md](SECURITY.md).

## Development setup

Prerequisites:

- .NET 10 SDK (the feature band is pinned in [`global.json`](global.json)).
- .NET 8 and .NET 9 runtimes, to run the tests on every target framework.
- Windows or Linux. A Db2 server is **not** needed: the tests do not connect to a database.
- On Linux, the Linux-only tests load the IBM native driver: install `libxml2` (Ubuntu 24.04 or Debian 12; Ubuntu 26.04 lacks `libxml2.so.2`) and run them with `LD_LIBRARY_PATH=src/Ninja.Sharp.OpenDb2.Tests/bin/Release/net10.0/clidriver/lib` (one folder per target framework).

Build and test:

```shell
dotnet build src/Ninja.Sharp.OpenDb2.sln -c Release
dotnet test --solution src/Ninja.Sharp.OpenDb2.sln -c Release
```

Code coverage (Cobertura):

```shell
dotnet test --solution src/Ninja.Sharp.OpenDb2.sln --coverage --coverage-output-format cobertura
```

Windows-only tests (OleDb driver) are skipped on Linux and Linux-only tests are skipped on Windows; CI runs both.

## Pull request workflow

1. Fork the repository and create a branch from `develop` (`feature/<short-name>` or `fix/<short-name>`).
2. Make your change, with tests and documentation.
3. Make sure `dotnet build` reports **no warnings** and all tests pass.
4. Add an entry under the unreleased version in [CHANGELOG.md](CHANGELOG.md).
5. Open a pull request against `develop` and fill in the template.

Every pull request runs:

| Check | Workflow |
|---|---|
| Build and tests on Windows and Linux, with coverage and API compatibility validation | [`ci.yml`](.github/workflows/ci.yml) |
| Tests against the newest IBM Linux driver | [`ci.yml`](.github/workflows/ci.yml) |
| CodeQL security analysis and GitHub Code Quality | GitHub default setup (Settings, Code security) |

OpenSSF Scorecard ([`scorecard.yml`](.github/workflows/scorecard.yml)) runs on `main` and weekly. Dependabot ([`dependabot.yml`](.github/dependabot.yml)) proposes dependency and GitHub Actions updates.

## Coding guidelines

- **No warnings.** CI treats warnings as errors; the analyzers and code style rules are configured in [`.editorconfig`](.editorconfig) and [`Directory.Build.props`](Directory.Build.props).
- **Shared logic goes in the base classes.** `Db2ConnectionBase`, `Db2CommandBase` and `Db2TransactionBase` hold the common behavior; the `Windows` and `Linux` driver classes contain only provider-specific code.
- **Document the public API.** Every public member needs XML comments, including the exceptions it throws.
- **Keep the API compatible.** The build validates the public API against the last published version (`PackageValidationBaselineVersion`). Breaking changes are allowed only in a major version and must be discussed in an issue first.
- **Test every change.** Test shared logic with the fake provider in `Fakes`; use `[WindowsOnlyFact]` and `[LinuxOnlyFact]` only for code that needs a native driver (`OleDbCommand` needs Windows, `DB2Connection` needs Linux; the IBM command and parameter types work on any OS).
- **Extending the public interfaces.** Adding a member to `IDb2Command` or `IDb2Connection` breaks implementations outside the library. In a minor version, add an optional interface implemented by the base classes plus an extension method, as done for `IDb2PrecisionCommand` and `IDb2ExtendedCommand`.
- **Mind the IBM driver version.** `Net.IBM.Data.Db2-lnx` is deliberately kept at 8.0.0.200 for Db2 Connect licensing reasons: see the comment in [`Directory.Packages.props`](Directory.Packages.props) before changing it.

## Repository layout

| Path | Contents |
|---|---|
| `src/Ninja.Sharp.OpenDb2/Drivers` | `Db2*Base` classes and the `Windows` (OleDb) and `Linux` (IBM.Data.Db2) drivers |
| `src/Ninja.Sharp.OpenDb2/Interfaces` | Public interfaces and extension methods |
| `src/Ninja.Sharp.OpenDb2/Enums`, `Utilities` | Data types, type mapping, OS detection |
| `src/Ninja.Sharp.OpenDb2/Services` | Dependency injection registration |
| `src/Ninja.Sharp.OpenDb2/PACKAGE.md` | README shown on nuget.org (Markdown only, absolute links) |
| `src/Ninja.Sharp.OpenDb2.Tests` | xUnit v3 tests; `Fakes` holds an in-memory ADO.NET provider used to test the base classes on any OS |
| `assets` | Logo and banner used by the README |
| `Directory.Build.props`, `Directory.Packages.props` | Shared build settings and all package versions |

When you change something shown in both `README.md` and `PACKAGE.md` (for example the quick start), update both.

## Release process (maintainers)

1. Update `Version`, `AssemblyVersion`, `FileVersion` and `InformationalVersion` in `src/Ninja.Sharp.OpenDb2/Ninja.Sharp.OpenDb2.csproj`, following [Semantic Versioning](https://semver.org/).
2. In `CHANGELOG.md`, move the unreleased entries under the new version and add the release date.
3. Merge `develop` into `main`, tag the merge commit (`vX.Y.Z`) and create a GitHub release.
4. Publish the `.nupkg` and `.snupkg` produced by the CI run on the tagged commit.
5. Set `PackageValidationBaselineVersion` to the version just published.

## Code of conduct

Be respectful and constructive. Harassment or abusive behavior is not tolerated in issues, pull requests or discussions.
