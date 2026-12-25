namespace MVFC.Aspire.Helpers.Mongo.HealthChecks;

/// <summary>
/// Checks every configured member directly and succeeds when one of them is a writable primary.
/// </summary>
/// <param name="resource">MongoDB resource whose member count is read after AppHost configuration.</param>
/// <param name="createProbe">Optional probe factory receiving the member endpoint and the expected member count.</param>
internal sealed class MongoMembersHealthCheck(
    MongoReplicaSetResource resource,
    Func<EndpointReference, int, IHealthCheck>? createProbe = null) : IHealthCheck
{
    /// <summary>
    /// Probes reused across checks, created only after the member count is final.
    /// </summary>
    private readonly Lazy<IHealthCheck[]> _probes = new(() =>
        [.. resource.MemberEndpoints.Select(endpoint => createProbe is null
            ? new MongoPrimaryHealthCheck(endpoint, expectedMembers: resource.Members)
            : createProbe(endpoint, resource.Members))]);

    /// <summary>
    /// Probes members concurrently so that one unavailable member does not exhaust the deadline.
    /// </summary>
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var results = await Task.WhenAll(_probes.Value.Select(probe => probe.CheckHealthAsync(context, cancellationToken))).ConfigureAwait(false);
        var healthy = results.Any(result => result.Status == HealthStatus.Healthy);

        return healthy ? HealthCheckResult.Healthy() : results[0];
    }
}
