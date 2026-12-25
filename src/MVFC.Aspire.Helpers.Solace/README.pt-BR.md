# MVFC.Aspire.Helpers.Solace

> 🇺🇸 [Read in English](README.md)

[![CI](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml)
[![codecov](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers/branch/main/graph/badge.svg)](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers)
[![License](https://img.shields.io/badge/license-Apache--2.0-blue)](../../LICENSE)
![Platform](https://img.shields.io/badge/.NET-9%20%7C%2010%20%7C%2011-blue)
![NuGet Version](https://img.shields.io/nuget/v/MVFC.Aspire.Helpers.Solace)
![NuGet Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.Solace)

Helper para integração com **Solace Event Broker (Standard)** (`solace/solace-pubsub-standard:10.26.0`) em projetos .NET Aspire, com provisionamento automático de filas duráveis e assinaturas de tópicos via SEMP v2.

## Motivação

Subir o Solace Event Broker localmente normalmente exige:

- Lembrar dos argumentos obrigatórios do Docker (`--shm-size=1g`, `--ulimit nofile=2448:1048576`).
- Aguardar a prontidão de mensageria garantida na porta `5550`.
- Chamar a API SEMP v2 para criar filas e assinaturas de tópicos após o startup.
- Diferenciar erro HTTP `400` de objeto duplicado de um erro real de configuração.

O `MVFC.Aspire.Helpers.Solace` empacota esse fluxo em uma API fluente:

- `AddSolace(...)` configura o broker com memória compartilhada, limite de arquivos e health check.
- `WithQueues(...)` declara filas duráveis e assinaturas de tópicos provisionadas automaticamente via SEMP v2.
- `WithCredentials(...)` define a senha do usuário administrativo `admin`.
- `project.WithReference(solace)` injeta o endereço SMF (`tcp://host:port`).

## Funcionalidades

- Configura automaticamente `--shm-size=1g` e `--ulimit nofile=2448:1048576`.
- Health check em `/health-check/guaranteed-active` (porta `5550`).
- Provisiona filas duráveis (`non-exclusive`) e assinaturas com wildcard (ex.: `orders/>`) via SEMP v2.
- Provisionamento idempotente: ignora HTTP `400` quando o corpo contém `ALREADY_EXISTS`.
- Persistência opcional via `WithDataVolume(...)` em `/var/lib/solace`.
- Suporte a `amd64` e `arm64`.

## Imagens compatíveis

- `solace/solace-pubsub-standard:10.26.0` (`amd64`, `arm64`)

## Instalação

```sh
dotnet add package MVFC.Aspire.Helpers.Solace
dotnet add package Aspire.Hosting.Dotnet --version 17.0.2
```

Exemplos com `AddDotnetProject` usam um AppHost .NET 10/11 com Aspire 17. Em AppHosts .NET 9, mantenha Aspire 13.6.5, omita `Aspire.Hosting.Dotnet` 17 e use `AddProject<Projects.MyApi>("api")`.

## Uso rápido no Aspire (AppHost)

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

## Consumo na API (Solclient)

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

## Diagrama de provisionamento

```mermaid
sequenceDiagram
    participant Aspire as .NET Aspire
    participant Solace as Solace Broker
    participant App as Consumidor

    Aspire->>Solace: Sobe contêiner (--shm-size=1g, --ulimit nofile=2448:1048576)
    Solace-->>Aspire: /health-check/guaranteed-active responde saudável
    Aspire->>Solace: POST /SEMP/v2/config/msgVpns/default/queues (Basic auth)
    Aspire->>Solace: POST .../queues/{name}/subscriptions
    Aspire->>App: Inicia consumidor com tcp://host:port (WaitFor)
```

## Parâmetros do `AddSolace`

| Parâmetro | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `name` | `string` | — | Nome do recurso no AppHost. |
| `smfPort` | `int?` | `null` | Porta opcional no host mapeada para `55555` (SMF). |
| `sempPort` | `int?` | `null` | Porta opcional no host mapeada para `8080` (SEMP v2). |

## Métodos fluentes

| Método | Descrição |
| --- | --- |
| `WithCredentials(password)` | Define a senha do usuário administrativo `admin`. |
| `WithQueues(queues...)` | Declara filas duráveis e assinaturas de tópicos na VPN `default`. |
| `WithDataVolume(volumeName)` | Persiste configuração e mensagens em `/var/lib/solace`. |
| `WithReference(solace)` | Injeta `ConnectionStrings:<name>` contendo `tcp://<host>:<port>`. |

## `SolaceQueueConfig`

| Parâmetro | Tipo | Descrição |
| --- | --- | --- |
| `Name` | `string` | Nome da fila criada na VPN `default`. |
| `Topics` | `IReadOnlyList<string>` | Assinaturas de tópicos (aceita wildcards como `orders/>`). |

## Formato da connection string

```text
tcp://<host>:<port>
```

## Avisos importantes

- **Consumo de recursos**: reserve cerca de 2 CPUs e 3,4 GB de RAM para o contêiner do Solace.
- **Licença**: confirme a [licença não produtiva da Solace](https://solace.com/non-production-software-license) antes de rodar testes de integração no CI.
- **Pendente de teste com Docker**: valide o texto `ALREADY_EXISTS`, conexão do usuário `default` sem senha e permissões de `/var/lib/solace` (UID `1000001`).

## Requisitos

- .NET 9, 10 ou 11
- Aspire.Hosting 13.6.5 (.NET 9) ou 17.0.2 (.NET 10/11)
- Docker em execução

## Licença

Apache-2.0
