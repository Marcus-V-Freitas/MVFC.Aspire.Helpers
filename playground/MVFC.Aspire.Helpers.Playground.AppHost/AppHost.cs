var builder = DistributedApplication.CreateBuilder(args);
var api = builder.AddDotnetProject("api-exemplo", "../MVFC.Aspire.Helpers.Playground.Api/MVFC.Aspire.Helpers.Playground.Api.csproj")
                 .WithHttpHealthCheck("/health/ready");

// --- GCP Spanner Configs ---
var spannerConfig = new SpannerConfig(
    ProjectId: "test-project",
    InstanceId: "dev-instance",
    DatabaseId: "dev-db",
    DdlStatements:
    [
        """
        CREATE TABLE Users (
            UserId STRING(36) NOT NULL,
            Name STRING(256) NOT NULL,
            CreatedAt TIMESTAMP NOT NULL OPTIONS (allow_commit_timestamp=true)
        ) PRIMARY KEY (UserId)
        """,
    ]);

// --- GCP Pub/Sub Configs ---
var messageConfig = new MessageConfig(
                            TopicName: "test-topic",
                            SubscriptionName: "test-subscription",
                            PushEndpoint: "/api/pub-sub-exit") {
    PushEndpointReference = api.GetEndpoint("http"),
    DeadLetterTopic = "test-dead-letter-topic",
    MaxDeliveryAttempts = 5,
    AckDeadlineSeconds = 300,
};

var emptyMessageConfig = new MessageConfig("empty-topic")
{
    DeadLetterTopic = null,
};

var pubSubConfig1 = new PubSubConfig(projectId: "test-project", messageConfig: messageConfig);
var pubSubConfig2 = new PubSubConfig(projectId: "test-project-2", messageConfig: emptyMessageConfig);

// --- MongoDB Dumps ---
var dumps = new MongoClassDump<TestDatabase>(
    DatabaseName: "TestDatabase",
    CollectionName: "TestCollection",
    Quantity: 100,
    Faker: MongoFaker.GenerateFaker());

// --- Apigee Workspace ---
var apigeeWorkspace = Path.Combine(Directory.GetCurrentDirectory(), "apigee-workspace");

// --- GCP Firestore ---
var firestore = builder.AddGcpFirestore("firestore")
                       .WithFirestoreConfigs(new FirestoreConfig("my-gcp-project-id"));

// --- GCP BigQuery ---
var bigQuery = builder.AddGcpBigQuery("bigquery")
                      .WithBigQueryConfigs(new BigQueryConfig("test-project", "test_dataset"))
                      .WithDataSeed("./bigquery-data/dump.yaml");

// --- GCP Bigtable ---
var bigtable = builder.AddGcpBigtable("bigtable")
                      .WithBigtableConfigs(new BigtableConfig("test-project", "dev-instance",
                          new BigtableTableConfig("users", "profile")))
                      .WithDataSeed(new BigtableSeed("test-project", "dev-instance", "users",
                          new BigtableSeedRow(ByteString.CopyFromUtf8("seed-alice"),
                              new BigtableSeedCell("profile", ByteString.CopyFromUtf8("name"), ByteString.CopyFromUtf8("Alice"))),
                          new BigtableSeedRow(ByteString.CopyFromUtf8("seed-bob"),
                              new BigtableSeedCell("profile", ByteString.CopyFromUtf8("name"), ByteString.CopyFromUtf8("Bob")))));

// --- GCP Spanner ---
var spanner = builder.AddGcpSpanner("gcp-spanner")
                     .WithSpannerConfigs(spannerConfig)
                     .WithWaitTimeout(30);

// --- Keycloak ---
var keycloak = builder.AddKeycloak("keycloak")
                      .WithAdminCredentials("admin", "Admin@123")
                      .WithSeeds(new MyAppRealm(), new EmptyRealmSeed())
                      .WithImportStrategy(KeycloakImportStrategy.OverwriteExisting)
                      .WithDataVolume("key-cloak-data");

// --- Cloud Storage ---
var cloudStorage = builder.AddCloudStorage("cloud-storage")
                          .WithBucketFolder("./bucket-data");

// --- MongoDB ---
var mongo = builder.AddMongoReplicaSet("mongo")
                   .WithPrimaryHealthCheck()
                   .WithDumps(dumps)
                   .WithDataVolume("mongo-data");

