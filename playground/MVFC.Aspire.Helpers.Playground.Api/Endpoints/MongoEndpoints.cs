namespace MVFC.Aspire.Helpers.Playground.Api.Endpoints;

public static class MongoEndpoints
{
    public static void MapMongoEndpoints(this IEndpointRouteBuilder apiGroup)
    {
        apiGroup.MapGet("/mongo", async (IConfiguration configuration) =>
        {
            var mongoClient = new MongoClient(configuration.GetConnectionString("mongo"));
            var database = mongoClient.GetDatabase("admin");

            var pingCommand = new BsonDocument("ping", 1);
            await database.RunCommandAsync<BsonDocument>(pingCommand).ConfigureAwait(false);

            return Results.Ok("Funcionou");
        });

        apiGroup.MapGet("/mongo/replica-set", async (IConfiguration configuration, CancellationToken cancellationToken) =>
        {
            var mongoClient = new MongoClient(configuration.GetConnectionString("mongo"));
            var hello = await mongoClient.GetDatabase("admin")
                .RunCommandAsync<BsonDocument>(new BsonDocument("hello", 1), ReadPreference.Primary, cancellationToken).ConfigureAwait(false);

            return Results.Ok(new
            {
                Primary = hello["primary"].AsString,
                Members = hello["hosts"].AsBsonArray.Select(host => host.AsString).ToArray(),
            });
        });

        apiGroup.MapPost("/mongo/documents/{id}", async (string id, IConfiguration configuration, CancellationToken cancellationToken) =>
        {
            await GetDocuments(configuration).InsertOneAsync(new BsonDocument("_id", id), cancellationToken: cancellationToken).ConfigureAwait(false);

            return Results.Created($"/api/mongo/documents/{Uri.EscapeDataString(id)}", id);
        });

        apiGroup.MapGet("/mongo/documents/{id}", async (string id, IConfiguration configuration, CancellationToken cancellationToken) =>
            await GetDocuments(configuration).Find(new BsonDocument("_id", id)).AnyAsync(cancellationToken).ConfigureAwait(false)
                ? Results.Ok(id)
                : Results.NotFound());
    }

    /// <summary>
    /// Uses majority writes so confirmed documents survive a primary change.
    /// </summary>
    private static IMongoCollection<BsonDocument> GetDocuments(IConfiguration configuration) =>
        new MongoClient(configuration.GetConnectionString("mongo"))
            .GetDatabase("PlaygroundDatabase")
            .GetCollection<BsonDocument>("ReplicaSetDocuments")
            .WithWriteConcern(WriteConcern.WMajority);
}
