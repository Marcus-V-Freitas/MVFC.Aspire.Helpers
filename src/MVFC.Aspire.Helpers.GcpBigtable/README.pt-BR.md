# MVFC.Aspire.Helpers.GcpBigtable

> 🇺🇸 [Read in English](README.md)

[![CI](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml)
[![codecov](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers/branch/main/graph/badge.svg)](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers)
[![License](https://img.shields.io/badge/license-Apache--2.0-blue)](../../LICENSE)
![Platform](https://img.shields.io/badge/.NET-9%20%7C%2010%20%7C%2011-blue)
![NuGet Version](https://img.shields.io/nuget/v/MVFC.Aspire.Helpers.GcpBigtable)
![NuGet Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.GcpBigtable)

Integração do emulador Google Cloud Bigtable com .NET Aspire, provisionamento aditivo de tabelas e seed binário repetível.

## Motivação

Clientes locais precisam de um endpoint, tabelas e famílias de colunas antes de iniciar. O helper declara esses requisitos no AppHost e oferece espera explícita pela inicialização para consumidores que dependem dos dados de seed.

## Visão Geral

- `AddGcpBigtable` registra o emulador oficial com health check TCP.
- `WithBigtableConfigs` cria tabelas ausentes e adiciona famílias de colunas, preservando dados e famílias existentes.
- `WithDataSeed` grava chaves, qualificadores e valores binários em lotes de até 100 linhas.
- `WithReference` injeta a variável oficial do SDK e uma connection string nomeada.
- `WaitForInitialization` bloqueia o início do consumidor até a prontidão TCP, o provisionamento e o seed.

## Imagens Compatíveis

A imagem padrão é `gcr.io/google.com/cloudsdktool/google-cloud-cli:emulators`, fixada pelo digest de [BigtableDefaults.cs](BigtableDefaults.cs). O emulador escuta na porta interna `8086` e exige contêineres Linux. `WithDockerImage(image, tag)` sobrescreve a imagem; alterar a tag remove o digest anterior. O digest identifica a imagem, sem garantir segurança ou suporte.

## Estrutura do Projeto

- [Models](Models): declarações imutáveis de tabelas e células binárias.
- [Resources](Resources): recurso Aspire e expressão de conexão.
- [Processors](Processors): validação, provisionamento aditivo e execução de seed.
- [Annotations](Annotations): inicialização compartilhada e referências.
- [HealthChecks](HealthChecks): verificação de conectividade TCP.

## Instalação

```sh
dotnet add package MVFC.Aspire.Helpers.GcpBigtable
```

Os assets atendem .NET 9, 10 e 11. O .NET 9 usa Aspire 13.6.5; .NET 10/11 usam Aspire 17. O AppHost moderno com projetos por caminho também referencia `Aspire.Hosting.Dotnet` 17.0.2. Consulte a [matriz de compatibilidade](../../docs/runtime-contracts.pt-BR.md).

## Uso

Adicione aos usings globais do AppHost:

```csharp
global using Google.Protobuf;
global using MVFC.Aspire.Helpers.GcpBigtable;
global using MVFC.Aspire.Helpers.GcpBigtable.Models;
```

Configure os recursos antes de construir a aplicação:

```csharp
var builder = DistributedApplication.CreateBuilder(args);
var api = builder.AddDotnetProject("api", "../MyApi/MyApi.csproj");
var bigtable = builder.AddGcpBigtable("bigtable")
    .WithBigtableConfigs(new BigtableConfig("test-project", "dev-instance",
        new BigtableTableConfig("users", "profile")))
    .WithDataSeed(new BigtableSeed("test-project", "dev-instance", "users",
        new BigtableSeedRow(ByteString.CopyFromUtf8("alice"),
            new BigtableSeedCell("profile", ByteString.CopyFromUtf8("name"),
                ByteString.CopyFromUtf8("Alice")))))
    .WithConfigurationTimeout(60);

api.WithReference(bigtable).WaitForInitialization(bigtable);
await builder.Build().RunAsync();
```

As configurações podem vir antes ou depois das referências e esperas, mas devem estar finalizadas antes do início. Declarações repetidas unem suas famílias. O destino do seed, incluindo suas famílias, precisa estar declarado. Configurações inválidas e valores conflitantes para a mesma versão de célula falham antes de qualquer alteração remota.

## Compatibilidade com o SDK

`WithReference` injeta `BIGTABLE_EMULATOR_HOST=host:port` e `ConnectionStrings__<nome-do-recurso>=host:port`. O helper não altera variáveis do processo AppHost nem inventa variáveis de projeto ou instância para o SDK. Configure os identificadores de projeto, instância e tabela na aplicação consumidora.

O SDK .NET ignora variáveis de emuladores quando a detecção não está habilitada. Na API, referencie `Google.Cloud.Bigtable.V2` e use:

```csharp
var client = new BigtableClientBuilder
{
    EmulatorDetection = EmulatorDetection.EmulatorOnly,
}.Build();
var table = TableName.FromProjectInstanceTable("test-project", "dev-instance", "users");
var row = await client.ReadRowAsync(table, "alice");
```

`BigtableClientBuilder` pertence a `Google.Cloud.Bigtable.V2`, `EmulatorDetection` a `Google.Api.Gax` e `TableName` a `Google.Cloud.Bigtable.Common.V2`. Use aliases se outros SDKs expuserem tipos com o mesmo nome. A conexão nomeada também pode configurar explicitamente o endpoint de um cliente local com credenciais de canal inseguras.

Cada consumidor pode usar um endpoint pela variável do SDK. Referenciar um segundo emulador no mesmo consumidor lança erro para evitar substituição silenciosa. Vários consumidores podem compartilhar um emulador. Para acessar vários emuladores na mesma aplicação, configure clientes separados explicitamente pelas conexões nomeadas, sem usar essa sobrecarga de referência baseada em ambiente.

## Prontidão, cancelamento e semântica do seed

```mermaid
sequenceDiagram
    participant Aspire as .NET Aspire
    participant Bigtable as Emulador Bigtable
    participant App as Consumidor

    Aspire->>Bigtable: Sobe contêiner (porta 8086)
    Bigtable-->>Aspire: Health check TCP pronto
    Aspire->>Bigtable: Cria tabelas e famílias de colunas ausentes
    Aspire->>Bigtable: Grava linhas de seed binárias em lotes (até 100)
    Aspire->>App: Libera WaitForInitialization com BIGTABLE_EMULATOR_HOST
```

`WaitFor(bigtable)` verifica somente TCP. `WithReference` fornece configuração sem adicionar espera de inicialização. `WaitForInitialization(bigtable)` adiciona a dependência e exige a conclusão bem-sucedida da inicialização. Ela também começa quando o emulador fica pronto, mesmo sem consumidores. Evite ciclos entre o emulador e um consumidor que espera por ele.

Uma única tarefa é compartilhada por recurso durante a execução do AppHost. Consumidores observam o mesmo resultado. Cancelar uma espera não cancela o trabalho compartilhado; encerrar a aplicação cancela. Falhas ficam registradas e outro consumidor não repete automaticamente escritas parciais. O prazo padrão de 60 segundos engloba resolução do endpoint, construção dos clientes, provisionamento e seed. As políticas transitórias de retry do SDK continuam limitadas por esse prazo.

O timestamp padrão é `0` microssegundos; valores explícitos devem ser não negativos e múltiplos de 1000. Repetir linha/família/qualificador/timestamp substitui aquela versão da célula em vez de criar outra. Timestamps diferentes criam versões deliberadamente. Reexecutar o seed pode sobrescrever alterações nas mesmas células. Chaves aceitam de 1 a 4096 bytes; qualificadores e valores vazios são válidos. Linhas sem células são ignoradas. Os lotes não são transacionais e falhas podem deixar escritas parciais. Tabelas, famílias, linhas e versões fora da declaração não são excluídas.

## Limitações do Emulador

O emulador oficial mantém dados em memória e os perde ao parar. Não há API de volume persistente. Ele não reproduz IAM, TLS, replicação, backups, coleta de lixo ou desempenho da nuvem. Projeto e instância identificam caminhos de recursos; o helper não cria instâncias ou clusters na nuvem. Valide contratos de produção separadamente. Consulte o [guia oficial](https://docs.cloud.google.com/bigtable/docs/emulator) e a [detecção de emuladores no .NET](https://docs.cloud.google.com/dotnet/docs/reference/help/emulators).

## Playground e Testes

O [AppHost](../../playground/MVFC.Aspire.Helpers.Playground.AppHost/AppHost.cs) declara `test-project/dev-instance/users`, família `profile` e seeds Alice/Bob. A [coleção HTTP](../../playground/http/16-bigtable.http) testa prontidão, seed, prefixo, escrita, sobrescrita, exclusão e linha ausente com chave exclusiva. O playground demonstra UTF-8; o helper aceita binário.

Execute `dotnet cake` na raiz para compilar, executar testes unitários e de integração e gerar cobertura. É necessário um runtime de contêiner ativo. Os [testes](../../tests/MVFC.Aspire.Helpers.Tests/Unit/GcpBigtable) cobrem erros de configuração, cancelamento, lotes e inicialização compartilhada. Testes de integração verificam provisionamento real, repetição do seed, isolamento e CRUD da API.

## Licença

Licenciado sob [Apache 2.0](../../LICENSE).
