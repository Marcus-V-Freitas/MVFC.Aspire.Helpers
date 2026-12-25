# MVFC.Aspire.Helpers.IbmMQ

> 🇺🇸 [Read in English](README.md)

[![CI](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml)
[![codecov](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers/branch/main/graph/badge.svg)](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers)
[![License](https://img.shields.io/badge/license-Apache--2.0-blue)](../../LICENSE)
![Platform](https://img.shields.io/badge/.NET-9%20%7C%2010%20%7C%2011-blue)
![NuGet Version](https://img.shields.io/nuget/v/MVFC.Aspire.Helpers.IbmMQ)
![NuGet Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.IbmMQ)

Helper para integração com **IBM MQ** (`icr.io/ibm-messaging/mq:9.4.5.1-r1`) em projetos .NET Aspire, com criação automática de filas locais, permissões para o grupo `mqclient` e fila de backout opcional.

## Motivação

Configurar o IBM MQ localmente costuma exigir:

- Escrever scripts MQSC (`DEFINE QLOCAL`, `SET AUTHREC`, `ALTER QLOCAL`) manualmente.
- Conceder permissões ao grupo `mqclient` para qualquer fila fora de `DEV.**`.
- Lidar com a substituição da variável obsoleta `MQ_APP_PASSWORD` pelo arquivo `/run/secrets/mqAppPassword`.
- Garantir o aceite explícito da licença da IBM antes de subir o contêiner.

O `MVFC.Aspire.Helpers.IbmMQ` simplifica tudo em uma API fluente:

- `AddIbmMQ(...)` registra o queue manager e exige aceite explícito da licença.
- `AcceptLicense()` registra que o autor do AppHost aceita os termos da IBM.
- `WithQueues(...)` gera o script MQSC validado com permissões `PUT`, `GET`, `INQ` e `BROWSE`.
- `project.WithReference(mq)` injeta a connection string formatada para o `IBMMQDotnetClient`.

## Funcionalidades

- Exige `AcceptLicense()` antes da inicialização (`BeforeStartEvent`).
- Gera script MQSC validado (`20-aspire.mqsc`), prevenindo injeção de MQSC.
- Concede automaticamente permissões ao grupo `mqclient` em todas as filas e filas de backout.
- Suporte a fila de backout por fila (`BOQNAME` / `BOTHRESH`).
- Monta a senha do usuário `app` em `/run/secrets/mqAppPassword`.
- Health check via endpoint Prometheus `/metrics` na porta `9157`.
- Persistência opcional via `WithDataVolume(...)` em `/mnt/mqm`.

## Imagens compatíveis

- `icr.io/ibm-messaging/mq:9.4.5.1-r1` (`amd64`, `s390x`, `ppc64le` — sem imagem ARM64 nativa)

## Instalação

```sh
dotnet add package MVFC.Aspire.Helpers.IbmMQ
dotnet add package Aspire.Hosting.Dotnet --version 17.0.2
```

Exemplos com `AddDotnetProject` usam um AppHost .NET 10/11 com Aspire 17. Em AppHosts .NET 9, mantenha Aspire 13.6.5, omita `Aspire.Hosting.Dotnet` 17 e use `AddProject<Projects.MyApi>("api")`.

## Uso rápido no Aspire (AppHost)

```csharp
using Aspire.Hosting;
using MVFC.Aspire.Helpers.IbmMQ;

var builder = DistributedApplication.CreateBuilder(args);

var mq = builder.AddIbmMQ("mq", queueManager: "QM1")
    .AcceptLicense()
    .WithCredentials("sua-senha")
    .WithQueues(
        new IbmMQQueueConfig("ORDERS.IN", BackoutQueue: "ORDERS.BACKOUT", BackoutThreshold: 3),
        new IbmMQQueueConfig("ORDERS.OUT"))
    .WithDataVolume("mq-data");

builder.AddDotnetProject("api", "../MyApi/MyApi.csproj")
    .WithReference(mq)
    .WaitFor(mq);

await builder.Build().RunAsync();
```

## Consumo na API (IBMMQDotnetClient)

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

## Diagrama de provisionamento

```mermaid
sequenceDiagram
    participant Aspire as .NET Aspire
    participant MQ as Contêiner IBM MQ
    participant App as Consumidor

    Aspire->>Aspire: BeforeStartEvent valida AcceptLicense()
    Aspire->>Aspire: Monta /run/secrets/mqAppPassword e /etc/mqm/20-aspire.mqsc
    Aspire->>MQ: Sobe contêiner (icr.io/ibm-messaging/mq:9.4.5.1-r1)
    MQ->>MQ: Cria queue manager e executa 20-aspire.mqsc
    MQ-->>Aspire: Endpoint /metrics responde saudável
    Aspire->>App: Inicia consumidor com connection string (WaitFor)
```

## Parâmetros do `AddIbmMQ`

| Parâmetro | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `name` | `string` | — | Nome do recurso no AppHost. |
| `queueManager` | `string` | `"QM1"` | Nome do queue manager (`MQ_QMGR_NAME`). |
| `port` | `int?` | `null` | Porta opcional no host mapeada para `1414`. |

## Métodos fluentes

| Método | Descrição |
| --- | --- |
| `AcceptLicense()` | Registra o aceite dos termos do IBM MQ Advanced for Developers (`LICENSE=accept`). |
| `WithCredentials(password)` | Define a senha do usuário `app`. |
| `WithQueues(queues...)` | Declara filas locais e filas de backout opcionais. |
| `WithDataVolume(volumeName)` | Persiste os dados do queue manager em `/mnt/mqm`. |
| `WithReference(mq)` | Injeta `ConnectionStrings:<name>` no consumidor. |

## `IbmMQQueueConfig`

| Parâmetro | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `Name` | `string` | — | Nome válido de fila IBM MQ (1–48 caracteres: alfanumérico ASCII, `.`, `_`, `/`, `%`). |
| `BackoutQueue` | `string?` | `null` | Fila de backout opcional (`BOQNAME`), criada automaticamente. |
| `BackoutThreshold` | `int` | `3` | Limite de rollbacks (`BOTHRESH`); deve ser no mínimo `1` quando há fila de backout. |

## Formato da connection string

```text
Host=<host>;Port=<port>;QueueManager=QM1;Channel=DEV.APP.SVRCONN;Username=app;Password=<password>
```

## Avisos importantes

- **Sem redistribuição**: o pacote apenas referencia `icr.io/ibm-messaging/mq`. Confira o texto da licença na própria imagem com `LICENSE=view`.
- **Uso em CI**: a licença permite desenvolvimento interno e testes unitários na máquina do desenvolvedor; o uso em CI não está claro. Mantenha testes de integração fora do CI até confirmação.
- **Telemetria**: o envio de métricas de implantação e uso vem ligado por padrão. Veja [como desligar](http://ibm.biz/mq-usage-metrics).
- **Backout queue vs. DLQ**: no MQ, a dead-letter queue é do queue manager inteiro; o tratamento por fila usa `BackoutQueue` e fica a cargo do cliente.
- **Mudanças com volume**: o MQSC roda na criação do queue manager; alterações nas filas podem não ser aplicadas ao reutilizar um volume existente.
- **Pendente de teste com Docker**: valide o carregamento de `/run/secrets/mqAppPassword` e se `/metrics` só responde após as filas existirem.

## Requisitos

- .NET 9, 10 ou 11
- Aspire.Hosting 13.6.5 (.NET 9) ou 17.0.2 (.NET 10/11)
- Docker em execução (`amd64` / emulação em Apple Silicon)

## Licença

Apache-2.0
