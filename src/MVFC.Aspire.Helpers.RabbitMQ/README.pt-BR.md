# MVFC.Aspire.Helpers.RabbitMQ

> 🇺🇸 [Read in English](README.md)

[![CI](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml)
[![codecov](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers/branch/main/graph/badge.svg)](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers)
[![License](https://img.shields.io/badge/license-Apache--2.0-blue)](../../LICENSE)
![Platform](https://img.shields.io/badge/.NET-9%20%7C%2010%20%7C%2011-blue)
![NuGet Version](https://img.shields.io/nuget/v/MVFC.Aspire.Helpers.RabbitMQ)
![NuGet Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.RabbitMQ)


Helper para integração com RabbitMQ em projetos .NET Aspire, incluindo criação automática de exchanges, queues e dead letter queues.

## Motivação

Usar RabbitMQ em ambientes locais normalmente requer:

- Manter um `definitions.json` com exchanges/queues/bindings.
- Carregar esse arquivo manualmente ou rodar comandos `rabbitmqctl`.
- Repetir a configuração para cada solução Aspire.

Com o .NET Aspire você pode subir o container do RabbitMQ, mas ainda precisa:

- Configurar usuários/senhas e a interface de gerenciamento.
- Declarar exchanges, queues e DLQs de forma consistente.
- Manter os detalhes de conexão sincronizados com as aplicações.

O `MVFC.Aspire.Helpers.RabbitMQ` empacota tudo em uma API fluente:

- `AddRabbitMQ(...)` para provisionar o RabbitMQ no Aspire.
- `WithExchange(...)` e `WithQueue(...)` para declarar a topologia de forma fluente (incluindo múltiplos bindings por fila).
- `WithDataVolume(...)` e `WithCredentials(...)` para persistência e segurança.
- `project.WithReference(rabbitMQ)` para ligar os serviços ao broker.

## Visão Geral

O MVFC.Aspire.Helpers.RabbitMQ é uma biblioteca de extensão para o .NET Aspire que facilita a integração com o RabbitMQ. Ele fornece métodos de extensão para adicionar recursos RabbitMQ ao seu aplicativo Aspire, configurar exchanges, queues e dead letter queues, e configurar referências entre projetos.

## Estrutura do Projeto

- [`MVFC.Aspire.Helpers.RabbitMQ`](MVFC.Aspire.Helpers.RabbitMQ.csproj): Biblioteca de helpers e extensões para RabbitMQ.

## Funcionalidades

- Adiciona um container RabbitMQ configurado.
- Suporte a exchanges e queues customizadas via `WithExchange`/`WithQueue` (múltiplos bindings por fila suportados).
- Suporte a dead letter exchanges (DLX).
- Suporte a TTL de mensagens por fila.
- Suporte a persistência de dados via volume Docker.
- Suporte a credenciais customizadas.
- Suporte ao RabbitMQ Management UI.

### Imagens compatíveis

- `rabbitmq`

## Instalação

```sh
dotnet add package MVFC.Aspire.Helpers.RabbitMQ
dotnet add package Aspire.Hosting.Dotnet --version 17.0.2
```

Os comandos e exemplos com `AddDotnetProject` usam um AppHost .NET 10/11 com Aspire 17. Em AppHosts .NET 9, mantenha Aspire 13.6.5, omita `Aspire.Hosting.Dotnet` 17 e use `AddProject<Projects.MyApi>("api")`. Ajuste o caminho do projeto ao seu AppHost.

## Uso rápido no Aspire (AppHost)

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

builder.AddDotnetProject("api-exemplo", "../MVFC.Aspire.Helpers.Playground.Api/MVFC.Aspire.Helpers.Playground.Api.csproj")
       .WithReference(rabbitMQ)
       .WaitFor(rabbitMQ);

await builder.Build().RunAsync();
```

## Diagrama de provisionamento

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

## Principais parâmetros do `AddRabbitMQ`

- `name`: Nome do recurso RabbitMQ.
- `amqpPort` *(opcional)*: Porta AMQP (padrão: `5672`).
- `httpPort` *(opcional)*: Porta do Management UI (padrão: `15672`).

## Métodos Fluentes

| Método                                | Descrição                                |
| ------------------------------------- | ---------------------------------------- |
| `WithDockerImage(image, tag)`         | Substitui a imagem Docker utilizada.     |
| `WithCredentials(username, password)` | Define usuário e senha.                  |
| `WithExchange(name, type, durable, autoDelete)` | Declara um exchange a ser criado (chamadas repetidas acumulam). |
| `WithQueue(name, configure)`          | Declara uma fila com configuração fluente (chamadas repetidas acumulam). |
| `WithDataVolume(volumeName)`          | Habilita persistência com volume Docker. |

## Configuração de Exchanges e Queues

### Parâmetros de `WithExchange`

| Parâmetro    | Tipo   | Padrão     | Descrição                                     |
| ------------ | ------ | ---------- | --------------------------------------------- |
| `name`       | string | —          | Nome do exchange.                             |
| `type`       | string | `"direct"` | Tipo: `direct`, `topic`, `fanout`, `headers`. |
| `durable`    | bool   | `true`     | Durável entre reinicializações.               |
| `autoDelete` | bool   | `false`    | Auto deletar quando não utilizado.            |

### Métodos de `RabbitMQQueueConfigBuilder`

| Método                                     | Descrição                                                                       |
| ------------------------------------------ | ------------------------------------------------------------------------------- |
| `WithBinding(exchangeName, routingKey)`    | Adiciona um binding de um exchange para a fila (múltiplos bindings suportados). |
| `WithDurable(durable = true)`              | Define se a fila sobrevive a reinicializações (padrão: `true`).                 |
| `WithAutoDelete(autoDelete = true)`        | Define se a fila é removida quando não utilizada (padrão: `false`).             |
| `WithDeadLetter(exchangeName)`             | Exchange de dead letter.                                                        |
| `WithMessageTtl(milliseconds)`             | TTL de mensagens em milissegundos.                                              |

## Parâmetros opcionais

`WithReference` injeta `ConnectionStrings:<nome-do-recurso>`; a seção é determinada pelo nome do recurso e não há parâmetro `connectionStringSection`.

```json
{
  "ConnectionStrings": {
    "rabbitmq": "amqp://user:password@localhost:5672"
  }
}
```

## Requisitos

- .NET 9, 10 ou 11
- Aspire.Hosting 13.6.5 no .NET 9; Aspire.Hosting 17.0.2 no .NET 10/11. Exemplos de AppHost usam `Aspire.Hosting.Dotnet` 17 e `AddDotnetProject`; AppHosts .NET 9 mantêm o modelo `ProjectResource`.
- Docker em execução

## Licença

Apache-2.0

## Referências com autenticação

A conexão AMQP agora inclui o usuário e a senha configurados, escapados como componentes de URI. `WithReference` resolve as credenciais finais mesmo quando `WithCredentials` é chamado depois. A senha usa um parâmetro secreto do Aspire, sem ser incorporada à expressão do manifest. O virtual host padrão continua `/`.

```csharp
var factory = new ConnectionFactory
{
    Uri = new Uri(configuration.GetConnectionString("rabbitmq")!),
};
await using var connection = await factory.CreateConnectionAsync();
```

Não repita `UserName` ou `Password` no consumidor. Consumidores que interpretavam manualmente a URI anterior, contendo somente host/porta, devem considerar as credenciais AMQP. Trate a conexão resolvida como segredo.
