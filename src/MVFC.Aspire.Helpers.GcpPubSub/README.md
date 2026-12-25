# MVFC.Aspire.Helpers.GcpPubSub

> 🇧🇷 [Leia em Português](README.pt-BR.md)

[![CI](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml)
[![codecov](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers/branch/main/graph/badge.svg)](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers)
[![License](https://img.shields.io/badge/license-Apache--2.0-blue)](../../LICENSE)
![Platform](https://img.shields.io/badge/.NET-9%20%7C%2010%20%7C%2011-blue)
![NuGet Version](https://img.shields.io/nuget/v/MVFC.Aspire.Helpers.GcpPubSub)
![NuGet Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.GcpPubSub)

Helpers for integrating with Google Pub/Sub in .NET Aspire projects, including support for the emulator and administration interface (UI).

## Motivation

Use `.WithConfigurationTimeout(120)` to override the default 60-second configuration deadline per emulator. Positive whole seconds up to 4,294,967 are supported. This deadline is shared across endpoint resolution and all subscription configuration; it is not restarted for each subscription. `.WithWaitTimeout(...)` controls the image separately. The UI is an optional administrative dependency; consumers should wait for the emulator itself.

Subscription configuration has a shared deadline of 60 seconds by default, including emulator and consumer endpoint resolution, client creation and SDK retries. Reads and filtered-subscription creation retry transient SDK errors and `NotFound` while the emulator image creates the declared topics and subscriptions, with exponential backoff, jitter and at most 30 attempts. Subscription updates retain the SDK retry policy. AppHost cancellation interrupts calls and retry waits; expiration of the shared deadline raises `TimeoutException`. Configuration start, completion and final failures are logged against the emulator resource in the Aspire dashboard. `WithWaitTimeout` continues to control only the image's initialization timeout.

Project configurations may be added before or after references. Provisioning reads the current configuration when the emulator is ready. Each push subscription must select its consumer through `.WithPushEndpoint(endpoint, route)`. There is no implicit destination derived from `WithReference(pubSub)`.

Before resolving endpoints or issuing subscription RPCs, the helper validates all project/topic identifiers, push requirements and subscription policy ranges. `WithAckDeadline(seconds)` accepts 10–600 seconds; omitting it keeps the library default of 300, while explicit zero requests the service default of 10. When a DLQ is configured, `maxDeliveryAttempts` accepts 5–100; null and zero use 5. Topic-only declarations do not apply subscription policies. Declarations for the same project and subscription must have equivalent topic, policies and push destination; conflicting declarations raise `InvalidOperationException`, while equivalent declarations produce one subscription update. Different consumers need different subscription names. This validation prevents static configuration errors from causing partial updates; runtime RPC failures can still leave some subscriptions configured.

Push subscriptions combine the route passed to `WithPushEndpoint` with the allocated port of its `EndpointReference`, reached from the container through the Docker host. The port is resolved per subscription under the shared deadline. An explicit destination is required whenever a push route is configured; a missing destination raises `InvalidOperationException`. Reusing a topic across consumers requires a separate subscription for each destination. In the playground, `GET /api/pub-sub-enter` publishes a message and `POST /api/pub-sub-exit` receives the push. The publication response in Scalar does not include the response from this asynchronous callback.

Working with Google Pub/Sub locally usually means:

- Spinning up an emulator container by hand.
- Remembering ports, project IDs and environment variables.
- Manually creating topics/subscriptions and DLQs.

With .NET Aspire you can define containers, but you still need to:

- Configure the emulator image and its ports.
- Keep emulator environment variables in sync across projects.
- Define topics/subscriptions/DLQs in a consistent way.

`MVFC.Aspire.Helpers.GcpPubSub` provides:

- `AddGcpPubSub(...)` to start the emulator.
- `WithProject(...)` to declare projects, topics, and subscriptions fluently.
- `AddGcpPubSubUI(...)` to add a simple web UI.
- `WithReference(...)` to wire projects to the emulator and/or UI.

## Overview

This project facilitates the configuration and integration of Google Pub/Sub in distributed .NET Aspire applications, providing extension methods to:

- Add the Google Pub/Sub emulator.
- Configure topics and subscriptions automatically.
- Support push and pull subscriptions.
- Provide an administration interface (UI) for management.

## Pub/Sub emulator advantages

- Simulates message flow between services locally.
- Supports testing push and pull subscriptions without depending on Google Cloud infrastructure.
- Facilitates development and debugging of asynchronous integrations.

### Push delivery to multiple consumers

```csharp
var first = builder.AddDotnetProject("first", "../FirstApi/FirstApi.csproj");
var second = builder.AddDotnetProject("second", "../SecondApi/SecondApi.csproj");

var pubSub = builder.AddGcpPubSub("pubsub")
    .WithProject("project", project => project
        .WithTopic("events", topic => topic
            .WithSubscription("first-subscription", subscription => subscription
                .WithPushEndpoint(first.GetEndpoint("http"), "/events"))
            .WithSubscription("second-subscription", subscription => subscription
                .WithPushEndpoint(second.GetEndpoint("http"), "/notifications"))));

first.WithReference(pubSub);
second.WithReference(pubSub);
```

Explicit destinations are independent of reference order. Configurations without a push route remain pull subscriptions, even when an endpoint reference is supplied.

## Compatible Images

- **Emulator**:
  - `thekevjames/gcloud-pubsub-emulator`
  - `messagebird/gcloud-pubsub-emulator`
- **UI**:
  - `echocode/gcp-pubsub-emulator-ui`

## Project Structure

- [`MVFC.Aspire.Helpers.GcpPubSub`](MVFC.Aspire.Helpers.GcpPubSub.csproj): Helpers and extensions library for Pub/Sub.

## Features

- Adds the Google Pub/Sub emulator.
- Creates topics and subscriptions according to configuration.
- Supports push and pull subscriptions.
- Provides a Pub/Sub administration interface (UI).
- Extension methods to facilitate AppHost configuration.
- Dead Letter (DLQ) support.

## Installation

```sh
dotnet add package MVFC.Aspire.Helpers.GcpPubSub
dotnet add package Aspire.Hosting.Dotnet --version 17.0.2
```

Commands and examples using `AddDotnetProject` target a .NET 10/11 AppHost on Aspire 17. For .NET 9 AppHosts, keep Aspire 13.6.5, omit `Aspire.Hosting.Dotnet` 17 and use `AddProject<Projects.MyApi>("api")`. Adjust the project path to your AppHost.

## Quick Aspire usage (AppHost)

```csharp
using Aspire.Hosting;
using MVFC.Aspire.Helpers.GcpPubSub;

var builder = DistributedApplication.CreateBuilder(args);
var api = builder.AddDotnetProject("api", "../MVFC.Aspire.Helpers.Playground.Api/MVFC.Aspire.Helpers.Playground.Api.csproj");

var gcpPubSub = builder.AddGcpPubSub("gcp-pubsub")
    .WithProject(projectId: "test-project", project => project
        .WithTopic(name: "test-topic", topic => topic
            .WithSubscription(name: "test-subscription", subscription => subscription
                .WithPushEndpoint(endpoint: api.GetEndpoint("http"), route: "/api/pub-sub-exit")
                .WithDeadLetter(topicName: "test-dead-letter-topic", maxDeliveryAttempts: 5)
                .WithAckDeadline(seconds: 300))
            .WithSubscription(name: "filtered-subscription", subscription => subscription
                .WithFilter(filter: "attributes.type = \"order\"")
                .WithAckDeadline(seconds: 60))))
    .WithWaitTimeout(seconds: 5)
    .WithConfigurationTimeout(seconds: 120);

var ui = builder.AddGcpPubSubUI("pubsub-ui")
    .WithReference(gcpPubSub)
    .WaitFor(gcpPubSub);

api.WithReference(gcpPubSub)
       .WaitFor(gcpPubSub);

await builder.Build().RunAsync();
```

## Topics and subscriptions configuration

### `WithProject` / `PubSubProjectConfigBuilder`

- `WithProject(projectId, configure)` – adds a GCP project (repeated calls accumulate).
- `WithTopic(name, configure)` – declares a topic inside the project (omitting `configure` creates a topic-only declaration).
- `WithSubscription(name, configure)` – declares a subscription inside the topic (omitting `configure` creates a pull subscription with defaults).

### `PubSubSubscriptionConfigBuilder`

| Method                                            | Description                                                         |
| ------------------------------------------------- | ------------------------------------------------------------------- |
| `WithPushEndpoint(endpoint, route)`               | Configures push delivery combining `endpoint` port and HTTP `route`. |
| `WithDeadLetter(topicName, maxDeliveryAttempts)`  | Configures dead-letter forwarding (default attempts: `5`).          |
| `WithAckDeadline(seconds)`                        | Sets the acknowledgment deadline in seconds (default: `300`).       |
| `WithFilter(filter)`                              | Sets a message attribute filter expression (e.g. `attributes.type = "order"`). Filtered subscriptions are created via `CreateSubscriptionAsync` because filters are immutable after creation. |

**Note:** If `DeadLetterTopic` is provided, the subscription `{DeadLetterTopic}-subscription` will be created automatically.

## Ports

- **Emulator port:** `8681`
- **UI port:** `8680`

## Topics and subscriptions diagram

```mermaid
graph TD
A[Pub/Sub Emulator]
B[test-topic]
C[test-subscription push]
D[test-subscription pull]
E[dead-letter-topic]
F[dead-letter-subscription]

A --> B
B --> C
B --> D
C --> E
E --> F
```

## Provisioning diagram

```mermaid
sequenceDiagram
    participant Aspire as .NET Aspire
    participant Container as Pub/Sub Emulator
    participant Configurator as Pub/Sub Configurator

    Aspire->>Container: Start with PUBSUBn_PROJECT declarations
    Note over Container: The image provisions declared topics and subscriptions
    Container-->>Aspire: HTTP health check passes
    Aspire->>Configurator: OnResourceReady
    Configurator->>Configurator: Validate all declarations and coalesce equivalent subscriptions
    Note over Configurator: Shared 60-second deadline for endpoint resolution and RPCs
    Configurator->>Aspire: Resolve emulator endpoint
    loop Each configured subscription
        opt Push route configured
            Configurator->>Aspire: Resolve configured PushEndpointReference port
        end
        Configurator->>Container: GetSubscription (bounded SDK retries)
        Configurator->>Container: UpdateSubscription (push, ack deadline, DLQ)
    end
    Configurator-->>Aspire: Configuration completed
```

## Public methods

- `AddGcpPubSub` – adds the emulator.  
- `AddGcpPubSubUI` – adds the Pub/Sub UI.  
- `WithProject` – declares a project, its topics, and its subscriptions fluently (repeated calls accumulate).  
- `WithWaitTimeout` – sets the emulator image initialization timeout in seconds; it does not change the subscription configuration deadline.
- `WithConfigurationTimeout` – sets the shared endpoint resolution and subscription configuration deadline per emulator, in seconds (default: 60); it does not change image initialization.
- `WithReference` – wires projects to emulator/UI and sets env vars.

## Default image

The default image is pinned to a tested SHA256 digest. Select another image/tag with `WithDockerImage(image, tag)` or Aspire image methods; the override clears the previous digest.

## Requirements

- .NET 9, 10 or 11
- Aspire.Hosting 13.6.5 on .NET 9; Aspire.Hosting 17.0.2 on .NET 10/11. AppHost examples use `Aspire.Hosting.Dotnet` 17 and `AddDotnetProject`; .NET 9 AppHosts retain the `ProjectResource` model.
- Docker running locally
- Google.Cloud.PubSub.V1 >= 3.40.0

## License

Apache-2.0
