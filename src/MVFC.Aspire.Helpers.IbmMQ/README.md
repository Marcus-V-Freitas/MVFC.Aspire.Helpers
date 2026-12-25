# MVFC.Aspire.Helpers.IbmMQ

> 🇧🇷 [Leia em Português](README.pt-BR.md)

[![CI](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml)
[![codecov](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers/branch/main/graph/badge.svg)](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers)
[![License](https://img.shields.io/badge/license-Apache--2.0-blue)](../../LICENSE)
![Platform](https://img.shields.io/badge/.NET-9%20%7C%2010%20%7C%2011-blue)
![NuGet Version](https://img.shields.io/nuget/v/MVFC.Aspire.Helpers.IbmMQ)
![NuGet Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.IbmMQ)

Helper for integrating **IBM MQ** (`icr.io/ibm-messaging/mq:9.4.5.1-r1`) in .NET Aspire projects, with automatic local queue creation, `mqclient` authorization records, and optional backout queues.

## Motivation

Configuring IBM MQ locally requires:

- Writing MQSC scripts (`DEFINE QLOCAL`, `SET AUTHREC`, `ALTER QLOCAL`) by hand.
- Granting permissions to the `mqclient` group for every queue outside `DEV.**`.
- Handling the deprecated `MQ_APP_PASSWORD` environment variable via `/run/secrets/mqAppPassword`.
- Ensuring every developer explicitly accepts the IBM license before startup.

`MVFC.Aspire.Helpers.IbmMQ` streamlines this into a fluent API:

- `AddIbmMQ(...)` registers the queue manager and enforces explicit license acceptance.
- `AcceptLicense()` records that the AppHost author accepts the IBM terms.
- `WithQueues(...)` generates a validated MQSC script with `PUT`, `GET`, `INQ`, and `BROWSE` permissions.
- `project.WithReference(mq)` injects the formatted connection string for `IBMMQDotnetClient`.

## Features

- Enforces explicit `AcceptLicense()` before startup (`BeforeStartEvent`).
- Generates validated MQSC scripts (`20-aspire.mqsc`), preventing MQSC injection.
- Automatically grants `mqclient` group permissions on every declared queue and backout queue.
- Supports per-queue backout queues (`BOQNAME` / `BOTHRESH`).
- Mounts the `app` user password as `/run/secrets/mqAppPassword`.
- Health check backed by the Prometheus `/metrics` endpoint on port `9157`.
- Supports persistent storage with `WithDataVolume(...)` mapped to `/mnt/mqm`.

## Compatible Images

- `icr.io/ibm-messaging/mq:9.4.5.1-r1` (`amd64`, `s390x`, `ppc64le` — no native ARM64 image)

## Installation

```sh
dotnet add package MVFC.Aspire.Helpers.IbmMQ
dotnet add package Aspire.Hosting.Dotnet --version 17.0.2
```

Examples using `AddDotnetProject` target a .NET 10/11 AppHost on Aspire 17. For .NET 9 AppHosts, keep Aspire 13.6.5, omit `Aspire.Hosting.Dotnet` 17 and use `AddProject<Projects.MyApi>("api")`.

## Quick Aspire usage (AppHost)

```csharp
using Aspire.Hosting;
using MVFC.Aspire.Helpers.IbmMQ;

var builder = DistributedApplication.CreateBuilder(args);

var mq = builder.AddIbmMQ("mq", queueManager: "QM1")
    .AcceptLicense()
    .WithCredentials("your-password")
    .WithQueues(
        new IbmMQQueueConfig("ORDERS.IN", BackoutQueue: "ORDERS.BACKOUT", BackoutThreshold: 3),
        new IbmMQQueueConfig("ORDERS.OUT"))
    .WithDataVolume("mq-data");

builder.AddDotnetProject("api", "../MyApi/MyApi.csproj")
    .WithReference(mq)
    .WaitFor(mq);

await builder.Build().RunAsync();
```

## Consumer usage (IBMMQDotnetClient)

```csharp
var parts = new DbConnectionStringBuilder
{
    ConnectionString = configuration.GetConnectionString("mq")
};

var properties = new Hashtable
{
    [MQC.TRANSPORT_PROPERTY] = MQC.TRANSPORT_MQSERIES_MANAGED,
    [MQC.HOST_NAME_PROPERTY] = parts["Host"],
    [MQC.PORT_PROPERTY] = int.Parse((string)parts["Port"], CultureInfo.InvariantCulture),
    [MQC.CHANNEL_PROPERTY] = parts["Channel"],
    [MQC.USER_ID_PROPERTY] = parts["Username"],
    [MQC.PASSWORD_PROPERTY] = parts["Password"],
};

using var queueManager = new MQQueueManager((string)parts["QueueManager"], properties);
using var queue = queueManager.AccessQueue("ORDERS.IN", MQC.MQOO_OUTPUT);
var message = new MQMessage { CharacterSet = MQC.CODESET_UTF, Format = MQC.MQFMT_STRING };
message.WriteString("{\"orderId\":1}");
queue.Put(message);
```

## Provisioning diagram

```mermaid
sequenceDiagram
    participant Aspire as .NET Aspire
    participant MQ as IBM MQ Container
    participant App as Consumer

    Aspire->>Aspire: BeforeStartEvent validates AcceptLicense()
    Aspire->>Aspire: Writes /run/secrets/mqAppPassword and /etc/mqm/20-aspire.mqsc
    Aspire->>MQ: Start container (icr.io/ibm-messaging/mq:9.4.5.1-r1)
    MQ->>MQ: Create queue manager and execute 20-aspire.mqsc
    MQ-->>Aspire: /metrics endpoint returns healthy
    Aspire->>App: Start consumer with connection string (WaitFor)
```

## `AddIbmMQ` parameters

| Parameter | Type | Default | Description |
| --- | --- | --- | --- |
| `name` | `string` | — | Resource name in the AppHost. |
| `queueManager` | `string` | `"QM1"` | Queue manager name (`MQ_QMGR_NAME`). |
| `port` | `int?` | `null` | Optional host port mapped to MQ listener port `1414`. |

## Fluent methods

| Method | Description |
| --- | --- |
| `AcceptLicense()` | Records acceptance of the IBM MQ Advanced for Developers license (`LICENSE=accept`). |
| `WithCredentials(password)` | Sets the password for the `app` user. |
| `WithQueues(queues...)` | Declares local queues and optional backout queues. |
| `WithDataVolume(volumeName)` | Persists queue manager data at `/mnt/mqm`. |
| `WithReference(mq)` | Injects `ConnectionStrings:<name>` into a consumer. |

## `IbmMQQueueConfig`

| Parameter | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | — | Valid IBM MQ queue name (1–48 chars: ASCII alphanumeric, `.`, `_`, `/`, `%`). |
| `BackoutQueue` | `string?` | `null` | Optional backout queue (`BOQNAME`) created alongside the queue. |
| `BackoutThreshold` | `int` | `3` | Rollback threshold (`BOTHRESH`); must be at least `1` when a backout queue is set. |

## Connection string format

```text
Host=<host>;Port=<port>;QueueManager=QM1;Channel=DEV.APP.SVRCONN;Username=app;Password=<password>
```

## Important notices

- **No redistribution**: this package only references `icr.io/ibm-messaging/mq`. Users pull the image directly from IBM. Inspect the embedded license with `LICENSE=view`.
- **CI usage**: the IBM license permits internal development and unit testing on a developer machine; CI usage is not explicitly covered. Keep IBM MQ integration tests out of CI until confirmed.
- **Usage telemetry**: deployment and usage metrics are enabled by default in the IBM MQ image. See [how to disable usage metrics](http://ibm.biz/mq-usage-metrics).
- **Backout queue vs. DLQ**: IBM MQ's dead-letter queue is queue-manager-wide; per-queue poison-message handling uses `BackoutQueue` and is driven by the client.
- **Volume changes**: MQSC runs when the queue manager is created; changes to queues may not apply when reusing an existing data volume.
- **Pending live Docker verification**: confirm `/run/secrets/mqAppPassword` loading and `/metrics` readiness ordering against a real container before publishing.

## Requirements

- .NET 9, 10, or 11
- Aspire.Hosting 13.6.5 (.NET 9) or 17.0.2 (.NET 10/11)
- Docker running locally (`amd64` / emulation on Apple Silicon)

## License

Apache-2.0
