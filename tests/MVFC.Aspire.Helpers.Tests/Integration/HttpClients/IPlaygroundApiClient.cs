namespace MVFC.Aspire.Helpers.Tests.Integration.HttpClients;

internal interface IPlaygroundApiClient
{
    [Get("/api/bigtable")]
    internal Task<ApiResponse<string>> GetBigtableStatusAsync();

    [Get("/api/bigtable/rows/{key}")]
    internal Task<ApiResponse<string>> GetBigtableRowAsync(string key);

    [Get("/api/bigtable/rows")]
    internal Task<ApiResponse<string>> GetBigtableRowsAsync(string? prefix = null, int limit = 50);

    [Put("/api/bigtable/rows/{key}")]
    internal Task<ApiResponse<string>> PutBigtableRowAsync(string key, [Body] JsonNode body);

    [Delete("/api/bigtable/rows/{key}")]
    internal Task<ApiResponse<string>> DeleteBigtableRowAsync(string key);

    // Firestore
    [Get("/api/firestore/ping")]
    internal Task<ApiResponse<string>> GetFirestorePingAsync();

    [Post("/api/firestore/users")]
    [Headers("Content-Type: application/json")]
    internal Task<ApiResponse<string>> CreateFirestoreUserAsync([Body] JsonNode requestBody);

    [Get("/api/firestore/users")]
    internal Task<ApiResponse<string>> GetFirestoreUsersAsync();

    // Gotenberg
    [Post("/api/pdf")]
    [Headers("Content-Type: application/json")]
    internal Task<ApiResponse<Stream>> ConvertToPdfAsync([Body] JsonNode requestBody);

    // Mongo
    [Get("/api/mongo")]
    internal Task<ApiResponse<string>> GetMongoStatusAsync();

    // Cloud Storage
    [Get("/api/bucket/{bucketName}")]
    internal Task<ApiResponse<string>> GetCloudStorageBucketAsync(string bucketName);

    // PubSub
    [Get("/api/pub-sub-enter")]
    internal Task<ApiResponse<string>> GetPubSubEnterAsync();

    // MailPit
    [Post("/api/send-email")]
    [Headers("Content-Type: application/json")]
    internal Task<ApiResponse<string>> SendEmailAsync([Body] JsonNode requestBody);

    // Redis
    [Get("/api/redis/set/{key}/{value}")]
    internal Task<ApiResponse<string>> SetRedisValueAsync(string key, string value);

    [Get("/api/redis/get/{key}")]
    internal Task<ApiResponse<string>> GetRedisValueAsync(string key);

    // RabbitMQ
    [Post("/api/rabbitmq/publish/{exchange}/{routingKey}/{message}")]
    internal Task<ApiResponse<string>> PublishRabbitMqMessageAsync(string exchange, string routingKey, string message);

    [Get("/api/rabbitmq/consume/{queue}")]
    internal Task<ApiResponse<string>> ConsumeRabbitMqMessageAsync(string queue);

    // Keycloak
    [Get("/api/key-cloak")]
    internal Task<ApiResponse<string>> GetSecretDataAsync();

    [Get("/api/key-cloak")]
    internal Task<ApiResponse<string>> GetSecretDataWithTokenAsync([Authorize("Bearer")] string token);

    // Spanner
    [Get("/api/spanner")]
    internal Task<ApiResponse<string>> GetSpannerPingAsync();

    [Post("/api/spanner/users")]
    [Headers("Content-Type: application/json")]
    internal Task<ApiResponse<string>> CreateSpannerUserAsync([Body] JsonNode requestBody);

    [Get("/api/spanner/users")]
    internal Task<ApiResponse<string>> GetSpannerUsersAsync();

    // BigQuery
    [Get("/api/bigquery/datasets")]
    internal Task<ApiResponse<string>> GetBigQueryDatasetsAsync();

    [Get("/api/bigquery/users")]
    internal Task<ApiResponse<string>> GetBigQueryUsersAsync();

    // Vault
    [Get("/api/vault")]
    internal Task<ApiResponse<string>> GetVaultStatusAsync();

    [Get("/api/vault/secrets/{**path}")]
    internal Task<ApiResponse<string>> GetVaultSecretAsync(string path);

    // IBM MQ
    [Get("/api/ibm-mq")]
    internal Task<ApiResponse<string>> GetIbmMqStatusAsync();

    [Post("/api/ibm-mq/messages/{queueName}")]
    [Headers("Content-Type: application/json")]
    internal Task<ApiResponse<string>> PublishIbmMqMessageAsync(string queueName, [Body] JsonNode requestBody);

    [Get("/api/ibm-mq/messages/{queueName}")]
    internal Task<ApiResponse<string>> ConsumeIbmMqMessageAsync(string queueName);

    // Solace
    [Get("/api/solace")]
    internal Task<ApiResponse<string>> GetSolaceStatusAsync();

    [Post("/api/solace/messages/{**topic}")]
    [Headers("Content-Type: application/json")]
    internal Task<ApiResponse<string>> PublishSolaceMessageAsync(string topic, [Body] JsonNode requestBody);

    [Get("/api/solace/queues/{queueName}")]
    internal Task<ApiResponse<string>> ConsumeSolaceMessageAsync(string queueName);

    // Db2
    [Get("/api/db2")]
    internal Task<ApiResponse<string>> GetDb2StatusAsync();

    [Post("/api/db2/orders")]
    [Headers("Content-Type: application/json")]
    internal Task<ApiResponse<string>> CreateDb2OrderAsync([Body] JsonNode requestBody);

    [Get("/api/db2/orders")]
    internal Task<ApiResponse<string>> GetDb2OrdersAsync();
}
