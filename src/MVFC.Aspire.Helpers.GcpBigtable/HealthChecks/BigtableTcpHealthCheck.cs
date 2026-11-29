namespace MVFC.Aspire.Helpers.GcpBigtable.HealthChecks;

/// <summary>Checks TCP connectivity only; initialization completion is a separate contract.</summary>
internal sealed class BigtableTcpHealthCheck(EndpointReference endpoint) : IHealthCheck
{
    /// <summary>Attempts a connection to the allocated endpoint within the health registration deadline.</summary>
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        if (!endpoint.IsAllocated)
            return HealthCheckResult.Unhealthy("Bigtable endpoint is not allocated.");

        try
        {
            using var client = new TcpClient();

            await client.ConnectAsync(endpoint.Host, endpoint.Port, cancellationToken).ConfigureAwait(false);
            return HealthCheckResult.Healthy();
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy("Bigtable TCP connection failed.", exception);
        }
    }
}
