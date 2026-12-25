# MVFC.Aspire.Helpers

> 🇧🇷 [Leia em Português](README.pt-BR.md)

[![CI](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml)
[![codecov](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers/branch/main/graph/badge.svg)](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers)
[![License](https://img.shields.io/badge/license-Apache--2.0-blue)](LICENSE)
![Platform](https://img.shields.io/badge/.NET-9%20%7C%2010%20%7C%2011-blue)

A collection of helpers to integrate common services with .NET Aspire quickly and in a standardized way.

> 🏢 **Enterprise Validation: Featured on GFT Technologies**
> 
> **[Read the full article on the GFT Engineering Blog](https://www.gft.com/br/pt/blog/net-aspire-na-pratica-simplificando-a-orquestracao)**
> 
> *`MVFC.Aspire.Helpers` was built to solve real local orchestration challenges at an enterprise scale. Featured by a global powerhouse in technology, this article details how the library simplifies configuring services like MongoDB, RabbitMQ, and Keycloak. Discover how these abstractions reduce developer cognitive load and enable Shift-Left Testing in complex environments.*

## Motivation

Orchestrating a realistic local environment for .NET distributed applications usually means:

- Writing and maintaining multiple `docker-compose` files.
- Copy‑pasting container definitions between projects.
- Manually wiring ports, connection strings and health checks.
- Repeating the same setup for every new service in every new solution.

.NET Aspire solves part of this problem by giving you a first‑class orchestration model in C#, but you still have to model each infrastructure dependency (Mongo, Redis, Keycloak, etc.) yourself.

**MVFC.Aspire.Helpers** packages capture this knowledge once and expose it as small, focused helpers:

- One line to add the resource (`AddXxx`).
- A few fluent methods to customize it (`WithDataVolume`, `WithDumps`, `WithSeeds`, `WithCommander`, etc.).
- A single `WithReference(...)` call to link your projects to the resource with the right environment variables and dependencies.

The goal is simple: make your local environment **as close as possible to production** while keeping the developer experience **clone → run**.

## Extension pattern

All libraries follow the same convention:

- `AddXxx(...)` — registers the infrastructure resource in the `IDistributedApplicationBuilder`.
- Fluent methods (`WithDataVolume`, `WithDumps`, `WithSeeds`, etc.) — customize the resource.
- `project.WithReference(xxx)` — links a project to the resource, automatically configuring:
  - Environment variables (connection strings, base URLs, etc.).
  - Initialization actions (e.g. executing Mongo dumps).

When a consumer must wait for a resource to become ready, add `.WaitFor(resource)` explicitly. `WithReference(...)` does not guarantee a startup dependency for every helper.

Once you learn how one helper works, the others feel immediately familiar.

## Overview

| Package                                                                                | Service                             | Downloads                                                                        |
| -------------------------------------------------------------------------------------- | ----------------------------------- | -------------------------------------------------------------------------------- |
| [MVFC.Aspire.Helpers.CloudStorage](src/MVFC.Aspire.Helpers.CloudStorage/README.md)     | Google Cloud Storage (GCS emulator) | ![Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.CloudStorage)   |
| [MVFC.Aspire.Helpers.Mongo](src/MVFC.Aspire.Helpers.Mongo/README.md)                   | MongoDB with Replica Set            | ![Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.Mongo)          |
| [MVFC.Aspire.Helpers.GcpFirestore](src/MVFC.Aspire.Helpers.GcpFirestore/README.md)     | Google Cloud Firestore (emulator)   | ![Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.GcpFirestore)   |
| [MVFC.Aspire.Helpers.GcpBigQuery](src/MVFC.Aspire.Helpers.GcpBigQuery/README.md)       | Google Cloud BigQuery (emulator)    | ![Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.GcpBigQuery)    |
| [MVFC.Aspire.Helpers.GcpPubSub](src/MVFC.Aspire.Helpers.GcpPubSub/README.md)           | Google Pub/Sub (emulator + UI)      | ![Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.GcpPubSub)      |
| [MVFC.Aspire.Helpers.GcpBigtable](src/MVFC.Aspire.Helpers.GcpBigtable/README.md) | Google Cloud Bigtable (emulator) | ![Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.GcpBigtable) |
| [MVFC.Aspire.Helpers.GcpSpanner](src/MVFC.Aspire.Helpers.GcpSpanner/README.md)         | Google Cloud Spanner (emulator)     | ![Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.GcpSpanner)     |
| [MVFC.Aspire.Helpers.Gotenberg](src/MVFC.Aspire.Helpers.Gotenberg/README.md)           | Gotenberg (PDF conversion)          | ![Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.Gotenberg)      |
| [MVFC.Aspire.Helpers.WireMock](src/MVFC.Aspire.Helpers.WireMock/README.md)             | WireMock.Net (API mocking)          | ![Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.WireMock)       |
| [MVFC.Aspire.Helpers.Mailpit](src/MVFC.Aspire.Helpers.Mailpit/README.md)               | Mailpit (SMTP emulator)             | ![Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.Mailpit)        |
| [MVFC.Aspire.Helpers.RabbitMQ](src/MVFC.Aspire.Helpers.RabbitMQ/README.md)             | RabbitMQ                            | ![Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.RabbitMQ)       |
| [MVFC.Aspire.Helpers.Redis](src/MVFC.Aspire.Helpers.Redis/README.md)                   | Redis + Redis Commander             | ![Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.Redis)          |
| [MVFC.Aspire.Helpers.Keycloak](src/MVFC.Aspire.Helpers.Keycloak/README.md)             | Keycloak                            | ![Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.Keycloak)       |
| [MVFC.Aspire.Helpers.ApigeeEmulator](src/MVFC.Aspire.Helpers.ApigeeEmulator/README.md) | Apigee Emulator (API proxy)         | ![Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.ApigeeEmulator) |
| [MVFC.Aspire.Helpers.Vault](src/MVFC.Aspire.Helpers.Vault/README.md)                   | HashiCorp Vault (dev mode)          | ![Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.Vault)          |
| [MVFC.Aspire.Helpers.IbmMQ](src/MVFC.Aspire.Helpers.IbmMQ/README.md)                   | IBM MQ (local queues + backout)     | ![Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.IbmMQ)          |
| [MVFC.Aspire.Helpers.Solace](src/MVFC.Aspire.Helpers.Solace/README.md)                 | Solace Event Broker (Standard)      | ![Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.Solace)         |
| [MVFC.Aspire.Helpers.Db2](src/MVFC.Aspire.Helpers.Db2/README.md)                       | IBM Db2 Community Edition           | ![Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.Db2)            |

---

## Installation

```sh
dotnet add package MVFC.Aspire.Helpers.CloudStorage
dotnet add package MVFC.Aspire.Helpers.Mongo
dotnet add package MVFC.Aspire.Helpers.GcpFirestore
dotnet add package MVFC.Aspire.Helpers.GcpBigQuery
dotnet add package MVFC.Aspire.Helpers.GcpPubSub
dotnet add package MVFC.Aspire.Helpers.GcpBigtable
dotnet add package MVFC.Aspire.Helpers.GcpSpanner
dotnet add package MVFC.Aspire.Helpers.Gotenberg
dotnet add package MVFC.Aspire.Helpers.WireMock
dotnet add package MVFC.Aspire.Helpers.Mailpit
dotnet add package MVFC.Aspire.Helpers.RabbitMQ
dotnet add package MVFC.Aspire.Helpers.Redis
dotnet add package MVFC.Aspire.Helpers.Keycloak
dotnet add package MVFC.Aspire.Helpers.ApigeeEmulator
dotnet add package MVFC.Aspire.Helpers.Vault
dotnet add package MVFC.Aspire.Helpers.IbmMQ
dotnet add package MVFC.Aspire.Helpers.Solace
dotnet add package MVFC.Aspire.Helpers.Db2
dotnet add package Aspire.Hosting.Dotnet --version 17.0.2
```

---

## Usage Example

```csharp
var builder = DistributedApplication.CreateBuilder(args);
var api = builder.AddDotnetProject("api", "../MyApi/MyApi.csproj");

var cloudStorage = builder.AddCloudStorage("cloud-storage")
    .WithBucketFolder("./bucket-data");

var mongo = builder.AddMongoReplicaSet("mongo")
    .WithPrimaryHealthCheck()
    .WithDumps(dumps);

var firestore = builder.AddGcpFirestore("gcp-firestore")
    .WithFirestoreConfigs(firestoreConfig);

var bigQuery = builder.AddGcpBigQuery("gcp-bigquery")
    .WithBigQueryConfigs(new BigQueryConfig("test-project", "test_dataset"))
    .WithDataSeed("./bigquery-data/dump.yaml");

var pubSubConfig = new PubSubConfig("test-project", new MessageConfig("events", "api-events", "/events")
{
    PushEndpointReference = api.GetEndpoint("http"),
});

var pubSub = builder.AddGcpPubSub("gcp-pubsub")
    .WithPubSubConfigs(pubSubConfig);

api.WithReference(pubSub)
    .WaitFor(pubSub);

var bigtable = builder.AddGcpBigtable("bigtable")
    .WithBigtableConfigs(new BigtableConfig("test-project", "dev-instance",
        new BigtableTableConfig("users", "profile")));
api.WithReference(bigtable).WaitForInitialization(bigtable);

var spanner = builder.AddGcpSpanner("spanner")
    .WithSpannerConfigs(spannerConfig);

var mailpit = builder.AddMailpit("mailpit");

var rabbitMQ = builder.AddRabbitMQ("rabbitmq")
    .WithExchanges([new ExchangeConfig("test-exchange", "topic")])
    .WithQueues([new QueueConfig(Name: "test-queue", ExchangeName: "test-exchange", RoutingKey: "test.*")])
    .WithDataVolume("rabbit-mq");

var redis = builder.AddRedis("redis")
    .WithTcpHealthCheck()
    .WithCommander()
    .WithDataVolume("redis-data");

var gotenberg = builder.AddGotenberg("gotenberg", port: 3000);

var keycloak = builder.AddKeycloak("keycloak")
    .WithAdminCredentials("admin", "Admin@123")
    .WithSeeds([new MyAppRealm()])
    .WithDataVolume("key-cloak-data");

var wireMock = builder.AddWireMock("wireMock", port: 7070, configure: (server) => {
    server.Endpoint("/api/test")
          .WithDefaultBodyType(BodyType.String)
          .OnGet<string>(() => ("OK", HttpStatusCode.OK, null));
});

var apigeeWorkspace = Path.Combine(Directory.GetCurrentDirectory(), "apigee-workspace");

var apigee = builder.AddApigeeEmulator("apigee-emulator")
    .WithWorkspace(apigeeWorkspace, "health")
    .WithEnvironment("local")
    .WithBackend(api, "origin");

var vault = builder.AddVault("vault")
    .WithSecret("orders/api", new { ApiKey = "dev-key" })
    .WithPolicy("orders-read", """path "secret/data/orders/*" { capabilities = ["read"] }""")
    .WithAppRole("orders-api", "orders-read");
api.WithVaultAppRole(vault, "orders-api").WaitFor(vault);

var ibmMq = builder.AddIbmMQ("ibm-mq", queueManager: "QM1")
    .AcceptLicense()
    .WithCredentials("passw0rd")
    .WithQueues(new IbmMQQueueConfig("ORDERS.IN", BackoutQueue: "ORDERS.BACKOUT"))
    .WithDataVolume("ibm-mq-data");
api.WithReference(ibmMq).WaitFor(ibmMq);

var solace = builder.AddSolace("solace")
    .WithCredentials("admin")
    .WithQueues(new SolaceQueueConfig("orders-in", "orders/>"))
    .WithDataVolume("solace-data");
api.WithReference(solace).WaitFor(solace);

var db2 = builder.AddDb2("db2", database: "ORDERS")
    .AcceptLicense()
    .WithCredentials("db2inst1-pwd")
    .WithDataVolume("db2-data");
api.WithReference(db2).WaitFor(db2);

await builder.Build().RunAsync().ConfigureAwait(false);
```

You can configure MongoDB dumps with `WithDumps` before or after `WithReference`. By default, dumps run once when the project from the first `WithReference` call becomes ready. If startup requires populated data, use `api.WithReference(mongo).WaitForDumps(mongo)`: this waits for a writable primary and shared dump completion before starting the consumer. The playground uses this option. See the [MongoDB helper documentation](src/MVFC.Aspire.Helpers.Mongo/README.md#quick-aspire-usage-apphost).

Default images for Cloud Storage, BigQuery, Firestore, Pub/Sub/UI, Bigtable, Spanner, Mailpit, MongoDB, Redis and Redis Commander are pinned to tested SHA256 digests, with existing image overrides preserved. Read [runtime contracts and platform evolution](docs/runtime-contracts.md) for readiness guarantees and emulator limitations. Package assets use Aspire **13.6.5 on .NET 9** and **17.0.2 on .NET 10/11**. The playground uses `Microsoft.NET.Sdk`, `Aspire.Hosting.Dotnet` and `AddDotnetProject`. Existing `ProjectResource` signatures remain available; generic consumer overloads also support the new project model. Package compatibility validation remains optional and outside CI/CD.

### Migration to version 13

Version 13 requires Aspire 17 for .NET 10/11 package assets; .NET 9 assets retain Aspire 13.6.5. Upgrade the AppHost Aspire packages together. Examples using `AddDotnetProject` require `Aspire.Hosting.Dotnet` 17 in the AppHost and a valid path to the consumer project.

.NET 9 AppHosts keep using `builder.AddProject<Projects.MyApi>("api")` and the existing `ProjectResource` signatures. A .NET 10/11 AppHost on Aspire 17 can also orchestrate .NET 9 applications. See the [version 13 changes and migration instructions](CHANGELOG.md#1300---2026-11-27).

### Pub/Sub: migration to version 12

Push subscriptions now require both the HTTP route in `MessageConfig.PushEndpoint` and the consumer endpoint in `MessageConfig.PushEndpointReference`, as shown above. Create the consumer project before its message configuration. `WithReference(pubSub)` configures the connection and project IDs; it no longer selects the push destination. A push route without an endpoint reference raises `InvalidOperationException` at initialization.

Each subscription can target a different consumer, independently of reference order. To deliver a topic's messages to multiple consumers, configure a separate subscription and endpoint reference for each. Pull subscriptions do not require an endpoint reference.

The allocated consumer port is resolved per subscription within the shared initialization deadline (60 seconds by default), including emulator endpoint resolution, client creation and SDK retries. AppHost cancellation interrupts initialization; expiration of the deadline raises `TimeoutException`. `WithWaitTimeout` controls the emulator image's own initialization timeout.

All static Pub/Sub declarations are validated before endpoint resolution and subscription RPCs. Conflicting declarations for the same project/subscription fail immediately; equivalent declarations are configured once. Policy ranges and zero/default semantics are documented in the [Pub/Sub package README](src/MVFC.Aspire.Helpers.GcpPubSub/README.md#motivation).

See the [Pub/Sub configuration and multiple-consumer example](src/MVFC.Aspire.Helpers.GcpPubSub/README.md#push-delivery-to-multiple-consumers) and the [version 12 breaking changes](CHANGELOG.md#1200---2026-11-24).

> See [playground/](playground/) for the full working example.

---

## Project Structure

```
src/
  MVFC.Aspire.Helpers.CloudStorage/
  MVFC.Aspire.Helpers.GcpFirestore/
  MVFC.Aspire.Helpers.GcpBigQuery/
  MVFC.Aspire.Helpers.GcpPubSub/
  MVFC.Aspire.Helpers.GcpBigtable/
  MVFC.Aspire.Helpers.GcpSpanner/
  MVFC.Aspire.Helpers.Gotenberg/
  MVFC.Aspire.Helpers.Keycloak/
  MVFC.Aspire.Helpers.Mailpit/
  MVFC.Aspire.Helpers.Mongo/
  MVFC.Aspire.Helpers.RabbitMQ/
  MVFC.Aspire.Helpers.Redis/
  MVFC.Aspire.Helpers.WireMock/
  MVFC.Aspire.Helpers.ApigeeEmulator/
  MVFC.Aspire.Helpers.Vault/
  MVFC.Aspire.Helpers.IbmMQ/
  MVFC.Aspire.Helpers.Solace/
  MVFC.Aspire.Helpers.Db2/
tests/
  MVFC.Aspire.Helpers.Tests/
    Unit/          <- per-helper unit tests (xUnit v3, Microsoft.Testing.Platform)
    Integration/   <- integration tests wired to the AppHost (Aspire.Hosting.Testing)
playground/
  MVFC.Aspire.Helpers.Playground.AppHost/   <- orchestrates all 18 helpers
  MVFC.Aspire.Helpers.Playground.Api/       <- demo API consumed by the AppHost
```

---

## Architecture Overview

```mermaid
flowchart TD
    subgraph Playground
        AppHost["Playground.AppHost (orchestrates all 18 helpers)"]
        Api["Playground.Api (demo API)"]
    end

    subgraph Helpers["Helper Libraries (src/)"]
        direction LR
        CS[CloudStorage]
        MG[Mongo]
        FS[Firestore]
        BQ[BigQuery]
        PS[PubSub]
        BT[Bigtable]
        SP[Spanner]
        GB[Gotenberg]
        WM[WireMock]
        MP[Mailpit]
        RB[RabbitMQ]
        RD[Redis]
        KC[Keycloak]
        AP[ApigeeEmulator]
        VL[Vault]
        MQ[IbmMQ]
        SL[Solace]
        D2[Db2]
    end

    subgraph Internals["Internal Mechanisms"]
        HC[Health checks HTTP / TCP / MongoDB primary]
        LH[Lifecycle hooks OnResourceReady]
        ENV[Env-var injection WithReference]
        SEED[Seed / bundle files YAML / dumps / realms]
        DEDUP[Duplicate-prevention annotations]
    end

    AppHost --> Helpers
    AppHost --> Api
    Helpers --> Internals
```

### Internal mechanics (architectural note)

Several helpers go beyond a simple `AddContainer` call:

| Mechanism                                                                                                   | Helpers that use it                  |
| ----------------------------------------------------------------------------------------------------------- | ------------------------------------ |
| **`OnResourceReady` lifecycle hook** — configures Pub/Sub subscriptions, Spanner, Vault, or Solace on resource readiness | PubSub, Spanner, Bigtable, Vault, Solace |
| **Custom TCP / MongoDB primary / log-based health checks**                                                             | Spanner, Bigtable, Mongo (opt-in), Redis (opt-in), Db2 |
| **Seed / bundle file generation** — writes temporary YAML, MQSC, or archive files at startup                           | BigQuery, Mongo, Keycloak, IbmMQ     |
| **Automatic env-var injection** — `WithReference(xxx)` sets connection strings and project IDs              | All helpers                          |
| **Duplicate-prevention annotations** — prevent registering the same resource twice                          | Mongo, PubSub, Spanner, Bigtable, Keycloak     |

---

## Dependencies

All package versions are managed centrally in [`Directory.Packages.props`](Directory.Packages.props) (`ManagePackageVersionsCentrally = true`). Key runtime dependencies:

| Dependency                                      | Version  |
| ----------------------------------------------- | -------- |
| `Aspire.Hosting`                                | `13.6.5` (.NET 9) / `17.0.2` (.NET 10/11) |
| `Google.Cloud.PubSub.V1`                        | `3.40.0` |
| `Google.Cloud.Storage.V1`                       | `5.0.0`  |
| `Google.Cloud.Firestore`                        | `4.7.0`  |
| `Google.Cloud.BigQuery.V2`                      | `3.12.0` |
| `Google.Cloud.Bigtable.V2` / `Google.Cloud.Bigtable.Admin.V2` | `3.33.0` / `3.36.0` |
| `Google.Cloud.Spanner.*`                        | `5.12.0` |
| `MongoDB.Driver`                                | `3.14.1` |
| `RabbitMQ.Client`                               | `7.3.0`  |
| `StackExchange.Redis`                           | `3.4.35` |
| `WireMock.Net.minimal`                          | `2.35.0` |
| `Bogus` (seed data)                             | `35.6.5` |
| `Microsoft.Extensions.Diagnostics.HealthChecks` | per TFM  |
| `MinVer` (SemVer via git tags)                  | `8.0.0`  |

---

## Testing

```
tests/MVFC.Aspire.Helpers.Tests/
  Unit/        <- isolated tests per helper, no containers required
  Integration/ <- full AppHost spin-up via Aspire.Hosting.Testing
```

- **Framework:** xUnit v3 + `Microsoft.Testing.Platform`
- **Coverage:** `dotnet cake` collects coverage with `dotnet-coverage` and generates the HTML report with ReportGenerator in `CoverageReport/index.html`.

The Cake report includes library assemblies and explicitly excludes test and playground assemblies. Namespace filters alone do not exclude generated OpenAPI types from the test assembly. Generated code inside library assemblies remains part of the report; `coverage.runsettings` belongs to the separate XPlat collector configuration and is not consumed by the Cake `dotnet-coverage` command.
- **Integration tests** boot the `Playground.AppHost` and exercise real containers. The isolated MongoDB/Redis resilience scenarios additionally poll protocol readiness (writable primary / authenticated PING) under their existing startup deadline before testing data operations.

---

## Publishing

Packages are published automatically on CI when a `v*` tag is pushed. Version numbers are derived from git tags by **MinVer** and each package targets `net9.0;net10.0;net11.0`.

---

## Requirements

- .NET 9, 10 or 11
- Aspire.Hosting 13.6.5 on .NET 9; Aspire.Hosting 17.0.2 on .NET 10/11. AppHost examples use `Aspire.Hosting.Dotnet` 17 and `AddDotnetProject`; .NET 9 AppHosts retain the `ProjectResource` model.
- Docker running locally

> **Development environment:** the SDK pin in `global.json` is `10.0.100` (with `latestMajor` roll-forward and pre-releases enabled). Library consumers only need a runtime that targets `net9.0`, `net10.0` or `net11.0`.

---

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md).

## License

[Apache-2.0](LICENSE)

## Resilience and consumer configuration

Startup readiness is explicit: use `mongo.WithPrimaryHealthCheck()` to require a writable primary and `redis.WithTcpHealthCheck()` to check connectivity, followed by `consumer.WaitFor(resource)`. Both checks are opt-in and each probe has a three-second deadline. Redis TCP readiness does not validate authentication; the playground requires an authenticated PING before exposing its client. MongoDB dump completion is separate from primary readiness.

Pub/Sub configuration defaults to a shared 60-second deadline, customizable per emulator with `.WithConfigurationTimeout(120)`. It covers endpoint resolution and subscription configuration; `.WithWaitTimeout(...)` still controls only image initialization.

The playground API waits for infrastructure rather than the Pub/Sub admin UI, exposes `/health/ready` after startup, and pins Pub/Sub emulator/UI images by digest. Redis and RabbitMQ use bounded startup retries instead of fixed sleeps. Set `Infrastructure__StartupTimeoutSeconds` to override their individual 30-second startup budgets. Redis connection attempts have a two-second timeout and no internal connection retries; in-flight SDK connections cannot be canceled and may finish after the budget. Normal Redis command timeouts are preserved. Authentication errors are not retried as transport failures.

Integration test retries apply only to functional HTTP clients, with standard 10-second attempt and 30-second total deadlines. Named Aspire probes keep their own scheduling and timeout. Unsafe methods and legacy GET routes that publish Pub/Sub messages, consume RabbitMQ messages, write Redis values or delete Storage buckets are not retried; HTTP 429 remains observable. Read-only GETs retain transient retries. The fixture waits up to three minutes for the API health check before functional requests.

- [MongoDB](src/MVFC.Aspire.Helpers.Mongo/README.md#repeatable-seeds): optional seeds by stable `_id`; append seeds remain available.
- [Redis](src/MVFC.Aspire.Helpers.Redis/README.md#consumer-authentication): project references provide host/port and the separate secret `Redis:<resource-name>:Password` setting, preserving passwords with commas.
- [RabbitMQ](src/MVFC.Aspire.Helpers.RabbitMQ/README.md#authenticated-connection-references): references provide the authenticated AMQP URI; no duplicate consumer credentials are required.
- [Spanner](src/MVFC.Aspire.Helpers.GcpSpanner/README.md#provisioning-deadline-and-recovery) and [WireMock](src/MVFC.Aspire.Helpers.WireMock/README.md#readiness): bounded provisioning and truthful readiness.

For optional local verification after the regular Cake build, run `pwsh -File eng/verify-compatibility.ps1` to validate package APIs against published 12.0.0 and consume locally packed artifacts on .NET 9, 10 and 11. On Windows PowerShell, use `powershell -NoProfile -ExecutionPolicy Bypass -File eng/verify-compatibility.ps1` if script execution is disabled; this applies only to that process. The harness has no reference to the playground AppHost and is intentionally outside the main solution.

## Playground HTTP scenarios

The [httpyac collection](playground/http/README.md) includes 20 scenarios covering connectivity, persistence, authentication, messaging, secrets, PDF generation, local email capture, Apigee proxy policies, Cloud Storage CRUD, Vault, IBM MQ, Solace and Db2. With the Aspire playground running, set the dashboard URLs in [variables.http](playground/http/variables.http), then open a scenario in the httpyac VS Code extension or run it directly:

```sh
httpyac send playground/http/01-smoke.http --all --bail --output short
```

Shared variables are imported by every scenario; no environment files or PowerShell runner are required. RabbitMQ uses a temporary isolated queue, and the Storage CRUD scenario creates and cleans up its own bucket. The original Storage deletion scenario and the Apigee quota loop remain disabled by default; see the collection guide before enabling them.

Use `WaitForInitialization(bigtable)` to wait for tables and seeds. See the [Bigtable guide](src/MVFC.Aspire.Helpers.GcpBigtable/README.md) and [HTTP scenarios](playground/http/16-bigtable.http).

For the newer enterprise integrations, see the HTTP scenarios for [Vault](playground/http/17-vault.http), [IBM MQ](playground/http/18-ibm-mq.http), [Solace](playground/http/19-solace.http) and [Db2](playground/http/20-db2.http). IBM MQ and Db2 integration tests are tagged with `[Trait("Category", "IbmLicense")]` so they can be excluded from CI until licensing is confirmed (`dotnet test --filter "Category!=IbmLicense"`).
