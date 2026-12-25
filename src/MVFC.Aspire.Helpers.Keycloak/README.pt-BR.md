# MVFC.Aspire.Helpers.Keycloak

> 🇺🇸 [Read in English](README.md)

[![CI](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml)
[![codecov](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers/branch/main/graph/badge.svg)](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers)
[![License](https://img.shields.io/badge/license-Apache--2.0-blue)](../../LICENSE)
![Platform](https://img.shields.io/badge/.NET-9%20%7C%2010%20%7C%2011-blue)
![NuGet Version](https://img.shields.io/nuget/v/MVFC.Aspire.Helpers.Keycloak)
![NuGet Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.Keycloak)


Este pacote fornece métodos de extensão para o **.NET Aspire**, facilitando a integração, configuração e inicialização de um servidor **Keycloak** para gerenciar identidade e acesso no ambiente local.

Com ele, você pode não apenas inicializar um container Keycloak, como também injetar configurações (como `BaseUrl`, `Realm`, `ClientId`, etc.) e importar realms customizados (via seeds JSON) em tempo de desenvolvimento.

## Motivação

Chamadas repetidas de `WithRealm` acumulam os realms na ordem declarada.

O Keycloak é poderoso, mas montar um ambiente local costuma ser doloroso:

- Comandos docker enormes com variáveis de ambiente e flags de import.
- Import manual de realms, clients e usuários a partir de arquivos JSON.
- Repetição do mesmo setup para cada projeto novo ou demo.

Com o .NET Aspire você pode definir o container Keycloak, mas ainda precisa:

- Controlar credenciais de admin, portas e volumes.
- Definir uma forma repetível de semear realms/clients/usuários.
- Garantir que as aplicações esperem o Keycloak ficar pronto.

O `MVFC.Aspire.Helpers.Keycloak` transforma isso em uma API pequena e opinativa:

- `AddKeycloak(...)` sobe o Keycloak com defaults adequados para desenvolvimento.
- `WithRealm(...)`, `WithDataVolume(...)` centralizam as preocupações específicas do Keycloak.
- `project.WithReference(keycloak, ...)` faz o projeto esperar pelo Keycloak e o configura com as dependências corretas.

## Recursos e Funcionalidades

- **Server Embutido:** Inicia um container Keycloak oficial (atualmente `quay.io/keycloak/keycloak:26.1`).
- **Autenticação Padrão:** Opcional configuração com um `ClientId` pré-definido e seeds para desenvolvedor.
- **Porta Personalizável:** Mapeamento de portas fixo ou dinâmico pelo Aspire.
- **Injeção Transparente:** Adiciona endpoints de autenticação aos projetos `.WithReference()`, configurando URLs, realms e ClientIds como variáveis de ambiente.
- **Volume Persistente:** Opcionalmente salva o estado e as bases de dados internas.
- **Importação Dinâmica de Realm (Seeds):** Inicia seu ambiente de desenvolvimento populando Realms, Clients, Roles e Users via configuração de código.

## Instalação

Adicione o pacote ao projeto principal do AppHost do seu .NET Aspire:

```sh
dotnet add package MVFC.Aspire.Helpers.Keycloak
dotnet add package Aspire.Hosting.Dotnet --version 17.0.2
```

Os comandos e exemplos com `AddDotnetProject` usam um AppHost .NET 10/11 com Aspire 17. Em AppHosts .NET 9, mantenha Aspire 13.6.5, omita `Aspire.Hosting.Dotnet` 17 e use `AddProject<Projects.MyApi>("api")`. Ajuste o caminho do projeto ao seu AppHost.

*(Lembre-se de configurar a dependência para outros serviços, como as APIs que usarão as variáveis provisionadas!)*

## Uso rápido no Aspire (AppHost)

```csharp
using Aspire.Hosting;
using MVFC.Aspire.Helpers.Keycloak;

var builder = DistributedApplication.CreateBuilder(args);

var keycloak = builder.AddKeycloak("keycloak", httpPort: 8081)
    .WithAdminCredentials(username: "admin", password: "admin")
    .WithRealm(realmName: "my-app-realm", realm => realm
        .WithRole(name: "admin", description: "Acesso total")
        .WithClient(clientId: "my-api", client => client
            .WithSecret(secret: "api-secret-1234")
            .WithDirectAccessGrants(enabled: true))
        .WithGroup(name: "Admins", realmRoles: "admin")
        .WithUser(username: "marcus.admin", email: "marcus@myapp.com", user => user
            .WithName(firstName: "Marcus", lastName: "Admin")
            .WithTemporaryPassword(password: "Admin@123")
            .WithRealmRoles(roles: "admin")));

var api = builder.AddDotnetProject("api", "../Minha_Api/Minha_Api.csproj")
    .WithReference(keycloak, realmName: "my-app-realm", clientId: "my-api", clientSecret: "api-secret-1234")
    .WaitFor(keycloak);

await builder.Build().RunAsync();
```

## Usando a configuração injetada na API

Por padrão, ao usar `.WithReference(keycloak, realmName, clientId, clientSecret)`, o Aspire injeta as seguintes chaves no `IConfiguration`:

| Chave de Configuração   | Descrição                                     | Exemplo                 |
| ----------------------- | --------------------------------------------- | ----------------------- |
| `Keycloak:BaseUrl`      | URL completa de acesso ao container Keycloak. | `http://localhost:8081` |
| `Keycloak:Realm`        | Nome do Realm propagado do AppHost.           | `my-app-realm`         |
| `Keycloak:ClientId`     | ID do cliente OAuth/OpenID.                   | `my-api`             |
| `Keycloak:ClientSecret` | (Opcional) Secret vinculada ao ClientId.      | `api-secret-1234`       |

Exemplo no `Program.cs` da sua API:

```csharp
var baseUrl  = builder.Configuration["Keycloak:BaseUrl"];
var realm    = builder.Configuration["Keycloak:Realm"];
var clientId = builder.Configuration["Keycloak:ClientId"];

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = false; // desenvolvimento
        options.Audience = clientId;
        options.MetadataAddress = $"{baseUrl}/realms/{realm}/.well-known/openid-configuration";
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = $"{baseUrl}/realms/{realm}",
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidAudience = clientId
        };
    });

builder.Services.AddAuthorization();
```

## Diagrama de provisionamento

```mermaid
sequenceDiagram
    participant Aspire as .NET Aspire
    participant Container as Keycloak Container
    participant App as Consumer

    Aspire->>Aspire: BeforeStartEvent gera os arquivos JSON de realm a partir de WithRealm
    Aspire->>Container: Start Keycloak with import files and --import-realm
    Container->>Container: Import configured realms, clients, users and roles
    Aspire->>Container: Probe management endpoint /health/ready
    Container-->>Aspire: HTTP health check passes
    Aspire->>App: Start consumer with Keycloak settings (WaitFor)
```

## Opções do `AddKeycloak()`

| Parâmetro | Tipo | Descrição | Padrão |
| --- | --- | --- | --- |
| `name` | string | Nome obrigatório do recurso no Aspire. | — |
| `httpPort` | int | Porta HTTP exposta para os consumidores. | `8081` |
| `managementPort` | int | Porta de gerenciamento usada pelo health check `/health/ready`. | `9000` |

### Métodos adicionais

| Método | Chamado em | Descrição |
| --- | --- | --- |
| `WithDockerImage(image, tag)` | Recurso | Substitui a imagem do Keycloak. |
| `WithEnabled(enabled)` | Realm, usuário | Habilita ou desabilita o realm ou usuário na importação. |
| `WithServiceAccounts(enabled)` | Cliente | Habilita ou desabilita o fluxo client credentials. |
| `WithRedirectUris(uris)` | Cliente | Adiciona URIs de redirecionamento válidas. |
| `WithWebOrigins(origins)` | Cliente | Adiciona origens CORS permitidas. |
| `WithoutAudienceMapper()` | Cliente | Desabilita o mapper automático de audience. |

## Extensões Adicionais

- `.WithAdminCredentials(username, password)` – define as credenciais administrativas (padrão local: `admin`/`admin`).
- `.WithRealm(realmName, configure)` – declara de forma fluente um realm com roles, clients, groups e users, gera os JSONs antes da inicialização e habilita `--import-realm` (chamadas repetidas acumulam).
- `.WithImportStrategy(strategy)` – seleciona a estratégia de importação dos realms.
- `.WithDataVolume(volumeName)` – persiste os dados em um volume Docker nomeado.

## Requisitos

- .NET 9, 10 ou 11
- Aspire.Hosting 13.6.5 no .NET 9; Aspire.Hosting 17.0.2 no .NET 10/11. Exemplos de AppHost usam `Aspire.Hosting.Dotnet` 17 e `AddDotnetProject`; AppHosts .NET 9 mantêm o modelo `ProjectResource`.
- Docker em execução

## Licença

Apache-2.0
