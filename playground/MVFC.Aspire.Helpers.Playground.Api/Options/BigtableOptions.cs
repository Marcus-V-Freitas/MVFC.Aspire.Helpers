namespace MVFC.Aspire.Helpers.Playground.Api.Options;

/// <summary>Identifies the playground table provisioned by the AppHost.</summary>
public sealed class BigtableOptions
{
    /// <summary>Gets or sets the local project identifier.</summary>
    public string ProjectId { get; set; } = "test-project";

    /// <summary>Gets or sets the local instance identifier.</summary>
    public string InstanceId { get; set; } = "dev-instance";

    /// <summary>Gets or sets the table used by the examples.</summary>
    public string TableId { get; set; } = "users";
}
