# MVFC.Aspire.Helpers.GcpPubSub

> 🇺🇸 [Read in English](README.md)

[![CI](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml)
[![codecov](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers/branch/main/graph/badge.svg)](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers)
[![License](https://img.shields.io/badge/license-Apache--2.0-blue)](../../LICENSE)
![Platform](https://img.shields.io/badge/.NET-9%20%7C%2010%20%7C%2011-blue)
![NuGet Version](https://img.shields.io/nuget/v/MVFC.Aspire.Helpers.GcpPubSub)
![NuGet Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.GcpPubSub)

Helpers para integração com Google Pub/Sub em projetos .NET Aspire, incluindo suporte ao emulador e interface de administração (UI).

## Motivação

Use `.WithConfigurationTimeout(120)` para alterar o prazo padrão de configuração de 60 segundos por emulador. São aceitos segundos inteiros positivos até 4.294.967. O prazo é compartilhado entre resolução dos endpoints e toda a configuração das subscriptions; não é reiniciado por subscription. `.WithWaitTimeout(...)` controla a imagem separadamente. A UI é uma dependência administrativa opcional; consumidores devem aguardar o próprio emulador.

A configuração das subscriptions tem um prazo total padrão de 60 segundos, incluindo a resolução dos endpoints do emulador e do consumidor, a criação do cliente e os retries do SDK. As consultas e a criação de subscriptions com filtro repetem erros transitórios do SDK e `NotFound` enquanto a imagem cria os tópicos e as subscriptions declarados, com backoff exponencial, jitter e até 30 tentativas. As atualizações mantêm a política de retry do SDK. O cancelamento do AppHost interrompe chamadas e esperas; o esgotamento do prazo total gera `TimeoutException`. Início, conclusão e falhas finais são registrados no recurso do emulador no dashboard Aspire. `WithWaitTimeout` continua controlando somente o timeout de inicialização da imagem.

As configurações podem ser adicionadas antes ou depois das referências. O provisionamento lê a configuração vigente quando o emulador fica pronto. Cada assinatura push deve selecionar seu consumidor por `.WithPushEndpoint(endpoint, route)`. Não há destino implícito derivado de `WithReference(pubSub)`.

Antes de resolver endpoints ou executar RPCs de assinaturas, o helper valida todos os identificadores de projeto/tópico, requisitos de push e limites das políticas. `WithAckDeadline(seconds)` aceita 10–600 segundos; omitir mantém o padrão da biblioteca de 300, enquanto zero explícito solicita o padrão do serviço de 10. Com DLQ configurada, `maxDeliveryAttempts` aceita 5–100; null e zero usam 5. Declarações apenas de tópico não aplicam políticas de assinatura. Declarações para o mesmo projeto e assinatura devem ter tópico, políticas e destino push equivalentes; conflitos geram `InvalidOperationException`, enquanto declarações equivalentes produzem uma única atualização. Consumidores diferentes precisam de nomes de assinatura diferentes. Essa validação evita atualizações parciais por erros estáticos de configuração; falhas de RPC em execução ainda podem deixar algumas assinaturas configuradas.

Para assinaturas push, a rota de `WithPushEndpoint` é combinada com a porta alocada do `EndpointReference`, acessível pelo container via host Docker. A porta é resolvida por assinatura dentro do prazo compartilhado. O destino explícito é obrigatório quando houver uma rota push; a ausência dele gera `InvalidOperationException`. Para entregar as mensagens de um tópico a vários consumidores, use uma assinatura diferente por destino. No playground, `GET /api/pub-sub-enter` publica a mensagem e `POST /api/pub-sub-exit` recebe o push. A resposta de publicação no Scalar não contém a resposta desse callback assíncrono.

Trabalhar com Google Pub/Sub localmente normalmente significa:

- Subir um container de emulador na mão.
- Lembrar portas, project IDs e variáveis de ambiente.
- Criar manualmente tópicos, assinaturas e DLQs.

Com o .NET Aspire você pode definir containers, mas ainda precisa:

- Configurar a imagem do emulador e suas portas.
- Manter variáveis de ambiente do emulador em sincronia entre projetos.
- Definir tópicos/assinaturas/DLQs de forma consistente.

O `MVFC.Aspire.Helpers.GcpPubSub` fornece:

- `AddGcpPubSub(...)` para iniciar o emulador.
- `WithProject(...)` para declarar projetos, tópicos e assinaturas de forma fluente.
- `AddGcpPubSubUI(...)` para adicionar uma UI web simples.
- `WithReference(...)` para ligar projetos ao emulador e/ou UI.

## Visão Geral

Este projeto facilita a configuração e integração do Google Pub/Sub em aplicações distribuídas .NET Aspire, fornecendo métodos de extensão para:

- Adicionar o emulador do Google Pub/Sub.
- Configurar tópicos e assinaturas automaticamente.
- Suporte a assinaturas do tipo push e pull.
- Disponibilizar interface de administração (UI) para gerenciamento.

### Vantagens do Emulador Pub/Sub

- Permite simular o fluxo de mensagens entre serviços localmente.
- Suporte a testes de assinaturas push e pull sem depender da infraestrutura do Google Cloud.
- Facilita o desenvolvimento e depuração de integrações assíncronas.

### Entrega push para múltiplos consumidores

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

Destinos explícitos independem da ordem das referências. Configurações sem rota push continuam sendo assinaturas pull, mesmo quando uma referência de endpoint é informada.

## Imagens compatíveis

- **Emulator**:
  - `thekevjames/gcloud-pubsub-emulator`
  - `messagebird/gcloud-pubsub-emulator`
- **UI**:
  - `echocode/gcp-pubsub-emulator-ui`

## Estrutura do Projeto

- [`MVFC.Aspire.Helpers.GcpPubSub`](MVFC.Aspire.Helpers.GcpPubSub.csproj): Biblioteca de helpers e extensões para Pub/Sub.

## Funcionalidades

- Adiciona o emulador do Google Pub/Sub.
- Cria tópicos e assinaturas conforme configuração.
- Suporte a assinaturas push e pull.
- Disponibiliza interface de administração (UI) para Pub/Sub.
- Métodos de extensão para facilitar a configuração no AppHost.
- Suporte a Dead Letter (DLQ).

## Instalação

```sh
dotnet add package MVFC.Aspire.Helpers.GcpPubSub
dotnet add package Aspire.Hosting.Dotnet --version 17.0.2
```

Os comandos e exemplos com `AddDotnetProject` usam um AppHost .NET 10/11 com Aspire 17. Em AppHosts .NET 9, mantenha Aspire 13.6.5, omita `Aspire.Hosting.Dotnet` 17 e use `AddProject<Projects.MyApi>("api")`. Ajuste o caminho do projeto ao seu AppHost.

## Uso rápido no Aspire (AppHost)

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

## Configuração de Tópicos e Assinaturas

### `WithProject` / `PubSubProjectConfigBuilder`

- `WithProject(projectId, configure)` – adiciona um projeto GCP (chamadas repetidas acumulam).
- `WithTopic(name, configure)` – declara um tópico no projeto (omitir `configure` cria apenas o tópico).
- `WithSubscription(name, configure)` – declara uma assinatura no tópico (omitir `configure` cria uma assinatura pull com padrões).

### `PubSubSubscriptionConfigBuilder`

| Método                                            | Descrição                                                             |
| ------------------------------------------------- | --------------------------------------------------------------------- |
| `WithPushEndpoint(endpoint, route)`               | Configura entrega push combinando a porta de `endpoint` e a `route`.  |
| `WithDeadLetter(topicName, maxDeliveryAttempts)`  | Configura encaminhamento para DLQ (tentativas padrão: `5`).           |
| `WithAckDeadline(seconds)`                        | Define o prazo de confirmação (ack) em segundos (padrão: `300`).      |
| `WithFilter(filter)`                              | Define um filtro por atributos da mensagem (ex.: `attributes.type = "order"`). Assinaturas filtradas são criadas via `CreateSubscriptionAsync`, pois o filtro é imutável após a criação. |

**Observação:** Se `DeadLetterTopic` for informado, a subscription `{DeadLetterTopic}-subscription` será criada automaticamente.

## Portas

- **Porta do Emulador:** `8681`
- **Porta da UI:** `8680`

## Estrutura de Tópicos e Assinaturas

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

## Diagrama de provisionamento

```mermaid
sequenceDiagram
    participant Aspire as .NET Aspire
    participant Container as Emulador Pub/Sub
    participant Configurator as Configurador Pub/Sub

    Aspire->>Container: Iniciar com declarações PUBSUBn_PROJECT
    Note over Container: A imagem provisiona os tópicos e as assinaturas declarados
    Container-->>Aspire: Health check HTTP aprovado
    Aspire->>Configurator: OnResourceReady
    Configurator->>Configurator: Validar declarações e reunir assinaturas equivalentes
    Note over Configurator: Prazo compartilhado de 60 segundos para endpoints e RPCs
    Configurator->>Aspire: Resolver endpoint do emulador
    loop Cada assinatura configurada
        opt Rota push configurada
            Configurator->>Aspire: Resolver porta de PushEndpointReference configurada
        end
        Configurator->>Container: GetSubscription (retries limitados do SDK)
        Configurator->>Container: UpdateSubscription (push, prazo de ack, DLQ)
    end
    Configurator-->>Aspire: Configuração concluída
```

## Métodos Públicos

- `AddGcpPubSub` – adiciona o emulador.
- `AddGcpPubSubUI` – adiciona a UI do Pub/Sub.
- `WithProject` – declara um projeto, seus tópicos e assinaturas de forma fluente (chamadas repetidas acumulam).
- `WithWaitTimeout` – define o timeout de inicialização da imagem do emulador em segundos; não altera o prazo da configuração das assinaturas.
- `WithConfigurationTimeout` – define o prazo compartilhado de resolução dos endpoints e configuração das assinaturas por emulador, em segundos (padrão: 60); não altera a inicialização da imagem.
- `WithReference` – liga projetos ao emulador/UI e configura variáveis de ambiente.

## Imagem padrão

A imagem padrão é fixada por digest SHA256 testado. Para selecionar outra imagem/tag, use `WithDockerImage(image, tag)` ou os métodos de imagem do Aspire; a sobrescrita remove o digest anterior.

## Requisitos

- .NET 9, 10 ou 11
- Aspire.Hosting 13.6.5 no .NET 9; Aspire.Hosting 17.0.2 no .NET 10/11. Exemplos de AppHost usam `Aspire.Hosting.Dotnet` 17 e `AddDotnetProject`; AppHosts .NET 9 mantêm o modelo `ProjectResource`.
- Docker em execução
- Google.Cloud.PubSub.V1 >= 3.40.0

## Licença

Apache-2.0
