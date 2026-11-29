namespace MVFC.Aspire.Helpers.GcpBigtable.Processors;

/// <summary>Owns validation, endpoint resolution, clients and the shared initialization deadline.</summary>
internal static class BigtableEmulatorInitializer
{
    /// <summary>Initializes using endpoint-local clients without changing process environment variables.</summary>
    internal static async Task InitializeAsync(BigtableEmulatorResource resource, CancellationToken cancellationToken,
        TimeProvider? timeProvider = null)
    {
        var tables = BigtableConfigurationValidator.GetTables(resource.Configs, resource.Seeds);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(resource.ConfigurationTimeoutSeconds), timeProvider ?? TimeProvider.System);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);

        try
        {
            var endpoint = await resource.ConnectionStringExpression.GetValueAsync(deadline.Token).ConfigureAwait(false) ?? throw new InvalidOperationException("Bigtable emulator endpoint was not resolved.");

            var admin = await new BigtableTableAdminClientBuilder
            {
                Endpoint = endpoint,
                ChannelCredentials = ChannelCredentials.Insecure,
            }.BuildAsync(deadline.Token).ConfigureAwait(false);

            var data = await new BigtableClientBuilder
            {
                Endpoint = endpoint,
                ChannelCredentials = ChannelCredentials.Insecure,
            }.BuildAsync(deadline.Token).ConfigureAwait(false);

            await BigtableConfigProcessor.ConfigureAsync(tables, admin, deadline.Token).ConfigureAwait(false);
            await BigtableSeedProcessor.SeedAsync(resource.Seeds, data, deadline.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested && timeout.IsCancellationRequested)
        {
            throw new TimeoutException($"Bigtable initialization exceeded {resource.ConfigurationTimeoutSeconds.ToString(CultureInfo.InvariantCulture)} seconds for '{resource.Name}'.", exception);
        }
    }
}
