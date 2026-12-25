namespace MVFC.Aspire.Helpers.Mongo.HealthChecks;

/// <summary>
/// Checks for a writable MongoDB primary using a client reused across probes.
/// </summary>
internal sealed class MongoPrimaryHealthCheck : IHealthCheck
{
    /// <summary>
    /// Deferred endpoint allocated by Aspire before probing.
    /// </summary>
    private readonly EndpointReference _endpoint;

    /// <summary>
    /// Executes hello with the probe cancellation budget.
    /// </summary>
    private readonly Func<CancellationToken, Task<BsonDocument>> _readHello;

    /// <summary>
    /// Members that must be present before the Replica Set is considered ready.
    /// </summary>
    private readonly int _expectedMembers;

    /// <summary>
    /// Creates a probe whose MongoDB client is initialized only after endpoint allocation.
    /// </summary>
    internal MongoPrimaryHealthCheck(
        EndpointReference endpoint,
        Func<CancellationToken, Task<BsonDocument>>? readHello = null,
        int expectedMembers = 1)
    {
        _endpoint = endpoint;
        _expectedMembers = expectedMembers;
        var client = new Lazy<IMongoClient>(() => new MongoClient(new MongoClientSettings
        {
            Server = new MongoServerAddress(
                endpoint.Host == "localhost" ? MongoDefaults.LOOPBACK_ADDRESS : endpoint.Host, endpoint.Port),
            DirectConnection = true,
            ConnectTimeout = TimeSpan.FromSeconds(2),
            ServerSelectionTimeout = TimeSpan.FromSeconds(2),
        }));

        _readHello = readHello ?? (ct => client.Value.GetDatabase("admin")
            .RunCommandAsync<BsonDocument>(new BsonDocument("hello", 1), cancellationToken: ct));
    }

    /// <summary>
    /// Reports election or connectivity failures without exposing connection details.
    /// </summary>
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_endpoint.IsAllocated)
            return HealthCheckResult.Unhealthy("MongoDB endpoint is not yet allocated.");

        try
        {
            var hello = await _readHello(cancellationToken).ConfigureAwait(false);

            if (!hello.TryGetValue("isWritablePrimary", out var primary) || !primary.IsBoolean || !primary.AsBoolean)
                return HealthCheckResult.Unhealthy("MongoDB has not elected a writable primary.");

            return _expectedMembers == 1 || CountMembers(hello) == _expectedMembers
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("MongoDB members are still being configured.");
        }
        catch (Exception ex) when (ex is MongoException or TimeoutException)
        {
            return HealthCheckResult.Unhealthy("MongoDB primary is not reachable.");
        }
    }

    /// <summary>
    /// Counts the members announced by the Replica Set.
    /// </summary>
    private static int CountMembers(BsonDocument hello) =>
        hello.TryGetValue("hosts", out var hosts) && hosts.IsBsonArray ? hosts.AsBsonArray.Count : 0;
}
