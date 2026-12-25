# MVFC.Aspire.Helpers.Vault

> 🇧🇷 [Leia em Português](README.pt-BR.md)

[![CI](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml)
[![codecov](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers/branch/main/graph/badge.svg)](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers)
[![License](https://img.shields.io/badge/license-Apache--2.0-blue)](../../LICENSE)
![Platform](https://img.shields.io/badge/.NET-9%20%7C%2010%20%7C%2011-blue)
![NuGet Version](https://img.shields.io/nuget/v/MVFC.Aspire.Helpers.Vault)
![NuGet Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.Vault)

Helper for integrating **HashiCorp Vault** (dev mode) in .NET Aspire projects, with automatic provisioning of KV v2 secrets, ACL policies, and AppRole authentication.

## Motivation

Running HashiCorp Vault locally usually requires:

- Starting Vault manually in dev mode with a known root token.
- Executing `vault policy write`, `vault auth enable approle`, and `vault kv put` scripts.
- Sharing root tokens with applications locally — hiding permission issues that only appear in production.

`MVFC.Aspire.Helpers.Vault` encapsulates this into a fluent API so your consumers exercise the same AppRole login used in production:

- `AddVault(...)` to run Vault in memory with a generated root token.
- `WithSecret(...)`, `WithPolicy(...)`, and `WithAppRole(...)` to seed configuration from code.
- `consumer.WithVaultAppRole(vault, "orders-api")` to inject `VAULT_ADDR`, `VAULT_ROLE_ID`, and `VAULT_SECRET_ID` — never the root token.

## Features

- Runs `hashicorp/vault:2.2.3` in dev mode with health check on `/v1/sys/health`.
- Seeds ACL policies, AppRole mounts, roles, custom Role ID / Secret ID pairs, and KV v2 secrets via the HTTP API.
- Preserves exact JSON property casing when writing secrets (`JsonSerializerOptions.Default`).
- Idempotent AppRole mounting (checks `/v1/sys/auth` before mounting).
- Generates `RoleId` and `SecretId` in the AppHost so consumers receive them before Vault starts.
- Never exposes the root token to consumer services.
- Supports `amd64` and `arm64`.

## Compatible Images

- `hashicorp/vault:2.2.3`

## Installation

```sh
dotnet add package MVFC.Aspire.Helpers.Vault
dotnet add package Aspire.Hosting.Dotnet --version 17.0.2
```

Examples using `AddDotnetProject` target a .NET 10/11 AppHost on Aspire 17. For .NET 9 AppHosts, keep Aspire 13.6.5, omit `Aspire.Hosting.Dotnet` 17 and use `AddProject<Projects.MyApi>("api")`.

## Quick Aspire usage (AppHost)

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

## Consumer usage (VaultSharp)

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

## Provisioning diagram

```mermaid
sequenceDiagram
    participant Aspire as .NET Aspire
    participant Vault as HashiCorp Vault (dev)
    participant App as Consumer

    Aspire->>Vault: Start container with generated VAULT_DEV_ROOT_TOKEN_ID
    Vault-->>Aspire: /v1/sys/health returns healthy
    Aspire->>Vault: POST /v1/sys/policies/acl/{name}
    Aspire->>Vault: GET /v1/sys/auth (enable approle if missing)
    Aspire->>Vault: POST /v1/auth/approle/role/{name} + role-id + custom-secret-id
    Aspire->>Vault: POST /v1/secret/data/{path}
    Aspire->>App: Start consumer with VAULT_ADDR, VAULT_ROLE_ID, VAULT_SECRET_ID
```

## `AddVault` parameters

| Parameter | Type | Default | Description |
| --- | --- | --- | --- |
| `name` | `string` | — | Resource name in the AppHost. |
| `port` | `int?` | `null` | Optional host port mapped to container port `8200`. |

## Fluent methods

| Method | Description |
| --- | --- |
| `WithSecret(path, data)` | Writes a KV v2 secret under the default `secret/` mount. |
| `WithPolicy(name, hcl)` | Creates an ACL policy from HCL text. |
| `WithAppRole(name, policies...)` | Creates an AppRole bound to the specified policies. |
| `WithVaultAppRole(vault, appRole)` | Injects `VAULT_ADDR`, `VAULT_ROLE_ID`, and `VAULT_SECRET_ID` into a consumer. |
| `WithReference(vault)` | Adds a `ConnectionStrings:<name>` reference containing the Vault URL without credentials. |

## Environment variables injected by `WithVaultAppRole`

| Variable | Description |
| --- | --- |
| `VAULT_ADDR` | Vault HTTP endpoint URL. |
| `VAULT_ROLE_ID` | Generated AppRole identifier. |
| `VAULT_SECRET_ID` | Generated AppRole secret identifier. |

## Important notes

- **KV v2 policy path**: always include `data` in ACL paths (e.g. `secret/data/orders/*`).
- **In-memory storage**: Vault dev mode keeps all data in memory; secrets, policies, and roles are lost when the container restarts.
- **License**: `hashicorp/vault:2.2.3` is licensed under [BSL](https://github.com/hashicorp/vault/blob/main/LICENSE), allowing internal development and restricting competing commercial offerings.
- **Pending live Docker verification**: confirm dashboard restart re-seeding and that `WaitFor(vault)` only releases consumers after initialization completes.

## Requirements

- .NET 9, 10, or 11
- Aspire.Hosting 13.6.5 (.NET 9) or 17.0.2 (.NET 10/11)
- Docker running locally

## License

Apache-2.0
