namespace MVFC.Aspire.Helpers.GcpBigtable.Annotations;

/// <summary>Prevents duplicate initialization waits on a consumer.</summary>
internal sealed class BigtableWaitAnnotation(BigtableEmulatorResource resource) : IResourceAnnotation
{
    /// <summary>Emulator whose initialization gates the consumer.</summary>
    internal BigtableEmulatorResource Resource { get; } = resource;
}
