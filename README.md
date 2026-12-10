<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="assets/banner-dark.svg">
    <img alt="Ninja.Sharp.OpenDb2: IBM Db2 for .NET, one API on Windows and Linux" src="assets/banner-light.svg" width="760">
  </picture>
</p>

<p align="center">
  <a href="https://github.com/thesharpninjas/Ninja.Sharp.OpenDb2/actions/workflows/ci.yml"><img alt="CI" src="https://github.com/thesharpninjas/Ninja.Sharp.OpenDb2/actions/workflows/ci.yml/badge.svg"></a>
  <a href="https://github.com/thesharpninjas/Ninja.Sharp.OpenDb2/actions/workflows/github-code-scanning/codeql"><img alt="CodeQL" src="https://github.com/thesharpninjas/Ninja.Sharp.OpenDb2/actions/workflows/github-code-scanning/codeql/badge.svg"></a>
  <a href="https://github.com/thesharpninjas/Ninja.Sharp.OpenDb2/actions/workflows/github-code-quality/codeql"><img alt="Code Quality" src="https://github.com/thesharpninjas/Ninja.Sharp.OpenDb2/actions/workflows/github-code-quality/codeql/badge.svg"></a>
  <a href="https://scorecard.dev/viewer/?uri=github.com/thesharpninjas/Ninja.Sharp.OpenDb2"><img alt="OpenSSF Scorecard" src="https://api.scorecard.dev/projects/github.com/thesharpninjas/Ninja.Sharp.OpenDb2/badge"></a>
  <a href="SECURITY.md"><img alt="Security policy" src="https://img.shields.io/badge/security-policy-brightgreen?logo=github"></a>
  <a href=".github/dependabot.yml"><img alt="Dependabot" src="https://img.shields.io/badge/dependabot-enabled-025E8C?logo=dependabot"></a>
  <br>
  <a href="https://www.nuget.org/packages/Ninja.Sharp.OpenDb2"><img alt="NuGet version" src="https://img.shields.io/nuget/v/Ninja.Sharp.OpenDb2?logo=nuget&label=NuGet"></a>
  <a href="https://www.nuget.org/packages/Ninja.Sharp.OpenDb2"><img alt="NuGet downloads" src="https://img.shields.io/nuget/dt/Ninja.Sharp.OpenDb2?logo=nuget&label=downloads"></a>
  <img alt=".NET 8 | 10" src="https://img.shields.io/badge/.NET-8%20%7C%2010-512BD4?logo=dotnet">
  <img alt="Platforms: Windows | Linux" src="https://img.shields.io/badge/platform-Windows%20%7C%20Linux-informational">
  <a href="LICENSE.txt"><img alt="License: MIT" src="https://img.shields.io/github/license/thesharpninjas/Ninja.Sharp.OpenDb2?color=yellow"></a>
  <br>
  <a href="https://github.com/thesharpninjas/Ninja.Sharp.OpenDb2/commits/main"><img alt="Last commit" src="https://img.shields.io/github/last-commit/thesharpninjas/Ninja.Sharp.OpenDb2"></a>
  <a href="https://github.com/thesharpninjas/Ninja.Sharp.OpenDb2/issues"><img alt="Open issues" src="https://img.shields.io/github/issues/thesharpninjas/Ninja.Sharp.OpenDb2"></a>
  <a href="https://github.com/thesharpninjas/Ninja.Sharp.OpenDb2/pulls"><img alt="Open pull requests" src="https://img.shields.io/github/issues-pr/thesharpninjas/Ninja.Sharp.OpenDb2"></a>
  <a href="https://github.com/thesharpninjas/Ninja.Sharp.OpenDb2/stargazers"><img alt="GitHub stars" src="https://img.shields.io/github/stars/thesharpninjas/Ninja.Sharp.OpenDb2?style=social"></a>
</p>

**Ninja.Sharp.OpenDb2** is a lightweight .NET library for IBM Db2.
It puts the native ADO.NET drivers (OleDb on Windows, IBM.Data.Db2 on Linux) behind one small set of testable interfaces, so the same code runs on both operating systems, plugs into dependency injection, and can be unit-tested without a database.

