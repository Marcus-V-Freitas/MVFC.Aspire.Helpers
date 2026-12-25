# MVFC.Aspire.Helpers.GcpBigtable

> 🇧🇷 [Leia em Português](README.pt-BR.md)

[![CI](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml)
[![codecov](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers/branch/main/graph/badge.svg)](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers)
[![License](https://img.shields.io/badge/license-Apache--2.0-blue)](../../LICENSE)
![Platform](https://img.shields.io/badge/.NET-9%20%7C%2010%20%7C%2011-blue)
![NuGet Version](https://img.shields.io/nuget/v/MVFC.Aspire.Helpers.GcpBigtable)
![NuGet Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.GcpBigtable)

Google Cloud Bigtable emulator integration for .NET Aspire, with additive table provisioning and repeatable binary seeds.

## Motivation

Local Bigtable clients need an emulator endpoint, tables and column families before application startup. This helper declares those requirements in the AppHost and exposes an explicit initialization wait for consumers that require seeded data.

## Overview

- `AddGcpBigtable` registers the official emulator and a TCP health check.
- `WithBigtableConfigs` creates missing tables and adds missing column families. Existing families and data are preserved.
- `WithDataSeed` writes binary row keys, qualifiers and values in batches of up to 100 rows.
- `WithReference` injects the SDK environment variable and named connection string.
- `WaitForInitialization` blocks consumer startup until transport readiness, provisioning and seed completion.

## Compatible Images

The default is `gcr.io/google.com/cloudsdktool/google-cloud-cli:emulators`, pinned to the digest in [BigtableDefaults.cs](BigtableDefaults.cs). The emulator listens on container port `8086`. Linux containers are required. Override the image with `WithDockerImage(image, tag)`; changing the tag clears the default digest. A digest identifies the image; it does not guarantee security or support.

## Project Structure

- [Models](Models): table and seed declarations for tables and binary seed cells.
- [Resources](Resources): Aspire container and connection expression.
- [Processors](Processors): validation, additive provisioning and seed execution.
- [Annotations](Annotations): shared initialization and consumer references.
- [HealthChecks](HealthChecks): TCP connectivity probe.

## Installation

```sh
dotnet add package MVFC.Aspire.Helpers.GcpBigtable
```

Library assets target .NET 9, 10 and 11. .NET 9 uses Aspire 13.6.5; .NET 10/11 use Aspire 17. A modern path-based AppHost also references `Aspire.Hosting.Dotnet` 17.0.2. See the [compatibility matrix](../../docs/runtime-contracts.md).

## Usage

Add namespaces to the AppHost's global usings:

```csharp
global using Google.Protobuf;
global using MVFC.Aspire.Helpers.GcpBigtable;
global using MVFC.Aspire.Helpers.GcpBigtable.Models;
```

Configure resources before building the application:

```csharp
var builder = DistributedApplication.CreateBuilder(args);
var api = builder.AddDotnetProject("api", "../MyApi/MyApi.csproj");
var bigtable = builder.AddGcpBigtable("bigtable")
    .WithBigtableConfigs(new BigtableConfig("test-project", "dev-instance",
        new BigtableTableConfig("users", "profile")))
    .WithDataSeed(new BigtableSeed("test-project", "dev-instance", "users",
        new BigtableSeedRow(ByteString.CopyFromUtf8("alice"),
            new BigtableSeedCell("profile", ByteString.CopyFromUtf8("name"),
                ByteString.CopyFromUtf8("Alice")))))
    .WithConfigurationTimeout(60);

api.WithReference(bigtable).WaitForInitialization(bigtable);
await builder.Build().RunAsync();
```

Tables and seeds may be added before or after references/waits, but must be finalized before startup. Repeated table declarations merge their families. A seed destination must be declared, including its column families. Invalid declarations and conflicting values for the same cell version fail before remote mutation.

## SDK compatibility

`WithReference` injects `BIGTABLE_EMULATOR_HOST=host:port` and `ConnectionStrings__<resource-name>=host:port`. The helper does not mutate process environment variables and does not invent SDK project/instance variables. Configure project, instance and table identifiers in your application.

The .NET SDK ignores emulator environment variables unless emulator detection is enabled. In the consuming API, reference `Google.Cloud.Bigtable.V2` and use:

```csharp
var client = new BigtableClientBuilder
{
    EmulatorDetection = EmulatorDetection.EmulatorOnly,
}.Build();
var table = TableName.FromProjectInstanceTable("test-project", "dev-instance", "users");
var row = await client.ReadRowAsync(table, "alice");
```

`BigtableClientBuilder` is in `Google.Cloud.Bigtable.V2`, `EmulatorDetection` in `Google.Api.Gax` and `TableName` in `Google.Cloud.Bigtable.Common.V2`. Use aliases when other SDKs expose types with the same name. The injected named connection can also supply an explicitly configured endpoint with insecure channel credentials for local clients.

Each consumer can use one SDK environment endpoint; referencing a second emulator from the same consumer throws rather than silently replacing the first. Multiple consumers may reference the same emulator. To access multiple emulators from one application, configure separate clients explicitly from named connections rather than using this environment-based `WithReference` overload.

## Readiness, cancellation and seed semantics

```mermaid
sequenceDiagram
    participant Aspire as .NET Aspire
    participant Bigtable as Bigtable Emulator
    participant App as Consumer

    Aspire->>Bigtable: Start container (port 8086)
    Bigtable-->>Aspire: TCP health check ready
    Aspire->>Bigtable: Create missing tables and column families
    Aspire->>Bigtable: Write binary seed rows in batches (up to 100)
    Aspire->>App: Release WaitForInitialization with BIGTABLE_EMULATOR_HOST
```

`WaitFor(bigtable)` proves TCP readiness only. `WithReference` supplies configuration and does not add a startup wait. `WaitForInitialization(bigtable)` adds the dependency and requires successful initialization. Initialization also starts when the emulator becomes ready, even without consumers. Never create a dependency cycle between the emulator and a waiting consumer.

One task is shared per resource and AppHost lifetime. All waiting consumers see the same result. Canceling a consumer wait does not cancel shared work; application shutdown does. Failures remain recorded and are not automatically retried by another consumer. The default 60-second shared deadline covers endpoint resolution, client construction, provisioning and seed execution. SDK-level transient retry policies remain in effect within that deadline.

Seeds use explicit cell timestamps: default `0` microseconds, with nonnegative, millisecond-aligned values supported. Replaying the same row/family/qualifier/timestamp replaces that cell version instead of creating a new one. Different timestamps deliberately create versions. Replaying seeds may overwrite changes to those same seeded cells. Keys are 1–4096 bytes; empty qualifiers and values are supported. Empty rows are skipped. Batches are not transactional; a failure can leave partial writes. Existing tables, families, rows and versions outside the declaration are never deleted.

## Emulator limitations

The official emulator stores data in memory and loses it when stopped. No persistence volume API is offered. It does not reproduce production IAM, TLS, replication, backups, garbage collection or performance. Project and instance identifiers scope resource paths; the helper does not create cloud instances or clusters. Verify cloud-dependent behavior separately. See [Google's emulator guide](https://docs.cloud.google.com/bigtable/docs/emulator) and [.NET emulator detection](https://docs.cloud.google.com/dotnet/docs/reference/help/emulators).

## Playground and tests

The [AppHost](../../playground/MVFC.Aspire.Helpers.Playground.AppHost/AppHost.cs) declares `test-project/dev-instance/users`, the `profile` family and Alice/Bob seeds. The [HTTP collection](../../playground/http/16-bigtable.http) exercises readiness, seed reads, prefix listing, writes, overwrite, deletion and missing rows using a unique key. The playground demonstrates UTF-8 values; the helper accepts binary data.

Run `dotnet cake` from the repository root for the existing build, unit/integration tests and coverage report. A running container runtime is required. The [tests](../../tests/MVFC.Aspire.Helpers.Tests/Unit/GcpBigtable) cover configuration errors, cancellation, batching and shared initialization; integration tests verify real emulator provisioning, seed replay, isolation and API CRUD.

## License

Licensed under [Apache 2.0](../../LICENSE).