// --- GCP Pub/Sub ---
var pubSub = builder.AddGcpPubSub("gcp-pubsub")
                    .WithWaitTimeout(15)
                    .WithPubSubConfigs(pubSubConfig1, pubSubConfig2);

var pubSubUI = builder.AddGcpPubSubUI("gcp-pubsub-ui")
                      .WithReference(pubSub);

// --- Mailpit ---
var mailpit = builder.AddMailpit("mailpit")
                     .WithMaxMessageSize(50)
                     .WithSmtpHostname("localhost")
                     .WithDataFile("mailpit-data")
                     .WithWebAuth("teste", "teste")
                     .WithVerboseLogging();

// --- RabbitMQ ---
var rabbitMQ = builder.AddRabbitMQ("rabbitmq")
                      .WithCredentials("teste", "teste")
                      .WithExchanges(
                          new ExchangeConfig("test-exchange", "topic"),
                          new ExchangeConfig("dead-letter", "fanout"))
                      .WithQueues(
                          new QueueConfig(Name: "test-queue", ExchangeName: "test-exchange", RoutingKey: "test.*", DeadLetterExchange: "dead-letter", MessageTTL: 100),
                          new QueueConfig(Name: "empty-queue", ExchangeName: "test-exchange", RoutingKey: "empty.*"),
                          new QueueConfig(Name: "dlq", ExchangeName: "dead-letter"))
                      .WithDataVolume("rabbit-mq");

// --- Redis ---
var redis = builder.AddRedis("redis")
                   .WithTcpHealthCheck()
                   .WithPassword("teste")
                   .WithCommander(port: 6555)
                   .WithDataVolume("redis-data");

// --- Gotenberg ---
var gotenberg = builder.AddGotenberg("gotenberg", port: 3000);

// --- HashiCorp Vault ---
var vault = builder.AddVault("vault")
                   .WithSecret("orders/api", new { ApiKey = "dev-key" })
                   .WithPolicy("orders-read", """path "secret/data/orders/*" { capabilities = ["read"] }""")
                   .WithAppRole("orders-api", "orders-read");

// --- IBM MQ ---
var ibmMq = builder.AddIbmMQ("ibm-mq", queueManager: "QM1")
                   .AcceptLicense()
                   .WithCredentials("passw0rd")
                   .WithQueues(
                       new IbmMQQueueConfig("ORDERS.IN", BackoutQueue: "ORDERS.BACKOUT", BackoutThreshold: 3),
                       new IbmMQQueueConfig("ORDERS.OUT"))
                   .WithDataVolume("ibm-mq-data");

// --- Solace ---
var solace = builder.AddSolace("solace")
                    .WithCredentials("admin")
                    .WithQueues(new SolaceQueueConfig("orders-in", "orders/>"))
                    .WithDataVolume("solace-data");

// --- IBM Db2 ---
var db2 = builder.AddDb2("db2", database: "ORDERS")
                 .AcceptLicense()
                 .WithCredentials("db2inst1-pwd")
                 .WithDataVolume("db2-data");

// Referenciar recursos no projeto
api.WithReference(cloudStorage)
                 .WithReference(bigtable)
                 .WaitForInitialization(bigtable)
                 .WaitFor(cloudStorage)
                 .WithReference(mongo)
                 .WaitForDumps(mongo)
                 .WithReference(pubSub)
                 .WaitFor(pubSub)
                 .WithReference(mailpit)
                 .WaitFor(mailpit)
                 .WithReference(rabbitMQ)
                 .WaitFor(rabbitMQ)
                 .WithReference(redis)
                 .WaitFor(redis)
                 .WithReference(gotenberg)
                 .WaitFor(gotenberg)
                 .WaitFor(firestore)
                 .WithReference(firestore)
                 .WaitFor(bigQuery)
                 .WithReference(bigQuery)
                 .WaitFor(keycloak)
                 .WithReference(keycloak,
                         realmName: "my-app",
                         clientId: "my-api",
                         clientSecret: "api-secret-1234")
                  .WaitFor(spanner)
                  .WithReference(spanner)
                  .WithVaultAppRole(vault, "orders-api")
                  .WaitFor(vault)
                  .WithReference(ibmMq)
                  .WaitFor(ibmMq)
                  .WithReference(solace)
                  .WaitFor(solace)
                  .WithReference(db2)
                  .WaitFor(db2);

