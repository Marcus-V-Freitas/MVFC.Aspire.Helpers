# MVFC.Aspire.Helpers.Db2

> 🇧🇷 [Leia em Português](README.pt-BR.md)

[![CI](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml)
[![codecov](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers/branch/main/graph/badge.svg)](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers)
[![License](https://img.shields.io/badge/license-Apache--2.0-blue)](../../LICENSE)
![Platform](https://img.shields.io/badge/.NET-9%20%7C%2010%20%7C%2011-blue)
![NuGet Version](https://img.shields.io/nuget/v/MVFC.Aspire.Helpers.Db2)
![NuGet Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.Db2)

Helper for integrating **IBM Db2 Community Edition** (`icr.io/db2_community/db2:12.1.6.0`) in .NET Aspire projects, with explicit license acceptance and a log-based setup health check.

## Motivation

Running IBM Db2 in a container presents two common pain points:

- TCP port `50000` can open before the instance and database finish initializing, causing premature connection failures.
- Depending on the native IBM .NET driver inside an Aspire helper introduces heavy platform-specific dependencies.

`MVFC.Aspire.Helpers.Db2` solves both cleanly:

- `AddDb2(...)` enforces the 8-character Db2 database name limit and explicit `AcceptLicense()`.
- A custom `Db2SetupHealthCheck` watches container logs for `"Setup has completed."` — the same signal used by Testcontainers for .NET — without requiring the native driver in the AppHost.
- `project.WithReference(db2)` injects a `Net.IBM.Data.Db2`-compatible connection string.

## Features

- Enforces explicit `AcceptLicense()` before startup (`BeforeStartEvent`).
- Validates database name length (`<= 8` characters).
- Log-based readiness health check (`"Setup has completed."`) with zero native driver dependency.
- Restarts the log watcher automatically if logs end unexpectedly before setup completes.
- Configures `--privileged` as required by the IBM Db2 image.
- Supports persistent databases via `WithDataVolume(...)` mapped to `/database`.

## Compatible Images

- `icr.io/db2_community/db2:12.1.6.0` (`amd64`, `s390x` — no native ARM64 image, ~1.6 GB compressed)

## Installation

```sh
dotnet add package MVFC.Aspire.Helpers.Db2
dotnet add package Aspire.Hosting.Dotnet --version 17.0.2
```

Examples using `AddDotnetProject` target a .NET 10/11 AppHost on Aspire 17. For .NET 9 AppHosts, keep Aspire 13.6.5, omit `Aspire.Hosting.Dotnet` 17 and use `AddProject<Projects.MyApi>("api")`.

## Quick Aspire usage (AppHost)

```csharp
using Aspire.Hosting;
using MVFC.Aspire.Helpers.Db2;

var builder = DistributedApplication.CreateBuilder(args);

var db2 = builder.AddDb2("db2", database: "ORDERS")
    .AcceptLicense()
    .WithCredentials("your-password")
    .WithDataVolume("db2-data");

builder.AddDotnetProject("api", "../MyApi/MyApi.csproj")
    .WithReference(db2)
    .WaitFor(db2);

await builder.Build().RunAsync();
```

## Consumer usage (`Net.IBM.Data.Db2`)

```csharp
var connectionString = configuration.GetConnectionString("db2");
using var connection = new DB2Connection(connectionString);
await connection.OpenAsync();
```

## Provisioning diagram

```mermaid
sequenceDiagram
    participant Aspire as .NET Aspire
    participant Db2 as IBM Db2 Container
    participant App as Consumer

    Aspire->>Aspire: BeforeStartEvent validates AcceptLicense()
    Aspire->>Db2: Start container (--privileged)
    Db2->>Db2: Initialize instance db2inst1 and database
    Aspire->>Db2: Watch container logs for "Setup has completed."
    Db2-->>Aspire: Ready message logged (Healthy)
    Aspire->>App: Start consumer with Db2 connection string (WaitFor)
```

## `AddDb2` parameters

| Parameter | Type | Default | Description |
| --- | --- | --- | --- |
| `name` | `string` | — | Resource name in the AppHost. |
| `database` | `string` | — | Database name created at startup (max 8 characters). |
| `port` | `int?` | `null` | Optional host port mapped to container port `50000`. |

## Fluent methods

| Method | Description |
| --- | --- |
| `AcceptLicense()` | Records acceptance of the IBM Db2 Community Edition terms (`LICENSE=accept`). |
| `WithCredentials(password)` | Sets the password for the `db2inst1` instance user. |
| `WithDataVolume(volumeName)` | Persists databases at `/database` to avoid re-initializing on later runs. |
| `WithReference(db2)` | Injects `ConnectionStrings:<name>` into a consumer. |

## Connection string format

```text
Server=<host>:<port>;Database=ORDERS;UID=db2inst1;PWD=<password>;
```

## Important notices

- **Privileged container**: Db2 requires `--privileged`, which grants broad access to the host. Some corporate environments forbid privileged containers.
- **No redistribution**: this package only references `icr.io/db2_community/db2`. Users pull the image directly from IBM.
- **CI usage**: non-production license terms for CI are unconfirmed. Keep Db2 integration tests out of CI until confirmed.
- **Architecture & size**: `amd64` and `s390x` only (~1.6 GB compressed).
- **Pending live Docker verification**: confirm whether `"Setup has completed."` is also logged on subsequent runs when reusing a `WithDataVolume` volume.

## Requirements

- .NET 9, 10, or 11
- Aspire.Hosting 13.6.5 (.NET 9) or 17.0.2 (.NET 10/11)
- Docker running locally with `--privileged` support

## License

Apache-2.0
