var builder = DistributedApplication.CreateBuilder(args);
var api = builder.AddDotnetProject("api-exemplo", "../MVFC.Aspire.Helpers.Playground.Api/MVFC.Aspire.Helpers.Playground.Api.csproj")
                 .WithHttpHealthCheck("/health/ready");

// --- Apigee Workspace ---
var apigeeWorkspace = Path.Combine(Directory.GetCurrentDirectory(), "apigee-workspace");

// --- GCP Firestore ---
var firestore = builder.AddGcpFirestore("firestore")
                       .WithProject(projectId: "my-gcp-project-id");

// --- GCP BigQuery ---
var bigQuery = builder.AddGcpBigQuery("bigquery")
                      .WithProject(projectId: "test-project", dataset: "test_dataset")
                      .WithDataSeed(yamlFilePath: "./bigquery-data/dump.yaml");

// --- GCP Bigtable ---
var bigtable = builder.AddGcpBigtable("bigtable")
                      .WithInstance(projectId: "test-project", instanceId: "dev-instance", instance => instance
                          .WithTable(tableId: "users", table => table
                              .WithColumnFamily(name: "profile")
                              .WithSeedRow(key: "seed-alice", row => row.WithCell(family: "profile", qualifier: "name", value: "Alice"))
                              .WithSeedRow(key: "seed-bob", row => row.WithCell(family: "profile", qualifier: "name", value: "Bob"))));

// --- GCP Spanner ---
var spanner = builder.AddGcpSpanner("gcp-spanner")
                     .WithDatabase(
                         projectId: "test-project",
                         instanceId: "dev-instance",
                         databaseId: "dev-db",
                         ddlStatements:
                         """
                         CREATE TABLE Users (
                             UserId STRING(36) NOT NULL,
                             Name STRING(256) NOT NULL,
                             CreatedAt TIMESTAMP NOT NULL OPTIONS (allow_commit_timestamp=true)
                         ) PRIMARY KEY (UserId)
                         """)
                     .WithWaitTimeout(seconds: 30);

// --- Keycloak ---
var keycloak = builder.AddKeycloak("keycloak")
                      .WithAdminCredentials(username: "admin", password: "Admin@123")
                      .WithRealm(realmName: "my-app", realm => realm
                          .WithRole(name: "admin", description: "Acesso total")
                          .WithRole(name: "user", description: "Acesso básico")
                          .WithClient(clientId: "my-api", client => client
                              .WithSecret(secret: "api-secret-1234")
                              .WithServiceAccounts(enabled: true)
                              .WithDirectAccessGrants(enabled: true))
                          .WithGroup(name: "Admins", realmRoles: "admin")
                          .WithGroup(name: "Users", realmRoles: "user")
                          .WithUser(username: "marcus.admin", email: "marcus@myapp.com", user => user
                              .WithName(firstName: "Marcus", lastName: "Admin")
                              .WithTemporaryPassword(password: "Admin@123")
                              .WithRealmRoles(roles: "admin"))
                          .WithUser(username: "john.user", email: "john@myapp.com", user => user
                              .WithName(firstName: "John", lastName: "User")
                              .WithTemporaryPassword(password: "User@123")
                              .WithRealmRoles(roles: "user")))
                      .WithRealm(realmName: "empty-realm")
                      .WithImportStrategy(strategy: KeycloakImportStrategy.OverwriteExisting)
                      .WithDataVolume(volumeName: "key-cloak-data");

// --- Cloud Storage ---
var cloudStorage = builder.AddCloudStorage("cloud-storage")
                          .WithBucketFolder("./bucket-data");

// --- MongoDB ---
var mongo = builder.AddMongoReplicaSet("mongo")
                   .WithReplicaSetMembers(3)
                   .WithPrimaryHealthCheck()
                   .WithDump(databaseName: "TestDatabase", collectionName: "TestCollection", quantity: 100, faker: MongoFaker.GenerateFaker())
                   .WithDataVolume(volumeName: "mongo-data");

// --- GCP Pub/Sub ---
var pubSub = builder.AddGcpPubSub("gcp-pubsub")
                    .WithWaitTimeout(seconds: 15)
                    .WithProject(projectId: "test-project", project => project
                        .WithTopic(name: "test-topic", topic => topic
                            .WithSubscription(name: "test-subscription", subscription => subscription
                                .WithPushEndpoint(endpoint: api.GetEndpoint("http"), route: "/api/pub-sub-exit")
                                .WithDeadLetter(topicName: "test-dead-letter-topic", maxDeliveryAttempts: 5)
                                .WithAckDeadline(seconds: 300))
                            .WithSubscription(name: "filtered-subscription", subscription => subscription
                                .WithFilter(filter: "attributes.type = \"order\"")
                                .WithAckDeadline(seconds: 60))))
                    .WithProject(projectId: "test-project-2", project => project
                        .WithTopic(name: "empty-topic"));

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
                      .WithCredentials(username: "teste", password: "teste")
                      .WithExchange(name: "test-exchange", type: "topic")
                      .WithExchange(name: "dead-letter", type: "fanout")
                      .WithQueue(name: "test-queue", queue => queue
                          .WithBinding(exchangeName: "test-exchange", routingKey: "test.*")
                          .WithDeadLetter(exchangeName: "dead-letter")
                          .WithMessageTtl(milliseconds: 100))
                      .WithQueue(name: "empty-queue", queue => queue
                          .WithBinding(exchangeName: "test-exchange", routingKey: "empty.*"))
                      .WithQueue(name: "dlq", queue => queue
                          .WithBinding(exchangeName: "dead-letter"))
                      .WithDataVolume(volumeName: "rabbit-mq");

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
                   .WithSecret(path: "orders/api", data: new { ApiKey = "dev-key" })
                   .WithPolicy(name: "orders-read", hcl: """path "secret/data/orders/*" { capabilities = ["read"] }""")
                   .WithAppRole(name: "orders-api", policies: "orders-read");

// --- Solace ---
var solace = builder.AddSolace("solace")
                    .WithCredentials(password: "admin")
                    .WithQueue(name: "orders-in", topics: "orders/>")
                    .WithDataVolume(volumeName: "solace-data");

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
                  .WithReference(solace)
                  .WaitFor(solace);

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
