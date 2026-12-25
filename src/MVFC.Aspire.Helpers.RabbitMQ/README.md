# MVFC.Aspire.Helpers.RabbitMQ

> 🇧🇷 [Leia em Português](README.pt-BR.md)

[![CI](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml)
[![codecov](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers/branch/main/graph/badge.svg)](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers)
[![License](https://img.shields.io/badge/license-Apache--2.0-blue)](../../LICENSE)
![Platform](https://img.shields.io/badge/.NET-9%20%7C%2010%20%7C%2011-blue)
![NuGet Version](https://img.shields.io/nuget/v/MVFC.Aspire.Helpers.RabbitMQ)
![NuGet Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.RabbitMQ)


Helper for integrating with RabbitMQ in .NET Aspire projects, including automatic creation of exchanges, queues, and dead letter queues.

## Motivation

Using RabbitMQ in local environments often requires:

- Maintaining a `definitions.json` with exchanges/queues/bindings.
- Manually loading that file or running `rabbitmqctl` commands.
- Repeating configuration for each Aspire solution.

With .NET Aspire you can start a RabbitMQ container, but you still need to:

- Configure users/passwords and management UI.
- Declare exchanges, queues and DLQs consistently.
- Keep connection details in sync with your applications.

`MVFC.Aspire.Helpers.RabbitMQ` wraps this into a fluent API:

- `AddRabbitMQ(...)` to provision RabbitMQ in Aspire.
- `WithExchange(...)` and `WithQueue(...)` to declare topology fluently (including multiple bindings per queue).
- `WithDataVolume(...)` and `WithCredentials(...)` for persistence and security.
- `project.WithReference(rabbitMQ)` to wire your services to the broker.

## Overview

MVFC.Aspire.Helpers.RabbitMQ is an extension library for .NET Aspire that facilitates integration with RabbitMQ. It provides extension methods to add RabbitMQ resources to your Aspire application, configure exchanges, queues, and dead letter queues, and setup references between projects.

## Project Structure

- [`MVFC.Aspire.Helpers.RabbitMQ`](MVFC.Aspire.Helpers.RabbitMQ.csproj): Helpers and extensions library for RabbitMQ.

## Features

- Adds a configured RabbitMQ container.
- Support for custom exchanges and queues via `WithExchange`/`WithQueue` (multiple bindings per queue supported).
- Support for dead letter exchanges (DLX).
- Support for message TTL per queue.
- Support for data persistence via Docker volume.
- Support for custom credentials.
- Support for the RabbitMQ Management UI.

## Compatible Images

- `rabbitmq`

## Installation

```sh
dotnet add package MVFC.Aspire.Helpers.RabbitMQ
dotnet add package Aspire.Hosting.Dotnet --version 17.0.2
```

Commands and examples using `AddDotnetProject` target a .NET 10/11 AppHost on Aspire 17. For .NET 9 AppHosts, keep Aspire 13.6.5, omit `Aspire.Hosting.Dotnet` 17 and use `AddProject<Projects.MyApi>("api")`. Adjust the project path to your AppHost.

## Quick Aspire usage (AppHost)

```csharp
using Aspire.Hosting;
using MVFC.Aspire.Helpers.RabbitMQ;

var builder = DistributedApplication.CreateBuilder(args);

var rabbitMQ = builder.AddRabbitMQ("rabbitmq")
    .WithCredentials(username: "admin", password: "password")
    .WithExchange(name: "test-exchange", type: "topic")
    .WithExchange(name: "dead-letter", type: "fanout")
    .WithQueue(name: "test-queue", queue => queue
        .WithBinding(exchangeName: "test-exchange", routingKey: "test.*")
        .WithDeadLetter(exchangeName: "dead-letter")
        .WithMessageTtl(milliseconds: 100))
    .WithQueue(name: "empty-queue", queue => queue
        .WithBinding(exchangeName: "test-exchange", routingKey: "empty.*"))
    .WithQueue(name: "dlq", queue => queue
        .WithBinding(exchangeName: "dead-letter"))
    .WithDataVolume(volumeName: "rabbit-mq");

builder.AddDotnetProject("api-example", "../MVFC.Aspire.Helpers.Playground.Api/MVFC.Aspire.Helpers.Playground.Api.csproj")
       .WithReference(rabbitMQ)
       .WaitFor(rabbitMQ);

await builder.Build().RunAsync();
```

## Provisioning diagram

```mermaid
sequenceDiagram
    participant Aspire as .NET Aspire
    participant Container as RabbitMQ Container
    participant App as Consumer

    Aspire->>Aspire: BeforeStartEvent generates and mounts definitions.json
    Aspire->>Container: Start container (rabbitmq:management)
    Container->>Container: Import exchanges, queues and bindings from definitions.json
    Container-->>Aspire: Resource running
    Aspire->>App: Start consumer with AMQP connection string (WaitFor)
```

## `AddRabbitMQ` parameters

- `name`: RabbitMQ resource name.  
- `amqpPort` *(optional)*: AMQP port (default `5672`).  
- `httpPort` *(optional)*: Management UI port (default `15672`).

## Fluent methods

| Method                                | Description                             |
| ------------------------------------- | --------------------------------------- |
| `WithDockerImage(image, tag)`         | Overrides the Docker image used.        |
| `WithCredentials(username, password)` | Defines username and password.          |
| `WithExchange(name, type, durable, autoDelete)` | Declares an exchange to be created (repeated calls accumulate). |
| `WithQueue(name, configure)`          | Declares a queue with fluent configuration (repeated calls accumulate). |
| `WithDataVolume(volumeName)`          | Enables persistence with Docker volume. |

## Exchanges and queues configuration

### `WithExchange` parameters

| Parameter    | Type   | Default    | Description                                   |
| ------------ | ------ | ---------- | --------------------------------------------- |
| `name`       | string | —          | Exchange name.                                |
| `type`       | string | `"direct"` | Type: `direct`, `topic`, `fanout`, `headers`. |
| `durable`    | bool   | `true`     | Durable across restarts.                      |
| `autoDelete` | bool   | `false`    | Auto delete when unused.                      |

### `RabbitMQQueueConfigBuilder` methods

| Method                                     | Description                                                                 |
| ------------------------------------------ | --------------------------------------------------------------------------- |
| `WithBinding(exchangeName, routingKey)`    | Adds a binding from an exchange to the queue (multiple bindings supported). |
| `WithDurable(durable = true)`              | Whether the queue survives broker restarts (default: `true`).               |
| `WithAutoDelete(autoDelete = true)`        | Whether the queue is auto-deleted when unused (default: `false`).           |
| `WithDeadLetter(exchangeName)`             | Dead letter exchange name.                                                  |
| `WithMessageTtl(milliseconds)`             | Message TTL in milliseconds.                                                |

## Other optional parameters

`WithReference` injects `ConnectionStrings:<resource-name>`; the section follows the resource name and there is no `connectionStringSection` parameter.

```json
{
  "ConnectionStrings": {
    "rabbitmq": "amqp://user:password@localhost:5672"
  }
}
```

## Requirements

- .NET 9, 10 or 11
- Aspire.Hosting 13.6.5 on .NET 9; Aspire.Hosting 17.0.2 on .NET 10/11. AppHost examples use `Aspire.Hosting.Dotnet` 17 and `AddDotnetProject`; .NET 9 AppHosts retain the `ProjectResource` model.
- Docker running locally

## License

Apache-2.0

## Authenticated connection references

The AMQP connection now includes the configured username and password, escaped as URI components. `WithReference` resolves the final credentials even when `WithCredentials` is called afterward. The password is represented by an Aspire secret parameter, rather than embedded in the manifest expression. The default virtual host remains `/`.

```csharp
var factory = new ConnectionFactory
{
    Uri = new Uri(configuration.GetConnectionString("rabbitmq")!),
};
await using var connection = await factory.CreateConnectionAsync();
```

Do not repeat `UserName` or `Password` in the consumer. Consumers that manually parse the previous host/port-only URI must account for AMQP user information. Treat the resolved connection string as a secret.
