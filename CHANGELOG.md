# Changelog

All notable changes to this project are documented in this file.
The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the project follows [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [1.4.0] - 2026-12-11

### Added
- `ExecuteScalar()` and `ExecuteScalar<T>()` extension methods: first column of the first row, converted to `T` (invariant culture, `default` for SQL `NULL`, `DateOnly`/`TimeOnly` for Db2 dates and times).
- `SetCommandTimeout` / `GetCommandTimeout` extension methods (the provider default is 30 seconds).
- `BeginTransaction(IsolationLevel)` on `IDb2Connection` (extension method) and on both platform connections.
- `GetDbConnection()` extension method returning the underlying `DbConnection`, for example to use Dapper.
- `IDb2ExtendedCommand` and `IDb2ExtendedConnection` optional interfaces backing the new extension methods, implemented by both drivers. They keep existing custom implementations of `IDb2Command` and `IDb2Connection` compatible.
- Configuration-based registration: `AddDb2Services(configuration, name = "Db2")`, and the same for `AddWinDb2Services` and `AddLnxDb2Services`. A missing connection string fails at startup with `InvalidOperationException`.
- `Db2Type.Graphic`, `VarGraphic`, `LongVarGraphic` and `DbClob` (mapped to the Unicode string types on Windows).
- `AddParam(name, Db2Type, precision, scale, value)` extension method for `Decimal`/`Numeric` parameters, backed by the new `IDb2PrecisionCommand` capability implemented by both drivers.
- Public abstract base classes `Db2ConnectionBase<,,>`, `Db2CommandBase<>` and `Db2TransactionBase<>` shared by the Windows and Linux drivers.
- XML documentation file, symbols package (`.snupkg`) and SourceLink in the NuGet package.
- Package validation against the last published version (`dotnet pack` fails on breaking API changes).
- Dedicated NuGet README, richer package metadata (title, description, tags).
- Documentation: rewritten README (quick start, connection strings, unit testing, error handling, licensing notes, third-party licenses), `CONTRIBUTING.md`, `SECURITY.md`, issue and pull request templates, project logo.
- Repository tooling: CI on Windows and Linux on every branch (including the newest IBM driver), OpenSSF Scorecard, Dependabot, central package management, shared build settings and `.editorconfig`.

### Changed
- Target frameworks: `net10.0` (primary) and `net8.0`. .NET 9 applications use the `net8.0` build and .NET 11+ applications use the `net10.0` build.
- Registration methods use `TryAdd` semantics: calling them twice no longer registers duplicates.
- The `IConfiguration` argument of the registration methods is now optional, and the package depends on `Microsoft.Extensions.Configuration.Abstractions` instead of `Microsoft.Extensions.Configuration`.
- `AddParam` values and `ReadParam` results are annotated as nullable.
- `CreateCommand(..., transaction)` with a transaction from another driver now throws `ArgumentException` (previously `InvalidOperationException`).
- Dependencies updated to the latest patch for each target framework.
- Tests no longer reference `Microsoft.NET.Test.Sdk` and `xunit.runner.visualstudio`: they run only on Microsoft.Testing.Platform, which also removes `Microsoft.TestPlatform.TestHost` (reported vulnerable in issue #6).
- `Net.IBM.Data.Db2-lnx` stays at 8.0.0.200 (Db2 11.5 client) as a minimum on every target framework, as in 1.3.2: newer drivers ship the Db2 12.1 client and fail with SQL1598N unless a Db2 Connect 12.1 license is active. Applications with that license can reference a newer driver directly; see the README.

### Fixed
- Linux requirements documented: the IBM driver needs `libxml2.so.2` (missing from the .NET container images and from Ubuntu 26.04) and `LD_LIBRARY_PATH` pointing to `clidriver/lib`. CI pins Ubuntu 24.04 and installs `libxml2`.
- `Open` on a connection that is already open no longer throws `InvalidOperationException`: it does nothing, so several services can share the scoped connection and each call `Open`. A broken connection is closed and reopened.
- `AddDb2Services` on macOS now fails at startup with `NotSupportedException`: the package ships only the Linux IBM driver, so macOS never worked.
- Resolving a connection on an unsupported OS throws `PlatformNotSupportedException` with a clear message.
- Disposing a connection could leak the provider connection if closing it threw.
- `CreateCommand(..., transaction)` now validates the transaction (null, foreign connection, already completed) before creating the provider command.
- `Db2TypeMapper` no longer validates its tables in a static constructor, which would have made the type permanently unusable on failure.

### Removed
- `net9.0` and `net11.0` builds (covered by the `net8.0` and `net10.0` builds, see above).

## [1.3.2]

- Pinned `Net.IBM.Data.Db2-lnx` to 8.0.0.200 on all target frameworks.

## [1.3.1]

- `CreateCommand` and `BeginTransaction` promoted to `IDb2Connection`; `IDb2Connection` registered in dependency injection.

## [1.3.0] and earlier

See the [GitHub releases](https://github.com/thesharpninjas/Ninja.Sharp.OpenDb2/releases) and the git history.
