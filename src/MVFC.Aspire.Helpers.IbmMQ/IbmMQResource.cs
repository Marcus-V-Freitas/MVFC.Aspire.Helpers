namespace MVFC.Aspire.Helpers.IbmMQ;

/// <summary>IBM MQ queue manager running in the developer container image.</summary>
public sealed class IbmMQResource(string name, string queueManager) : ContainerResource(name), IResourceWithConnectionString
{
    internal const string MQ_ENDPOINT_NAME = "mq";
    internal const string METRICS_ENDPOINT_NAME = "metrics";
    internal const string APP_USER = "app";
    internal const string APP_CHANNEL = "DEV.APP.SVRCONN";

    private ParameterResource? _passwordParameter;

    /// <summary>Queue manager name.</summary>
    public string QueueManager { get; } = queueManager;

    /// <summary>MQ listener endpoint.</summary>
    public EndpointReference MqEndpoint => new(this, MQ_ENDPOINT_NAME);

    /// <summary>Host, port, queue manager, channel and credentials of the app user.</summary>
    public ReferenceExpression ConnectionStringExpression => ReferenceExpression.Create(
        $"Host={MqEndpoint.Property(EndpointProperty.Host)};Port={MqEndpoint.Property(EndpointProperty.Port)};QueueManager={QueueManager};Channel={APP_CHANNEL};Username={APP_USER};Password={PasswordParameter}");

    internal ParameterResource PasswordParameter => _passwordParameter ??= new($"{Name}-password", _ => Password, secret: true);

    internal string Password { get; set; } = "passw0rd";

    internal bool LicenseAccepted { get; set; }

    internal List<IbmMQQueueConfig> Queues { get; } = [];
}
