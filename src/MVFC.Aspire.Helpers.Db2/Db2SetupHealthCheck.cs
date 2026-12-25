namespace MVFC.Aspire.Helpers.Db2;

/// <summary>Reports healthy after the image logs the end of its setup.</summary>
internal sealed class Db2SetupHealthCheck(ResourceLoggerService logs, Db2Resource resource) : IHealthCheck
{
    internal const string READY_MESSAGE = "Setup has completed.";

    private readonly Lock _sync = new();
    private Task? _setup;

    /// <summary>Starts one log watcher and reports its state without blocking.</summary>
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            if (_setup is null || _setup.IsFaulted)
                _setup = WaitForSetupAsync();

            return Task.FromResult(_setup.IsCompletedSuccessfully
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("Db2 is still creating the instance and database."));
        }
    }

    /// <summary>Reads container logs until the ready message appears.</summary>
    private async Task WaitForSetupAsync()
    {
        await foreach (var batch in logs.WatchAsync(resource).ConfigureAwait(false))
        {
            if (batch.Any(line => line.Content.Contains(READY_MESSAGE, StringComparison.Ordinal)))
                return;
        }

        throw new InvalidOperationException("Db2 logs ended before setup completed.");
    }
}
