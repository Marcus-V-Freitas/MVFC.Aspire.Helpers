namespace MVFC.Aspire.Helpers.GcpBigtable.Annotations;

/// <summary>Tracks the emulator supplying the consumer's SDK-global endpoint variable.</summary>
internal sealed class BigtableReferenceAnnotation(BigtableEmulatorResource resource) : IResourceAnnotation
{
    /// <summary>Emulator selected for this consumer.</summary>
    internal BigtableEmulatorResource Resource { get; } = resource;
}
