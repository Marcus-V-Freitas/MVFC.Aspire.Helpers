# MVFC.Aspire.Helpers.Mongo

> 🇧🇷 [Leia em Português](README.pt-BR.md)

[![CI](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml)
[![codecov](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers/branch/main/graph/badge.svg)](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers)
[![License](https://img.shields.io/badge/license-Apache--2.0-blue)](../../LICENSE)
![Platform](https://img.shields.io/badge/.NET-9%20%7C%2010%20%7C%2011-blue)
![NuGet Version](https://img.shields.io/nuget/v/MVFC.Aspire.Helpers.Mongo)
![NuGet Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.Mongo)


Helpers for integrating with MongoDB in .NET Aspire projects, including support for Replica Sets and automatic initialization.

## Motivation

Opt into writable-primary readiness with `builder.AddMongoReplicaSet("mongo").WithPrimaryHealthCheck()`, and add `consumer.WaitFor(mongo)` explicitly. Each probe has a three-second deadline and reuses its MongoDB client. This verifies `hello.isWritablePrimary`; it does not wait for dumps, which retain their existing consumer-ready lifecycle. Without this fluent option, startup behavior is unchanged.

Setting up MongoDB locally is easy; setting up a **Replica Set with realistic behavior and seed data** is not.

Typical pain points in local dev:

- Creating and initializing the Replica Set using custom scripts.
- Remembering which ports are exposed and how to build the connection string.
- Manually running `mongorestore` or ad‑hoc scripts every time you start the environment.

With .NET Aspire you can already model a MongoDB container, but you still have to wire:

- Replica Set arguments and init scripts.
- Data volumes for persistence between runs.
- Connection string configuration for your projects.
- Any logic that runs once to populate sample data.

`MVFC.Aspire.Helpers.Mongo` wraps these concerns into a focused API:

- `AddMongoReplicaSet(...)` to get a ready‑to‑use Replica Set container.
- Fluent methods like `WithDump(...)`, `WithUpsertDump(...)`, and `WithDataVolume(...)`.
- `project.WithReference(mongo)` to inject the connection string and register automatic dump execution.

## Overview

This project facilitates the configuration and integration of MongoDB in distributed .NET Aspire applications, providing extension methods to:

- Add a MongoDB container configured as a Replica Set.
- Automatically initialize the Replica Set via script.
- Populate the database with sample data using custom dumps.

### Why use a Replica Set?

MongoDB only allows multi‑document transactions when configured as a Replica Set, even in local environments.

By using the helper with Replica Set, you can:

- **Simulate local transactions:**  
  Test transactional operations (commit/rollback) across multiple documents and collections, matching your production behavior.
- **Prepare for high availability:**  
  A Replica Set is the foundation for advanced MongoDB features like failover and redundancy; even locally, it helps you run closer to a real‑world setup.

## Project structure

- [`MVFC.Aspire.Helpers.Mongo`](MVFC.Aspire.Helpers.Mongo.csproj): Helpers and extensions library for MongoDB.

## Features

- Adds a MongoDB container configured as a Replica Set.
- Automatic Replica Set initialization.
- One to seven members with failover through `WithReplicaSetMembers`.
- Support for populating collections with sample data.
- Extension methods to simplify AppHost configuration.

### Compatible Docker images

- `mongo`

## Installation

Add the NuGet package to your AppHost project:

```sh
dotnet add package MVFC.Aspire.Helpers.Mongo
dotnet add package Aspire.Hosting.Dotnet --version 17.0.2
```

Commands and examples using `AddDotnetProject` target a .NET 10/11 AppHost on Aspire 17. For .NET 9 AppHosts, keep Aspire 13.6.5, omit `Aspire.Hosting.Dotnet` 17 and use `AddProject<Projects.MyApi>("api")`. Adjust the project path to your AppHost.

## Quick Aspire usage (AppHost)

Minimal example in your `AppHost` using Bogus to seed test data:

```csharp
using Aspire.Hosting;
using Bogus;
using MongoDB.Bson;
using MVFC.Aspire.Helpers.Mongo;

var builder = DistributedApplication.CreateBuilder(args);

var faker = new Faker<BsonDocument>()
    .CustomInstantiator(f => new BsonDocument
    {
        ["name"] = f.Person.FullName,
        ["email"] = f.Person.Email,
    });

var mongo = builder.AddMongoReplicaSet("mongo")
    .WithPrimaryHealthCheck()
    .WithDump(databaseName: "TestDatabase", collectionName: "TestCollection", quantity: 100, faker: faker)
    .WithDataVolume(volumeName: "mongo-data");

builder.AddDotnetProject("api-example", "../MVFC.Aspire.Helpers.Playground.Api/MVFC.Aspire.Helpers.Playground.Api.csproj")
       .WithReference(mongo)
       .WaitForDumps(mongo);

await builder.Build().RunAsync();
```

You can configure dumps, references and `WaitForDumps` in any order during AppHost configuration. `WaitForDumps(mongo)` adds primary readiness and waits for shared dump completion before starting the consumer. Concurrent consumers share the result; a failed or canceled execution is not automatically replayed. Canceling a waiting consumer does not cancel shared work started by the wait; AppHost shutdown does.

Without `WaitForDumps`, `WithReference(mongo)` retains the existing behavior: dumps run when the project from the first reference becomes ready. The sequence diagram below describes that legacy flow. Use the explicit wait when seeds are required during startup.

What this setup gives you:

- A MongoDB Replica Set running in Docker.
- A persistent Docker volume `mongo-data` (if configured).
- Database/collection automatically populated with fake data at startup.
- A connection string injected into the project configuration.

## Provisioning diagram

```mermaid
sequenceDiagram
    participant Aspire as .NET Aspire
    participant Container as MongoDB Container
    participant Project as First referencing project
    participant Executor as Mongo dump executor

    Aspire->>Container: Start container (mongo)
    Container->>Container: Run Replica Set initialization script on first initialization
    Container-->>Aspire: Resource ready
    Aspire->>Project: Start first referencing project with connection string (legacy flow)
    Project-->>Aspire: Project ready
    Aspire->>Executor: Dispatch the project's ResourceReadyEvent
    Executor->>Container: Execute configured dumps
```

## Fluent methods

| Method                        | Description                                         |
| ----------------------------- | --------------------------------------------------- |
| `WithDockerImage(image, tag)` | Overrides the Docker image used.                    |
| `WithDump(databaseName, collectionName, quantity, faker)`       | Appends a document-insert dump executed on initialization (repeated calls accumulate). |
| `WithUpsertDump(databaseName, collectionName, quantity, faker)` | Appends an idempotent upsert-by-`_id` dump executed on initialization (repeated calls accumulate). |
| `WithPrimaryHealthCheck()` | Opts into writable-primary checks with a three-second probe deadline; consumers still need `WaitFor(mongo)`. |
| `WaitForDumps(mongo)` | Called on the consumer: waits for a writable primary and shared dump completion. |
| `WithReplicaSetMembers(members)` | Sets the total number of members (1 to 7) with automatic failover for host clients. |
| `WithDataVolume(volumeName)`  | Enables persistence with a Docker volume.           |

## Multiple members and failover

By default the Replica Set has one member. To test elections and `w: majority` writes, set the total:

```csharp
var mongo = builder.AddMongoReplicaSet("mongo", port: 27017)
    .WithReplicaSetMembers(3)
    .WithPrimaryHealthCheck()
    .WithDataVolume("mongo-data");
```

- All members run in one container and use consecutive ports, here `27017` to `27019`. They must be free on the host. Prefer odd counts.
- Projects running on the host receive every member and `replicaSet=rs0`, so they follow a new primary.
- Containers, and AppHosts whose ports are remapped (such as `Aspire.Hosting.Testing` or `port: 0`), cannot reach the advertised `127.0.0.1` addresses. They connect directly to member 0: reads and writes work while it is primary, but there is no failover.
- An existing volume is adjusted when the count changes, keeping the data. Reducing the count deletes the removed members' copies.
- To stop using `WithReplicaSetMembers` with a persistent volume, first run once with `WithReplicaSetMembers(1)`; otherwise the default container cannot elect a primary.
- `WithDockerImage` must point to an official MongoDB image, version 5 or later, that includes `bash`, `gosu`, and `mongosh`.

Tested on Windows; Linux is validated by CI, and macOS has not been verified. This is for development and testing only: the members share one container, so they do not provide high availability.

## Populating sample data

`WithDump<T>(databaseName, collectionName, quantity, faker)` appends generated sample documents into MongoDB collections during environment initialization. Repeated calls accumulate dumps in declaration order.

**Main parameters:**

- `databaseName`: Database name.
- `collectionName`: Collection name.
- `quantity`: Number of documents.
- `faker`: Data generator (for example, using the **Bogus** library with `Faker<T>`).

## Configuration options

### Optional parameters

- **`volumeName`** (optional):  
  Local Docker volume name used to persist data between debugging sessions.  
  Default: `null` (volume discarded between executions).

`WithReference` injects `ConnectionStrings:<resource-name>`; the section follows the resource name and there is no `connectionStringSection` parameter. The MongoDB helper also retains the legacy `ConnectionStrings:mongo` key.

```json
{
  "ConnectionStrings": {
    "mongo": "mongodb://localhost:27017/"
  }
}
```

### Visualization and ports

- **Port used:** `27017` (MongoDB default). Additional members use the following ports.
- **View databases:**  
  Connect via a MongoDB client (MongoDB Compass, Robo 3T, `mongosh`, etc.) using:

  `mongodb://localhost:27017/`

## Default image

The default image is pinned to a tested SHA256 digest. Select another image/tag with `WithDockerImage(image, tag)` or Aspire image methods; the override clears the previous digest.

## Requirements

- .NET 9, 10 or 11
- Aspire.Hosting 13.6.5 on .NET 9; Aspire.Hosting 17.0.2 on .NET 10/11. AppHost examples use `Aspire.Hosting.Dotnet` 17 and `AddDotnetProject`; .NET 9 AppHosts retain the `ProjectResource` model.
- Docker running locally
- Bogus >= 35.6.5
- MongoDB.Driver >= 3.14.2

## License

Apache-2.0

## Repeatable seeds

`WithDump<T>` retains its append behavior. Opt into `WithUpsertDump<T>` to replace or insert documents by their serialized `_id`:

```csharp
var faker = new Faker<BsonDocument>().CustomInstantiator(_ => new BsonDocument
{
    ["_id"] = "default-item",
    ["name"] = "Default item",
});

mongo.WithUpsertDump("catalog", "items", quantity: 1, faker);
```

Supply stable, non-null identities. Missing/null IDs and duplicate IDs within a batch are rejected before writing. Reexecution replaces the complete document; it does not delete documents absent from the batch. A canceled or failed batch may leave partial writes; rerun with the same IDs to reconcile. MongoDB's unique `_id` index prevents duplicate identities; other unique constraints can still reject writes. Concurrent updates to the same ID have last-writer semantics.

Client caching compares complete connection strings using ordinal case-sensitive identity, preserving differences in passwords and database names.
