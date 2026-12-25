# MVFC.Aspire.Helpers.Solace

> 🇧🇷 [Leia em Português](README.pt-BR.md)

[![CI](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml)
[![codecov](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers/branch/main/graph/badge.svg)](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers)
[![License](https://img.shields.io/badge/license-Apache--2.0-blue)](../../LICENSE)
![Platform](https://img.shields.io/badge/.NET-9%20%7C%2010%20%7C%2011-blue)
![NuGet Version](https://img.shields.io/nuget/v/MVFC.Aspire.Helpers.Solace)
![NuGet Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.Solace)

Helper for integrating **Solace Event Broker (Standard)** (`solace/solace-pubsub-standard:10.26.0`) in .NET Aspire projects, with automatic provisioning of durable queues and topic subscriptions via SEMP v2.

## Motivation

Running Solace Event Broker locally usually requires:

- Remembering mandatory Docker flags (`--shm-size=1g`, `--ulimit nofile=2448:1048576`).
- Waiting for guaranteed messaging readiness on port `5550`.
- Calling SEMP v2 endpoints to create queues and topic subscriptions after startup.
- Distinguishing HTTP `400` duplicate responses from real configuration errors.

`MVFC.Aspire.Helpers.Solace` wraps this into a fluent API:

- `AddSolace(...)` configures the broker with required shared memory, file descriptor limits, and health check.
- `WithQueues(...)` declares durable queues and topic subscriptions provisioned automatically via SEMP v2.
- `WithCredentials(...)` sets the `admin` management password.
- `project.WithReference(solace)` injects the SMF messaging address (`tcp://host:port`).

## Features

- Configures `--shm-size=1g` and `--ulimit nofile=2448:1048576` automatically.
- Health check on `/health-check/guaranteed-active` (port `5550`).
- Provisions non-exclusive durable queues and wildcard topic subscriptions (e.g. `orders/>`) via SEMP v2.
- Idempotent provisioning: ignores HTTP `400` responses containing `ALREADY_EXISTS`.
- Supports persistent broker storage via `WithDataVolume(...)` mapped to `/var/lib/solace`.
- Supports both `amd64` and `arm64`.

## Compatible Images

- `solace/solace-pubsub-standard:10.26.0` (`amd64`, `arm64`)

## Installation

```sh
dotnet add package MVFC.Aspire.Helpers.Solace
dotnet add package Aspire.Hosting.Dotnet --version 17.0.2
```

Examples using `AddDotnetProject` target a .NET 10/11 AppHost on Aspire 17. For .NET 9 AppHosts, keep Aspire 13.6.5, omit `Aspire.Hosting.Dotnet` 17 and use `AddProject<Projects.MyApi>("api")`.

## Quick Aspire usage (AppHost)

```csharp
using Aspire.Hosting;
using MVFC.Aspire.Helpers.Solace;

var builder = DistributedApplication.CreateBuilder(args);

var solace = builder.AddSolace("solace")
    .WithCredentials("admin")
    .WithQueues(new SolaceQueueConfig("orders-in", "orders/>"))
    .WithDataVolume("solace-data");

builder.AddDotnetProject("api", "../MyApi/MyApi.csproj")
    .WithReference(solace)
    .WaitFor(solace);

await builder.Build().RunAsync();
```

## Consumer usage (Solclient)

```csharp
ContextFactory.Instance.Init(new ContextFactoryProperties
{
    SolClientLogLevel = SolLogLevel.Warning
});

using var context = ContextFactory.Instance.CreateContext(new ContextProperties(), null);
using var session = context.CreateSession(new SessionProperties
{
    Host = configuration.GetConnectionString("solace"),
    VPNName = "default",
    UserName = "default",
}, (_, args) => args.Message.Dispose(), (_, _) => { });

if (session.Connect() != ReturnCode.SOLCLIENT_OK)
    throw new InvalidOperationException("Solace connection failed.");
```

## Provisioning diagram

```mermaid
sequenceDiagram
    participant Aspire as .NET Aspire
    participant Solace as Solace Broker
    participant App as Consumer

    Aspire->>Solace: Start container (--shm-size=1g, --ulimit nofile=2448:1048576)
    Solace-->>Aspire: /health-check/guaranteed-active returns healthy
    Aspire->>Solace: POST /SEMP/v2/config/msgVpns/default/queues (Basic auth)
    Aspire->>Solace: POST .../queues/{name}/subscriptions
    Aspire->>App: Start consumer with tcp://host:port (WaitFor)
```

## `AddSolace` parameters

| Parameter | Type | Default | Description |
| --- | --- | --- | --- |
| `name` | `string` | — | Resource name in the AppHost. |
| `smfPort` | `int?` | `null` | Optional host port mapped to SMF port `55555`. |
| `sempPort` | `int?` | `null` | Optional host port mapped to SEMP v2 port `8080`. |

## Fluent methods

| Method | Description |
| --- | --- |
| `WithCredentials(password)` | Sets the password for the `admin` management user. |
| `WithQueues(queues...)` | Declares durable queues and their topic subscriptions in the `default` message VPN. |
| `WithDataVolume(volumeName)` | Persists broker configuration and messages at `/var/lib/solace`. |
| `WithReference(solace)` | Injects `ConnectionStrings:<name>` containing `tcp://<host>:<port>`. |

## `SolaceQueueConfig`

| Parameter | Type | Description |
| --- | --- | --- |
| `Name` | `string` | Queue name created in the `default` message VPN. |
| `Topics` | `IReadOnlyList<string>` | Topic subscriptions (wildcards such as `orders/>` are supported). |

## Connection string format

```text
tcp://<host>:<port>
```

## Important notices

- **Resource usage**: allocate ~2 CPUs and ~3.4 GB RAM for the Solace broker container.
- **License**: review the [Solace Non-Production Software License](https://solace.com/non-production-software-license) before running integration tests in CI.
- **Pending live Docker verification**: confirm the exact `ALREADY_EXISTS` error payload, passwordless `default` user login, and `/var/lib/solace` volume permissions (UID `1000001`).

## Requirements

- .NET 9, 10, or 11
- Aspire.Hosting 13.6.5 (.NET 9) or 17.0.2 (.NET 10/11)
- Docker running locally

## License

Apache-2.0