## Contents

- [Features](#features)
- [Requirements](#requirements)
- [Installation](#installation)
- [Quick start](#quick-start)
- [Connection strings](#connection-strings)
- [Usage](#usage)
- [Parameters and data types](#parameters-and-data-types)
- [Connection lifetime](#connection-lifetime)
- [Unit testing your code](#unit-testing-your-code)
- [Error handling](#error-handling)
- [IBM driver version and Db2 Connect licensing](#ibm-driver-version-and-db2-connect-licensing)
- [Architecture](#architecture)
- [Building from source](#building-from-source)
- [Contributing, security and license](#contributing-security-and-license)

## Features

- **One API on Windows and Linux.** `IDb2Connection`, `IDb2Command` and `IDb2Transaction` hide the provider differences; the right driver is picked at startup.
- **Cross-platform data types.** The `Db2Type` enum is mapped to the native OleDb or IBM.Data.Db2 type at runtime, with no `#if` or OS checks in your code.
- **Dependency injection first.** One call registers a scoped connection in `IServiceCollection`.
- **Testable by design.** Every abstraction is an interface, easy to mock with Moq or any other library.
- **Fails fast.** Unsupported platforms and invalid arguments are reported at startup with clear exceptions.
- **Production-ready package.** Nullable annotations, XML documentation, SourceLink, a symbols package, and API compatibility checks on every build.

## Requirements

| | Windows | Linux |
|---|---|---|
| .NET | 8 or later | 8 or later |
| Driver | `System.Data.OleDb` (included) | `Net.IBM.Data.Db2-lnx` (included) |
| Machine prerequisites | IBM OLE DB provider (`IBMDADB2`), installed with the IBM Data Server Driver or Client, matching the bitness of your process | None: the IBM CLI driver ships inside the NuGet package |

The package targets **.NET 10** (LTS) and **.NET 8** (LTS). .NET 9 applications use the .NET 8 build; .NET 11 and later use the .NET 10 build.

> [!IMPORTANT]
> **macOS is not supported.** The package ships only the Linux IBM driver. `AddDb2Services` throws `NotSupportedException` on macOS, so the problem shows up at startup rather than on the first query.

## Installation

```shell
dotnet add package Ninja.Sharp.OpenDb2
```

## Quick start

**1. Register the connection** (for example in `Program.cs`). The OS is detected automatically:

```csharp
using OpenDb2.Services;

builder.Services.AddDb2Services(builder.Configuration.GetConnectionString("Db2")!);
```

**2. Inject `IDb2Connection` and use it:**

```csharp
using System.Data;
using OpenDb2.Enums;
using OpenDb2.Interfaces;

public sealed class CustomerRepository(IDb2Connection connection)
{
    public async Task<string?> GetCustomerName(int id, CancellationToken cancellationToken = default)
    {
        await connection.Open(cancellationToken);

        using var cmd = connection.CreateCommand(
            "SELECT NAME FROM CUSTOMERS WHERE ID = ?", CommandType.Text);
        cmd.AddParam("ID", Db2Type.Integer, id);

        await using var reader = await cmd.ExecuteReader(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? reader.GetString(0) : null;
    }
}
```

That's it: the same code runs on Windows (OleDb) and Linux (IBM.Data.Db2).

## Connection strings

The connection string is passed to the underlying driver unchanged, so its format depends on the platform.

**Windows (OleDb):**

```text
Provider=IBMDADB2;Database=SAMPLE;Hostname=db2.example.com;Protocol=TCPIP;Port=50000;Uid=app_user;Pwd=<secret>;
```

**Linux (IBM.Data.Db2):**

```text
Server=db2.example.com:50000;Database=SAMPLE;UID=app_user;PWD=<secret>;
```

If the same application is deployed on both systems, keep one connection string per environment in configuration. Store credentials in a secret store (user secrets, environment variables, Azure Key Vault, …), never in source control.

## Usage

### Registration options

| Method | Registers | Use when |
|---|---|---|
| `AddDb2Services(connectionString)` | `IWinDb2Connection` on Windows, `ILnxDb2Connection` on Linux, plus `IDb2Connection` | The application runs on more than one OS (recommended) |
| `AddWinDb2Services(connectionString)` | `IWinDb2Connection` and `IDb2Connection` | The application runs only on Windows |
| `AddLnxDb2Services(connectionString)` | `ILnxDb2Connection` and `IDb2Connection` | The application runs only on Linux |

- The connection is **scoped**: each DI scope (typically one HTTP request) gets its own instance, and `IDb2Connection` resolves to the same instance as the platform interface.
- Registrations are idempotent: calling a method twice does not add duplicates.
- The optional `IConfiguration` argument is reserved for future use and can be omitted.

### Stored procedure with output parameter

```csharp
public async Task<string?> UpdateCustomer(string code, decimal amount, CancellationToken cancellationToken = default)
{
    await connection.Open(cancellationToken);

    using var cmd = connection.CreateCommand("MYSCHEMA.UPDATE_CUSTOMER", CommandType.StoredProcedure);

    cmd.AddParam("CODE", Db2Type.VarChar, 10, code);
    cmd.AddParam("AMOUNT", Db2Type.Decimal, precision: 10, scale: 2, value: amount);
    cmd.AddParam("RESULT", Db2Type.VarChar, 250, ParameterDirection.Output);

    await cmd.ExecuteNonQuery(cancellationToken);

    return cmd.ReadParam("RESULT") as string;
}
```

### Reading rows

```csharp
public async Task<List<string>> GetCustomerNames(CancellationToken cancellationToken = default)
{
    await connection.Open(cancellationToken);

    using var cmd = connection.CreateCommand("SELECT NAME FROM CUSTOMERS", CommandType.Text);
    await using var reader = await cmd.ExecuteReader(cancellationToken);

    var names = new List<string>();
    var nameOrdinal = reader.GetOrdinal("NAME");

    while (await reader.ReadAsync(cancellationToken))
    {
        names.Add(reader.GetString(nameOrdinal));
    }

    return names;
}
```

### Transactions and data adapters

Pass the transaction to `CreateCommand` so the command takes part in it, then commit or roll back explicitly.
A transaction that is disposed without being committed is rolled back.

```csharp
public async Task<DataTable> LoadAndMarkOrders(CancellationToken cancellationToken = default)
{
    await connection.Open(cancellationToken);

    using var transaction = connection.BeginTransaction();

    try
    {
        var orders = new DataTable();

        using (var select = connection.CreateCommand("SELECT * FROM ORDERS WHERE STATUS = 'NEW'", CommandType.Text, transaction))
        using (var adapter = select.CreateDataAdapter())
        {
            adapter.Fill(orders);
        }

        using (var update = connection.CreateCommand("UPDATE ORDERS SET STATUS = 'READ' WHERE STATUS = 'NEW'", CommandType.Text, transaction))
        {
            await update.ExecuteNonQuery(cancellationToken);
        }

        transaction.Commit();
        return orders;
    }
    catch
    {
        transaction.Rollback();
        throw;
    }
}
```

### Platform-specific APIs

When an application targets a single OS, it can inject `IWinDb2Connection` or `ILnxDb2Connection` instead.
Their commands accept the native type enums (`WinDb2Type`, `LnxDb2Type`) in addition to `Db2Type`, which is useful for provider types without a cross-platform equivalent:

```csharp
public sealed class LegacyRepository(IWinDb2Connection connection)
{
    public async Task Save(string text)
    {
        await connection.Open();

        using var cmd = connection.CreateCommand("INSERT INTO NOTES (BODY) VALUES (?)", CommandType.Text);
        cmd.AddParam("BODY", WinDb2Type.VarWChar, text);

        await cmd.ExecuteNonQuery();
    }
}
```

The Linux API is identical, with `ILnxDb2Connection`, `ILnxDb2Command` and `LnxDb2Type`.

## Parameters and data types

### Adding parameters

| Overload | Purpose |
|---|---|
| `AddParam(name, value)` | Input parameter; the driver infers the type |
| `AddParam(name, Db2Type, value)` | Input parameter with an explicit type |
| `AddParam(name, Db2Type, size, value)` | Input parameter with type and size (strings, binaries) |
| `AddParam(name, Db2Type, size, direction)` | Output, input/output or return-value parameter |
| `AddParam(name, Db2Type, precision, scale, value)` | `Decimal` / `Numeric` input parameter (extension method) |

- Pass `null` or `DBNull.Value` for SQL `NULL`.
- Read output values after execution with `ReadParam(name)`.
- **Always use parameters for values.** `commandText` is sent to the database as is: never concatenate user input into it.

> [!NOTE]
> **Parameter order on Windows.** OleDb binds parameters **by position**, not by name. Add them in the same order as the `?` placeholders in the SQL text, or as the arguments of the stored procedure. Names are still used by `ReadParam`.

The precision/scale overload is an extension method in `OpenDb2.Interfaces`. It works with the built-in drivers, which implement `IDb2PrecisionCommand`; a custom `IDb2Command` that does not implement it throws `NotSupportedException`.

### Type mapping

| `Db2Type` | Windows (`OleDbType`) | Linux (`DB2Type`) |
|---|---|---|
| `SmallInt` | `SmallInt` | `SmallInt` |
| `Integer` | `Integer` | `Integer` |
| `BigInt` | `BigInt` | `BigInt` |
| `Real` | `Single` | `Real` |
| `Double` | `Double` | `Double` |
| `Decimal` | `Decimal` | `Decimal` |
| `Numeric` | `Numeric` | `Numeric` |
| `Char` | `Char` | `Char` |
| `VarChar` | `VarChar` | `VarChar` |
| `LongVarChar` | `LongVarChar` | `LongVarChar` |
| `Binary` | `Binary` | `Binary` |
| `VarBinary` | `VarBinary` | `VarBinary` |
| `LongVarBinary` | `LongVarBinary` | `LongVarBinary` |
| `Date` | `DBDate` | `Date` |
| `Time` | `DBTime` | `Time` |
| `Timestamp` | `DBTimeStamp` | `Timestamp` |
| `Clob` | `LongVarWChar` | `Clob` |
| `Blob` | `LongVarBinary` | `Blob` |
| `Xml` | `LongVarWChar` | `Xml` |
| `Boolean` | `Boolean` | `Boolean` |

## Connection lifetime

- The connection is **owned by the DI container** and disposed when the scope ends.
  Do **not** wrap an injected connection in `using`: it is shared by every service in the scope, and any later use would throw `ObjectDisposedException`.
- Call `Open` before use. It is safe to call it more than once: on an open connection it does nothing, so every service sharing the scoped connection can simply call it. A broken connection is reopened. The connection is closed when it is disposed.
- Commands, readers, adapters and transactions you create are yours: dispose them.

> [!NOTE]
> **Async methods run synchronously.** Neither System.Data.OleDb nor IBM.Data.Db2 implements true asynchronous I/O, so `Open`, `ExecuteNonQuery` and `ExecuteReader` complete on the calling thread even though they return a `Task`. They are safe to `await`, but they do not free the thread while the database works.

## Unit testing your code

Because your code depends only on interfaces, it can be tested without Db2. With [Moq](https://github.com/devlooped/moq):

```csharp
var command = new Mock<IDb2Command>();
command.Setup(c => c.ExecuteNonQuery(It.IsAny<CancellationToken>())).ReturnsAsync(1);
command.Setup(c => c.ReadParam("RESULT")).Returns("OK");
command.As<IDb2PrecisionCommand>(); // needed only if the code uses the precision/scale overload

var connection = new Mock<IDb2Connection>();
connection
    .Setup(c => c.CreateCommand("MYSCHEMA.UPDATE_CUSTOMER", CommandType.StoredProcedure))
    .Returns(command.Object);

var repository = new CustomerRepository(connection.Object);

Assert.Equal("OK", await repository.UpdateCustomer("C001", 10.5m));
command.Verify(c => c.AddParam("CODE", Db2Type.VarChar, 10, "C001"));
```

## Error handling

| Exception | When |
|---|---|
| `NotSupportedException` | `AddDb2Services` on macOS or another unsupported OS; precision/scale overload on a custom command without `IDb2PrecisionCommand` |
| `PlatformNotSupportedException` | Resolving `IWinDb2Connection` on Linux, or `ILnxDb2Connection` on Windows |
| `ArgumentNullException` / `ArgumentException` | `null` service collection, blank connection string, `null` transaction, or a transaction created by the other driver |
| `InvalidOperationException` | A transaction that belongs to another connection, or that was already committed or rolled back |
| `ObjectDisposedException` | Using a connection, command or transaction after it has been disposed |
| `OleDbException` / `DB2Exception` | Errors reported by Db2 or the driver (SQL errors, network, authentication, licensing) |

## IBM driver version and Db2 Connect licensing

> [!WARNING]
> This section applies to **Linux** only. On Windows the library uses the IBM OLE DB provider installed on the machine.

The package depends on `Net.IBM.Data.Db2-lnx` **8.0.0.200 or later**, and by default your application gets 8.0.0.200.
That version ships the Db2 **11.5** CLI client, which works with existing Db2 Connect licenses.

From 8.0.0.400 on, IBM ships the Db2 **12.1** client, which accepts only a **Db2 Connect 12.1** license. With an older license every connection fails with:

```text
SQL1598N  An attempt to connect to the database server failed because of a licensing problem.  SQLSTATE=42968
```

If a Db2 Connect 12.1 license is active (for example on the server, through `db2connectactivate`), you can use a newer driver by referencing it in your application; NuGet then picks your version:

```xml
<PackageReference Include="Net.IBM.Data.Db2-lnx" Version="10.0.0.400" />
```

Driver 10.0.0.x requires .NET 10; on .NET 8 and 9 use 9.0.0.x (also a 12.1 client). The library's CI runs the test suite against the newest driver as well.

## Architecture

```mermaid
flowchart LR
    App["Your code"] --> I["IDb2Connection<br/>IDb2Command<br/>IDb2Transaction"]
    I --> Base["Db2ConnectionBase<br/>Db2CommandBase<br/>Db2TransactionBase"]
    Base --> Win["WinDb2* (Windows)"]
    Base --> Lnx["LnxDb2* (Linux)"]
    Win --> OleDb["System.Data.OleDb<br/>IBM OLE DB provider"]
    Lnx --> Ibm["IBM.Data.Db2<br/>IBM CLI driver"]
```

| Abstraction | Shared logic | Windows | Linux |
|---|---|---|---|
| `IDb2Connection` | `Db2ConnectionBase` | `WinDb2Connection` | `LnxDb2Connection` |
| `IDb2Command` | `Db2CommandBase` | `WinDb2Command` | `LnxDb2Command` |
| `IDb2Transaction` | `Db2TransactionBase` | `WinDb2Transaction` | `LnxDb2Transaction` |

`ServiceRegistration` provides the `AddDb2Services`, `AddWinDb2Services` and `AddLnxDb2Services` extension methods, and `Db2TypeMapper` converts `Db2Type` to the native types.

## Building from source

Prerequisites: the .NET 10 SDK (pinned in `global.json`) and the .NET 8 and 9 runtimes for the tests.

```shell
dotnet build src/Ninja.Sharp.OpenDb2.sln -c Release
dotnet test --solution src/Ninja.Sharp.OpenDb2.sln -c Release
```

Windows-only tests are skipped on Linux and vice versa; CI runs both, plus CodeQL and OpenSSF Scorecard analysis.
See [CONTRIBUTING.md](CONTRIBUTING.md) for coverage, conventions and the release process.

## Contributing, security and license

- **Contributing:** issues and pull requests are welcome. Read [CONTRIBUTING.md](CONTRIBUTING.md) first, and see [CHANGELOG.md](CHANGELOG.md) for the history of changes.
- **Security:** please report vulnerabilities privately, as described in [SECURITY.md](SECURITY.md). Do not open a public issue.
- **License:** released under the [MIT License](LICENSE.txt).

<sub>IBM, Db2 and Db2 Connect are trademarks of International Business Machines Corporation. This project is not affiliated with or endorsed by IBM.</sub>
