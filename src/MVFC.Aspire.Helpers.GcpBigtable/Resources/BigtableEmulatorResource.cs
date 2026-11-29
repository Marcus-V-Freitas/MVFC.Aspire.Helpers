namespace MVFC.Aspire.Helpers.GcpBigtable.Resources;

/// <summary>Bigtable emulator with a deferred SDK-compatible endpoint.</summary>
public sealed class BigtableEmulatorResource(string name) : ContainerResource(name), IResourceWithConnectionString
{
    /// <summary>Name of the gRPC endpoint.</summary>
    internal const string GRPC_ENDPOINT_NAME = "grpc";

    /// <summary>Endpoint allocated by Aspire.</summary>
    public EndpointReference GrpcEndpoint => new(this, GRPC_ENDPOINT_NAME);

    /// <summary>Emulator endpoint in host:port form, without an HTTP scheme.</summary>
    public ReferenceExpression ConnectionStringExpression => ReferenceExpression.Create(
        $"{GrpcEndpoint.Property(EndpointProperty.Host)}:{GrpcEndpoint.Property(EndpointProperty.Port)}");

    /// <summary>Current declarations, read after fluent configuration.</summary>
    internal IReadOnlyList<BigtableConfig> Configs { get; set; } = [];

    /// <summary>Seed batches targeting configured tables.</summary>
    internal IReadOnlyList<BigtableSeed> Seeds { get; set; } = [];

    /// <summary>Shared initialization deadline in seconds.</summary>
    internal int ConfigurationTimeoutSeconds { get; set; } = BigtableDefaults.CONFIGURATION_TIMEOUT_SECONDS;
}
