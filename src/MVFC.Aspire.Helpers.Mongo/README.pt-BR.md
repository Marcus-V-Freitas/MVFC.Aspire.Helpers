# MVFC.Aspire.Helpers.Mongo

> 🇺🇸 [Read in English](README.md)

[![CI](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Marcus-V-Freitas/MVFC.Aspire.Helpers/actions/workflows/ci.yml)
[![codecov](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers/branch/main/graph/badge.svg)](https://codecov.io/gh/Marcus-V-Freitas/MVFC.Aspire.Helpers)
[![License](https://img.shields.io/badge/license-Apache--2.0-blue)](../../LICENSE)
![Platform](https://img.shields.io/badge/.NET-9%20%7C%2010%20%7C%2011-blue)
![NuGet Version](https://img.shields.io/nuget/v/MVFC.Aspire.Helpers.Mongo)
![NuGet Downloads](https://img.shields.io/nuget/dt/MVFC.Aspire.Helpers.Mongo)


Helpers para integração com MongoDB em projetos .NET Aspire, incluindo suporte a Replica Set e inicialização automática.

## Motivação

Habilite a verificação de primary gravável com `builder.AddMongoReplicaSet("mongo").WithPrimaryHealthCheck()` e adicione `consumer.WaitFor(mongo)` explicitamente. Cada probe tem prazo de três segundos e reutiliza o cliente MongoDB. A verificação usa `hello.isWritablePrimary`; ela não aguarda os dumps, que mantêm o ciclo existente associado à prontidão do consumidor. Sem essa opção, o comportamento de inicialização permanece igual.

Subir o MongoDB localmente é fácil; subir um **Replica Set com comportamento realista e dados de seed** não é tão trivial.

Pontos de atrito comuns no desenvolvimento local:

- Criar e inicializar o Replica Set via scripts customizados.
- Lembrar quais portas estão expostas e como montar a connection string.
- Carregar dados de seed toda vez que o app sobe, sem ficar chamando `mongorestore` na mão.

Com o .NET Aspire você pode modelar o container do MongoDB, mas ainda precisa ligar:

- Argumentos de Replica Set e scripts de init.
- Volume de dados para persistência entre execuções.
- Configuração da connection string para os projetos.
- Qualquer lógica de seed que precisa rodar uma vez.

O `MVFC.Aspire.Helpers.Mongo` empacota essas preocupações em uma API focada:

- `AddMongoReplicaSet(...)` para ter um Replica Set pronto para uso.
- Métodos fluentes como `WithDump(...)`, `WithUpsertDump(...)` e `WithDataVolume(...)`.
- `project.WithReference(mongo)` para injetar a connection string e registrar a execução automática dos dumps.

## Visão Geral

Este projeto facilita a configuração e integração do MongoDB em aplicações distribuídas .NET Aspire, fornecendo métodos de extensão para:

- Adicionar um container MongoDB configurado como Replica Set.
- Inicializar automaticamente o Replica Set via script.
- Popular o banco com dados de exemplo usando dumps customizados.

### Por que usar Replica Set?

O MongoDB só permite transações multi-documento quando configurado como Replica Set, mesmo em ambientes locais.
Ao utilizar o helper com Replica Set, você pode:

- **Simular transações locais:**  
  Testar operações de transação (commit/rollback) em múltiplos documentos e coleções, igual ao ambiente de produção.
- **Preparar para alta disponibilidade:**  
  Replica Set é a base para recursos avançados do MongoDB como failover e redundância; mesmo localmente, ajuda a rodar mais próximo de um ambiente real.

## Estrutura do Projeto

- [`MVFC.Aspire.Helpers.Mongo`](MVFC.Aspire.Helpers.Mongo.csproj): Biblioteca de helpers e extensões para MongoDB.

## Funcionalidades

- Adiciona um container MongoDB com Replica Set.
- Inicialização automática do Replica Set.
- De um a sete membros, com failover, por meio de `WithReplicaSetMembers`.
- Suporte para popular coleções com dados de exemplo.
- Métodos de extensão para facilitar a configuração no AppHost.

### Imagens compatíveis

- `mongo`

## Instalação

Adicione o pacote NuGet ao seu projeto AppHost:

```sh
dotnet add package MVFC.Aspire.Helpers.Mongo
dotnet add package Aspire.Hosting.Dotnet --version 17.0.2
```

Os comandos e exemplos com `AddDotnetProject` usam um AppHost .NET 10/11 com Aspire 17. Em AppHosts .NET 9, mantenha Aspire 13.6.5, omita `Aspire.Hosting.Dotnet` 17 e use `AddProject<Projects.MyApi>("api")`. Ajuste o caminho do projeto ao seu AppHost.

## Uso rápido no Aspire (AppHost)

Exemplo mínimo usando Bogus para popular dados de teste:

```csharp
using Aspire.Hosting;
using Bogus;
using MongoDB.Bson;
using MVFC.Aspire.Helpers.Mongo;

var builder = DistributedApplication.CreateBuilder(args);

var faker = new Faker<BsonDocument>()
    .CustomInstantiator(f => new BsonDocument
    {
        ["name"] = f.Person.FullName,
        ["email"] = f.Person.Email,
    });

var mongo = builder.AddMongoReplicaSet("mongo")
    .WithPrimaryHealthCheck()
    .WithDump(databaseName: "TestDatabase", collectionName: "TestCollection", quantity: 100, faker: faker)
    .WithDataVolume(volumeName: "mongo-data");

builder.AddDotnetProject("api-exemplo", "../MVFC.Aspire.Helpers.Playground.Api/MVFC.Aspire.Helpers.Playground.Api.csproj")
       .WithReference(mongo)
       .WaitForDumps(mongo);

await builder.Build().RunAsync();
```

Configure dumps, referências e `WaitForDumps` em qualquer ordem durante a configuração do AppHost. `WaitForDumps(mongo)` adiciona a prontidão do primary e aguarda a conclusão compartilhada dos dumps antes de iniciar o consumidor. Consumidores simultâneos compartilham o resultado; falha ou cancelamento da execução não gera repetição automática. Cancelar um consumidor aguardando não cancela o trabalho compartilhado iniciado pela espera; encerrar o AppHost cancela esse trabalho.

Sem `WaitForDumps`, `WithReference(mongo)` mantém o comportamento existente: os dumps são executados quando o projeto da primeira referência fica pronto. O diagrama de sequência abaixo descreve esse fluxo anterior. Use a espera explícita quando os seeds forem necessários no startup.

O que essa configuração entrega:

- Um Replica Set MongoDB rodando em Docker.
- Um volume Docker persistente `mongo-data` (se configurado).
- Banco/coleção populados automaticamente com dados fictícios na inicialização.
- Connection string injetada na configuração do projeto.

## Diagrama de provisionamento

```mermaid
sequenceDiagram
    participant Aspire as .NET Aspire
    participant Container as Container MongoDB
    participant Project as Primeiro projeto a referenciar o MongoDB
    participant Executor as Executor de dumps

    Aspire->>Container: Inicia o container (mongo)
    Container->>Container: Executa o script do Replica Set na primeira inicialização
    Container-->>Aspire: Recurso pronto
    Aspire->>Project: Inicia o projeto com a connection string (WaitFor no exemplo)
    Project-->>Aspire: Projeto pronto
    Aspire->>Executor: Dispara o ResourceReadyEvent do projeto
    Executor->>Container: Executa os dumps configurados
```

## Métodos Fluentes

| Método                        | Descrição                                             |
| ----------------------------- | ----------------------------------------------------- |
| `WithDockerImage(image, tag)` | Substitui a imagem Docker utilizada.                  |
| `WithDump(databaseName, collectionName, quantity, faker)`       | Adiciona um dump de inserção a executar na inicialização (chamadas repetidas acumulam). |
| `WithUpsertDump(databaseName, collectionName, quantity, faker)` | Adiciona um dump idempotente por `_id` a executar na inicialização (chamadas repetidas acumulam). |
| `WithPrimaryHealthCheck()` | Habilita checks de primary gravável com prazo de três segundos por probe; consumidores ainda precisam de `WaitFor(mongo)`. |
| `WaitForDumps(mongo)` | Chamado no consumidor: aguarda primary gravável e conclusão compartilhada dos dumps. |
| `WithReplicaSetMembers(members)` | Define o total de membros (1 a 7), com failover automático para clientes no host. |
| `WithDataVolume(volumeName)`  | Habilita persistência com volume Docker.              |

## Vários membros e failover

Por padrão, o Replica Set tem um membro. Para testar eleições e escritas `w: majority`, defina o total:

```csharp
var mongo = builder.AddMongoReplicaSet("mongo", port: 27017)
    .WithReplicaSetMembers(3)
    .WithPrimaryHealthCheck()
    .WithDataVolume("mongo-data");
```

- Todos os membros rodam em um container e usam portas consecutivas, aqui `27017` a `27019`. Elas precisam estar livres no host. Prefira totais ímpares.
- Projetos que rodam no host recebem todos os membros e `replicaSet=rs0`, então acompanham a troca de primário.
- Containers e AppHosts com portas remapeadas (como no `Aspire.Hosting.Testing` ou com `port: 0`) não alcançam os endereços `127.0.0.1` anunciados. Eles se conectam diretamente ao membro 0: leitura e escrita funcionam enquanto ele for o primário, mas não há failover.
- Um volume existente é ajustado quando o total muda, mantendo os dados. Reduzir o total apaga as cópias dos membros removidos.
- Para deixar de usar `WithReplicaSetMembers` com volume persistente, execute antes uma vez com `WithReplicaSetMembers(1)`; caso contrário, o container padrão não consegue eleger um primário.
- `WithDockerImage` deve apontar para uma imagem oficial do MongoDB, versão 5 ou posterior, que inclua `bash`, `gosu` e `mongosh`.

Testado no Windows; o Linux é validado pelo CI, e o macOS ainda não foi verificado. Use apenas em desenvolvimento e testes: os membros compartilham um container, portanto não oferecem alta disponibilidade.

## Popular dados de exemplo

O `WithDump<T>(databaseName, collectionName, quantity, faker)` adiciona documentos de exemplo em coleções do MongoDB durante a inicialização do ambiente. Chamadas repetidas acumulam os dumps na ordem declarada.

**Parâmetros principais:**

- `databaseName`: Nome do banco de dados.
- `collectionName`: Nome da coleção.
- `quantity`: Quantidade de documentos.
- `faker`: Gerador de dados (ex: usando a biblioteca **Bogus** com `Faker<T>`).

## Parâmetros opcionais

- **`volumeName`** (opcional):  
  Nome do volume Docker local para persistir dados entre as sessões de depuração.  
  Padrão: `null` (volume descartado entre execuções).

`WithReference` injeta `ConnectionStrings:<nome-do-recurso>`; a seção é determinada pelo nome do recurso e não há parâmetro `connectionStringSection`. O helper MongoDB também mantém a chave legada `ConnectionStrings:mongo`.

```json
{
  "ConnectionStrings": {
    "mongo": "mongodb://localhost:27017/"
  }
}
```

## Visualização e porta

- **Porta utilizada:** `27017` (padrão do MongoDB). Os demais membros usam as portas seguintes.
- **Visualizar bancos de dados:**  
  Conecte-se via cliente MongoDB (MongoDB Compass, Robo 3T, `mongosh`) usando:

  `mongodb://localhost:27017/`

## Imagem padrão

A imagem padrão é fixada por digest SHA256 testado. Para selecionar outra imagem/tag, use `WithDockerImage(image, tag)` ou os métodos de imagem do Aspire; a sobrescrita remove o digest anterior.

## Requisitos

- .NET 9, 10 ou 11
- Aspire.Hosting 13.6.5 no .NET 9; Aspire.Hosting 17.0.2 no .NET 10/11. Exemplos de AppHost usam `Aspire.Hosting.Dotnet` 17 e `AddDotnetProject`; AppHosts .NET 9 mantêm o modelo `ProjectResource`.
- Docker em execução
- Bogus >= 35.6.5
- MongoDB.Driver >= 3.14.2

## Licença

Apache-2.0

## Seeds repetíveis

`WithDump<T>` continua inserindo documentos. Para substituir ou inserir pelo `_id` serializado, use explicitamente `WithUpsertDump<T>`:

```csharp
var faker = new Faker<BsonDocument>().CustomInstantiator(_ => new BsonDocument
{
    ["_id"] = "default-item",
    ["name"] = "Item padrão",
});

mongo.WithUpsertDump("catalog", "items", quantity: 1, faker);
```

Forneça identidades estáveis e não nulas. IDs ausentes/nulos ou duplicados na massa são rejeitados antes da escrita. A repetição substitui o documento completo, sem remover documentos ausentes da massa. Cancelamento ou falha podem deixar escritas parciais; repita com os mesmos IDs para reconciliar. O índice único de `_id` impede identidades duplicadas; outras restrições únicas ainda podem rejeitar escritas. Em atualizações concorrentes do mesmo ID, prevalece a última escrita.

O cache compara a conexão completa com identidade ordinal sensível à capitalização, preservando diferenças em senhas e nomes de bancos.
