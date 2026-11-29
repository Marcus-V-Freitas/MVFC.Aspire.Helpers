namespace MVFC.Aspire.Helpers.GcpBigtable.Annotations;

/// <summary>Retains a single initialization result per emulator for all consumers.</summary>
internal sealed class BigtableInitializationAnnotation : IResourceAnnotation
{
    /// <summary>Protects shared task creation.</summary>
    private readonly Lock _sync = new();

    /// <summary>Preserves success or failure without replaying partial writes automatically.</summary>
    private Task? _execution;

    /// <summary>Starts initialization once with application lifetime cancellation.</summary>
    internal Task ExecuteAsync(BigtableEmulatorResource resource, CancellationToken cancellationToken)
    {
        lock (_sync)
            return _execution ??= BigtableEmulatorInitializer.InitializeAsync(resource, cancellationToken);
    }

    /// <summary>Waits without allowing an individual consumer to cancel shared work.</summary>
    internal async Task WaitAsync(BigtableEmulatorResource resource, Task resourceReady,
        CancellationToken applicationStopping, CancellationToken consumerCancellation)
    {
        consumerCancellation.ThrowIfCancellationRequested();
        await resourceReady.WaitAsync(consumerCancellation).ConfigureAwait(false);
        await ExecuteAsync(resource, applicationStopping).WaitAsync(consumerCancellation).ConfigureAwait(false);
    }
}