builder.AddWireMock("wireMock", port: 7070, configure: (server) => {
    server.Endpoint("/api/echo")
          .SetEncoding(Encoding.UTF8)
          .WithDefaultBodyType(BodyType.String)
          .OnPost<string, string>(body => ($"Echo: {body}", HttpStatusCode.Created, null));

    server.Endpoint("/api/test")
          .WithDefaultBodyType(BodyType.String)
          .OnGet<string>(() => ("Aspire GET OK", HttpStatusCode.OK, null));

    server.Endpoint("/api/secure")
           .RequireBearer("mytoken", "Unauthorized", BodyType.String)
           .OnGet(() => ("Secret Data", HttpStatusCode.OK, BodyType.String));

    server.Endpoint("/api/secure")
          .RequireBearer("mytoken", "Unauthorized", BodyType.String)
          .OnGet(() => ("Secret Data", HttpStatusCode.OK, BodyType.String));

    server.Endpoint("/api/put")
           .WithDefaultBodyType(BodyType.String)
           .OnPut<string, string>(req => ($"Echo: {req}", HttpStatusCode.Accepted, BodyType.String));

    server.Endpoint("/api/customauth")
        .WithDefaultErrorStatusCode(HttpStatusCode.Forbidden)
        .RequireCustomAuth(req => (req.Headers!.ContainsKey("X-Test"), "Forbidden", BodyType.String))
        .OnGet(() => ("Authorized", HttpStatusCode.OK, BodyType.String));

    server.Endpoint("/api/headers")
        .WithResponseHeaders(new() { { "X-Test", ["v1", "v2"] } })
        .WithResponseHeader("X-Other", "v3")
        .OnGet(() => ("Headers OK", HttpStatusCode.OK, BodyType.String));

    server.Endpoint("/api/error")
        .WithRequestBodyType(BodyType.String)
        .WithDefaultErrorStatusCode((HttpStatusCode)418)
        .OnGet(() => ("I am a teapot", (HttpStatusCode)418, BodyType.String));

    server.Endpoint("/api/delete")
       .WithResponseBodyType(BodyType.String)
       .WithResponseHeader("v1", "v1")
       .WithResponseHeaders(new() { { "v1", ["v2", "v3"] } })
       .WithResponseHeader("v1", "v4")
       .OnDelete<string>(() => (null!, HttpStatusCode.NoContent, null));

    server.Endpoint("/api/form")
        .WithDefaultBodyType(BodyType.FormUrlEncoded)
        .OnPost<Dictionary<string, string>, IDictionary<string, string>>(body => (body, HttpStatusCode.OK, BodyType.FormUrlEncoded));

    server.Endpoint("/api/form-wrong")
       .WithDefaultBodyType(BodyType.FormUrlEncoded)
       .OnPost<string, string>(body => (body, HttpStatusCode.OK, BodyType.FormUrlEncoded));

    server.Endpoint("/api/patch")
        .WithDefaultBodyType(BodyType.String)
        .OnPatch<string, string>(body => ($"Patched: {body}", HttpStatusCode.OK, BodyType.String));

    server.Endpoint("/api/bytes")
        .WithDefaultBodyType(BodyType.Bytes)
        .OnPost<byte[], byte[]>(body => (body, HttpStatusCode.OK, BodyType.Bytes));

    server.Endpoint("/api/unsupported")
        .WithDefaultBodyType((BodyType)999)
        .OnPost<string, string>(_ => ("Not Supported", HttpStatusCode.NotImplemented, null));

    server.Endpoint("/api/json")
        .WithDefaultBodyType(BodyType.Json)
        .OnPost<JsonModel, JsonModel>(body => (body, HttpStatusCode.OK, BodyType.Json));

    server.Endpoint("/webhook/payment")
          .WithDefaultBodyType(BodyType.Json)
          .OnGet<string>(() => {
              var payload = new PaymentPayload(2000, "R$");

              _ = Task.Run(async () => {
                  ApiHelper helper = new(api.GetEndpoint("http").Port);

                  await helper.SendPayloadAsync(payload).ConfigureAwait(false);
              });

              return (null!, HttpStatusCode.Accepted, BodyType.Json);
          });
});

// --- Apigee Emulator ---
builder.AddApigeeEmulator("apigee-emulator")
       .WithWorkspace(apigeeWorkspace, "demo/health")
       .WithEnvironment("local")
       .WithBackend(api, "aspire-backend");

await builder.Build().RunAsync().ConfigureAwait(false);
