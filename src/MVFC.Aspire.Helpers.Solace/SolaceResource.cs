namespace MVFC.Aspire.Helpers.Solace;

/// <summary>Solace event broker, Standard edition.</summary>
public sealed class SolaceResource(string name) : ContainerResource(name), IResourceWithConnectionString
{
    internal const string SMF_ENDPOINT_NAME = "smf";
    internal const string SEMP_ENDPOINT_NAME = "semp";
    internal const string HEALTH_ENDPOINT_NAME = "health";
    internal const string ADMIN_USER = "admin";

    private ParameterResource? _passwordParameter;

    /// <summary>Messaging endpoint.</summary>
    public EndpointReference SmfEndpoint => new(this, SMF_ENDPOINT_NAME);

    /// <summary>Management API endpoint.</summary>
    public EndpointReference SempEndpoint => new(this, SEMP_ENDPOINT_NAME);

    /// <summary>Messaging address used as the SDK session host.</summary>
    public ReferenceExpression ConnectionStringExpression => ReferenceExpression.Create(
        $"tcp://{SmfEndpoint.Property(EndpointProperty.Host)}:{SmfEndpoint.Property(EndpointProperty.Port)}");

    internal ParameterResource PasswordParameter => _passwordParameter ??= new($"{Name}-password", _ => Password, secret: true);

    internal string Password { get; set; } = "admin";

    internal List<SolaceQueueConfig> Queues { get; } = [];
}
