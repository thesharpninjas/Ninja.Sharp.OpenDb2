# Ninja.Sharp.OpenDb2

[![NuGet](https://img.shields.io/nuget/v/Ninja.Sharp.OpenDb2?logo=nuget&label=NuGet)](https://www.nuget.org/packages/Ninja.Sharp.OpenDb2)
[![.NET 8 | 10](https://img.shields.io/badge/.NET-8%20%7C%2010-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![Platforms](https://img.shields.io/badge/platform-Windows%20%7C%20Linux-informational)](https://github.com/thesharpninjas/Ninja.Sharp.OpenDb2#requirements)
[![License: MIT](https://img.shields.io/badge/license-MIT-yellow)](https://github.com/thesharpninjas/Ninja.Sharp.OpenDb2/blob/main/LICENSE.txt)

A lightweight .NET library for **IBM Db2**: one testable API on Windows (OleDb) and Linux (IBM.Data.Db2), designed for dependency injection.

## Features

- One set of interfaces (`IDb2Connection`, `IDb2Command`, `IDb2Transaction`) on Windows and Linux.
- Cross-platform `Db2Type` enum, mapped to the native driver types at runtime.
- One-line registration in `IServiceCollection` from configuration, with the right driver chosen at startup.
- Scalar queries, command timeouts, transaction isolation levels, and access to the underlying connection for Dapper.
- Easy to mock in unit tests.
- Targets .NET 10 and .NET 8 (also used by .NET 9 applications).

## Quick start

```csharp
using OpenDb2.Services;

builder.Services.AddDb2Services(builder.Configuration); // reads ConnectionStrings:Db2
```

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

        return await cmd.ExecuteScalar<string>(cancellationToken);
    }
}
```

## Requirements

- **Windows:** the IBM OLE DB provider (`IBMDADB2`) must be installed on the machine.
- **Linux:** the IBM CLI driver ships with the `Net.IBM.Data.Db2-lnx` dependency. Install `libxml2` (`libxml2.so.2`, not included in the .NET container images) and add the `clidriver/lib` output folder to `LD_LIBRARY_PATH`. Ubuntu 26.04 is not supported by the IBM driver yet.
- **macOS** is not supported.

**Db2 Connect licensing (Linux).** By default the package uses `Net.IBM.Data.Db2-lnx` 8.0.0.200 (Db2 11.5 client). Newer IBM drivers (8.0.0.400 and later) ship the Db2 12.1 client and fail with `SQL1598N` unless a Db2 Connect 12.1 license is active. If you have one, reference a newer driver directly in your application. [Details](https://github.com/thesharpninjas/Ninja.Sharp.OpenDb2#ibm-driver-version-and-db2-connect-licensing)

**Third-party licenses.** This library is MIT-licensed; its Microsoft dependencies are MIT too. The `Net.IBM.Data.Db2-lnx` dependency is proprietary IBM software under the IBM International Program License Agreement: NuGet asks you to accept it on install, and it is separate from the Db2 Connect license. [Details](https://github.com/thesharpninjas/Ninja.Sharp.OpenDb2#third-party-licenses)

## Documentation

Full documentation, examples, type mapping and error handling: [github.com/thesharpninjas/Ninja.Sharp.OpenDb2](https://github.com/thesharpninjas/Ninja.Sharp.OpenDb2#readme)

- [Changelog](https://github.com/thesharpninjas/Ninja.Sharp.OpenDb2/blob/main/CHANGELOG.md)
- [Report an issue](https://github.com/thesharpninjas/Ninja.Sharp.OpenDb2/issues)
- [Security policy](https://github.com/thesharpninjas/Ninja.Sharp.OpenDb2/blob/main/SECURITY.md)

IBM, Db2 and Db2 Connect are trademarks of International Business Machines Corporation. This project is not affiliated with IBM.
