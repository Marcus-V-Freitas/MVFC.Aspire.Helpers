# MVFC.Aspire.Helpers.Vault

> 🇺🇸 [Read in English](README.md)

[![CI](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml)
[![codecov](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers/branch/main/graph/badge.svg)](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers)
[![License](https://img.shields.io/badge/license-Apache--2.0-blue)](../../LICENSE)
![Platform](https://img.shields.io/badge/.NET-9%20%7C%2010%20%7C%2011-blue)
![NuGet Version](https://img.shields.io/nuget/v/MVFC.Aspire.Helpers.Vault)
![NuGet Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.Vault)

Helper para integração com **HashiCorp Vault** (modo dev) em projetos .NET Aspire, com provisionamento automático de segredos KV v2, políticas ACL e autenticação AppRole.

## Motivação

Rodar o HashiCorp Vault localmente costuma exigir:

- Subir o Vault manualmente em modo dev com um token root conhecido.
- Executar scripts `vault policy write`, `vault auth enable approle` e `vault kv put`.
- Compartilhar o token root com as aplicações localmente, escondendo erros de permissão que só aparecem em produção.

O `MVFC.Aspire.Helpers.Vault` encapsula esse fluxo em uma API fluente para que os serviços exercitem o mesmo login via AppRole da produção:

- `AddVault(...)` sobe o Vault em memória com um token root gerado automaticamente.
- `WithSecret(...)`, `WithPolicy(...)` e `WithAppRole(...)` declaram tudo em código.
- `consumer.WithVaultAppRole(vault, "orders-api")` injeta `VAULT_ADDR`, `VAULT_ROLE_ID` e `VAULT_SECRET_ID` — nunca o token root.

## Funcionalidades

- Executa `hashicorp/vault:2.2.3` em modo dev com health check em `/v1/sys/health`.
- Aplica políticas ACL, montagem do AppRole, roles, pares `RoleId`/`SecretId` customizados e segredos KV v2 via API HTTP.
- Preserva o casing exato das chaves JSON ao gravar segredos (`JsonSerializerOptions.Default`).
- Montagem idempotente do AppRole (consulta `/v1/sys/auth` antes de montar).
- Gera `RoleId` e `SecretId` no AppHost para injeção antes de o Vault iniciar.
- Nunca expõe o token root para as aplicações consumidoras.
- Suporte a `amd64` e `arm64`.

## Imagens compatíveis

- `hashicorp/vault:2.2.3`

## Instalação

```sh
dotnet add package MVFC.Aspire.Helpers.Vault
dotnet add package Aspire.Hosting.Dotnet --version 17.0.2
```

Exemplos com `AddDotnetProject` usam um AppHost .NET 10/11 com Aspire 17. Em AppHosts .NET 9, mantenha Aspire 13.6.5, omita `Aspire.Hosting.Dotnet` 17 e use `AddProject<Projects.MyApi>("api")`.

## Uso rápido no Aspire (AppHost)

```csharp
using Aspire.Hosting;
using MVFC.Aspire.Helpers.Vault;

var builder = DistributedApplication.CreateBuilder(args);

var vault = builder.AddVault("vault")
    .WithSecret("orders/api", new { ApiKey = "dev-key" })
    .WithPolicy("orders-read", """path "secret/data/orders/*" { capabilities = ["read"] }""")
    .WithAppRole("orders-api", "orders-read");

builder.AddDotnetProject("api", "../MyApi/MyApi.csproj")
    .WithVaultAppRole(vault, "orders-api")
    .WaitFor(vault);

await builder.Build().RunAsync();
```

## Consumo na API (VaultSharp)

```csharp
var settings = new VaultClientSettings(
    Environment.GetEnvironmentVariable("VAULT_ADDR"),
    new AppRoleAuthMethodInfo(
        Environment.GetEnvironmentVariable("VAULT_ROLE_ID"),
        Environment.GetEnvironmentVariable("VAULT_SECRET_ID")));

var client = new VaultClient(settings);
var secret = await client.V1.Secrets.KeyValue.V2
    .ReadSecretAsync("orders/api", mountPoint: "secret");
var apiKey = secret.Data.Data["ApiKey"];
```

## Diagrama de provisionamento

```mermaid
sequenceDiagram
    participant Aspire as .NET Aspire
    participant Vault as HashiCorp Vault (dev)
    participant App as Consumidor

    Aspire->>Vault: Sobe o contêiner com VAULT_DEV_ROOT_TOKEN_ID gerado
    Vault-->>Aspire: /v1/sys/health responde saudável
    Aspire->>Vault: POST /v1/sys/policies/acl/{name}
    Aspire->>Vault: GET /v1/sys/auth (habilita approle se ausente)
    Aspire->>Vault: POST /v1/auth/approle/role/{name} + role-id + custom-secret-id
    Aspire->>Vault: POST /v1/secret/data/{path}
    Aspire->>App: Inicia consumidor com VAULT_ADDR, VAULT_ROLE_ID e VAULT_SECRET_ID
```

## Parâmetros do `AddVault`

| Parâmetro | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `name` | `string` | — | Nome do recurso no AppHost. |
| `port` | `int?` | `null` | Porta opcional no host mapeada para `8200`. |

## Métodos fluentes

| Método | Descrição |
| --- | --- |
| `WithSecret(path, data)` | Grava um segredo KV v2 sob o mount padrão `secret/`. |
| `WithPolicy(name, hcl)` | Cria uma política ACL a partir de texto HCL. |
| `WithAppRole(name, policies...)` | Cria um AppRole vinculado às políticas informadas. |
| `WithVaultAppRole(vault, appRole)` | Injeta `VAULT_ADDR`, `VAULT_ROLE_ID` e `VAULT_SECRET_ID` no consumidor. |
| `WithReference(vault)` | Adiciona `ConnectionStrings:<name>` contendo a URL do Vault sem credenciais. |

## Variáveis de ambiente injetadas por `WithVaultAppRole`

| Variável | Descrição |
| --- | --- |
| `VAULT_ADDR` | Endereço HTTP do Vault. |
| `VAULT_ROLE_ID` | Identificador gerado para o AppRole. |
| `VAULT_SECRET_ID` | Segredo gerado para o AppRole. |

## Observações importantes

- **Caminho KV v2 na política**: inclua sempre `data` (ex.: `secret/data/orders/*`).
- **Armazenamento em memória**: o modo dev guarda tudo em memória; os dados somem ao reiniciar o contêiner.
- **Licença**: `hashicorp/vault:2.2.3` usa licença [BSL](https://github.com/hashicorp/vault/blob/main/LICENSE), permitindo uso interno e restringindo oferta comercial concorrente.
- **Pendente de teste com Docker**: confirme o comportamento ao reiniciar pelo dashboard e se `WaitFor(vault)` só libera os consumidores após os seeds.

## Requisitos

- .NET 9, 10 ou 11
- Aspire.Hosting 13.6.5 (.NET 9) ou 17.0.2 (.NET 10/11)
- Docker em execução

## Licença

Apache-2.0
