# MVFC.Aspire.Helpers.Db2

> 🇺🇸 [Read in English](README.md)

[![CI](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml)
[![codecov](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers/branch/main/graph/badge.svg)](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers)
[![License](https://img.shields.io/badge/license-Apache--2.0-blue)](../../LICENSE)
![Platform](https://img.shields.io/badge/.NET-9%20%7C%2010%20%7C%2011-blue)
![NuGet Version](https://img.shields.io/nuget/v/MVFC.Aspire.Helpers.Db2)
![NuGet Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.Db2)

Helper para integração com **IBM Db2 Community Edition** (`icr.io/db2_community/db2:12.1.6.0`) em projetos .NET Aspire, com aceite explícito de licença e health check baseado no log de inicialização.

## Motivação

Rodar o IBM Db2 em contêiner traz duas dificuldades comuns:

- A porta TCP `50000` pode abrir antes de a instância e o banco terminarem de inicializar, gerando erros prematuros de conexão.
- Depender do driver nativo da IBM dentro do helper Aspire adicionaria dependências pesadas e específicas de plataforma.

O `MVFC.Aspire.Helpers.Db2` resolve os dois pontos:

- `AddDb2(...)` valida o limite de 8 caracteres do nome do banco e exige `AcceptLicense()`.
- O health check `Db2SetupHealthCheck` observa o log do contêiner até aparecer `"Setup has completed."` — o mesmo sinal usado pelo Testcontainers para .NET — sem precisar do driver nativo no AppHost.
- `project.WithReference(db2)` injeta a connection string no formato do `Net.IBM.Data.Db2`.

## Funcionalidades

- Exige `AcceptLicense()` antes da inicialização (`BeforeStartEvent`).
- Valida o comprimento do nome do banco (`<= 8` caracteres).
- Health check baseado em log (`"Setup has completed."`) sem dependência do driver nativo.
- Reinicia o observador de logs caso o stream termine antes da conclusão do setup.
- Configura `--privileged`, exigido pela imagem do IBM Db2.
- Persistência opcional via `WithDataVolume(...)` em `/database`.

## Imagens compatíveis

- `icr.io/db2_community/db2:12.1.6.0` (`amd64`, `s390x` — sem imagem ARM64 nativa, ~1,6 GB comprimida)

## Instalação

```sh
dotnet add package MVFC.Aspire.Helpers.Db2
dotnet add package Aspire.Hosting.Dotnet --version 17.0.2
```

Exemplos com `AddDotnetProject` usam um AppHost .NET 10/11 com Aspire 17. Em AppHosts .NET 9, mantenha Aspire 13.6.5, omita `Aspire.Hosting.Dotnet` 17 e use `AddProject<Projects.MyApi>("api")`.

## Uso rápido no Aspire (AppHost)

```csharp
using Aspire.Hosting;
using MVFC.Aspire.Helpers.Db2;

var builder = DistributedApplication.CreateBuilder(args);

var db2 = builder.AddDb2("db2", database: "ORDERS")
    .AcceptLicense()
    .WithCredentials("sua-senha")
    .WithDataVolume("db2-data");

builder.AddDotnetProject("api", "../MyApi/MyApi.csproj")
    .WithReference(db2)
    .WaitFor(db2);

await builder.Build().RunAsync();
```

## Consumo na API (`Net.IBM.Data.Db2`)

```csharp
var connectionString = configuration.GetConnectionString("db2");
using var connection = new DB2Connection(connectionString);
await connection.OpenAsync();
```

## Diagrama de provisionamento

```mermaid
sequenceDiagram
    participant Aspire as .NET Aspire
    participant Db2 as Contêiner IBM Db2
    participant App as Consumidor

    Aspire->>Aspire: BeforeStartEvent valida AcceptLicense()
    Aspire->>Db2: Sobe contêiner (--privileged)
    Db2->>Db2: Inicializa instância db2inst1 e banco
    Aspire->>Db2: Monitora logs até "Setup has completed."
    Db2-->>Aspire: Mensagem exibida (Healthy)
    Aspire->>App: Inicia consumidor com connection string Db2 (WaitFor)
```

## Parâmetros do `AddDb2`

| Parâmetro | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `name` | `string` | — | Nome do recurso no AppHost. |
| `database` | `string` | — | Nome do banco criado no primeiro startup (máx. 8 caracteres). |
| `port` | `int?` | `null` | Porta opcional no host mapeada para `50000`. |

## Métodos fluentes

| Método | Descrição |
| --- | --- |
| `AcceptLicense()` | Registra o aceite dos termos da edição Db2 Community (`LICENSE=accept`). |
| `WithCredentials(password)` | Define a senha do usuário da instância `db2inst1`. |
| `WithDataVolume(volumeName)` | Persiste os bancos em `/database`, evitando novo setup nas próximas execuções. |
| `WithReference(db2)` | Injeta `ConnectionStrings:<name>` no consumidor. |

## Formato da connection string

```text
Server=<host>:<port>;Database=ORDERS;UID=db2inst1;PWD=<password>;
```

## Avisos importantes

- **Contêiner privilegiado**: o Db2 exige `--privileged`, que concede acesso amplo ao host. Em algumas empresas isso é proibido.
- **Sem redistribuição**: o pacote apenas referencia `icr.io/db2_community/db2`.
- **Uso em CI**: o uso não produtivo em CI não está confirmado. Mantenha testes de integração fora do CI até confirmação.
- **Arquiteturas e tamanho**: apenas `amd64` e `s390x` (~1,6 GB comprimida).
- **Pendente de teste com Docker**: confirme se `"Setup has completed."` também aparece na segunda execução ao reutilizar um volume de `WithDataVolume`.

## Requisitos

- .NET 9, 10 ou 11
- Aspire.Hosting 13.6.5 (.NET 9) ou 17.0.2 (.NET 10/11)
- Docker em execução com suporte a `--privileged`

## Licença

Apache-2.0
