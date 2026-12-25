namespace MVFC.Aspire.Helpers.IbmMQ;

/// <summary>Registers and configures IBM MQ in an Aspire AppHost.</summary>
public static class IbmMQExtensions
{
    private const string IMAGE = "ibm-messaging/mq";
    private const string REGISTRY = "icr.io";
    private const string TAG = "9.4.5.1-r1";
    private const int MQ_PORT = 1414;
    private const int METRICS_PORT = 9157;
    private const UnixFileMode READ_ONLY = UnixFileMode.UserRead | UnixFileMode.GroupRead | UnixFileMode.OtherRead;

    /// <summary>Adds a queue manager. Startup fails until AcceptLicense is called.</summary>
    public static IResourceBuilder<IbmMQResource> AddIbmMQ(
        this IDistributedApplicationBuilder builder, string name, string queueManager = "QM1", int? port = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(queueManager);

        var resource = new IbmMQResource(name, queueManager);
        builder.AddResource(resource.PasswordParameter);

        var mq = builder.AddResource(resource)
            .WithImage(IMAGE, TAG)
            .WithImageRegistry(REGISTRY)
            .WithEnvironment("MQ_QMGR_NAME", queueManager)
            .WithEnvironment("MQ_ENABLE_METRICS", "true")
            .WithEndpoint(port: port, targetPort: MQ_PORT, name: IbmMQResource.MQ_ENDPOINT_NAME)
            .WithHttpEndpoint(targetPort: METRICS_PORT, name: IbmMQResource.METRICS_ENDPOINT_NAME)
            .WithHttpHealthCheck("/metrics", endpointName: IbmMQResource.METRICS_ENDPOINT_NAME);

        builder.Eventing.Subscribe<BeforeStartEvent>((_, _) =>
        {
            if (!resource.LicenseAccepted)
                throw new InvalidOperationException($"IBM MQ resource '{name}' requires AcceptLicense(). Read the IBM terms first.");

            mq.WithContainerFiles("/run/secrets",
                [new ContainerFile { Name = "mqAppPassword", Contents = resource.Password, Mode = READ_ONLY }]);

            if (resource.Queues.Count > 0)
            {
                mq.WithContainerFiles("/etc/mqm",
                    [new ContainerFile { Name = "20-aspire.mqsc", Contents = MqscBuilder.Build(resource.Queues), Mode = READ_ONLY }]);
            }

            return Task.CompletedTask;
        });

        return mq;
    }

    /// <summary>Records that the AppHost author accepts the IBM MQ Advanced for Developers terms.</summary>
    public static IResourceBuilder<IbmMQResource> AcceptLicense(this IResourceBuilder<IbmMQResource> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Resource.LicenseAccepted = true;

        return builder.WithEnvironment("LICENSE", "accept");
    }

    /// <summary>Configures the password for the IBM MQ <c>app</c> user.</summary>
    public static IResourceBuilder<IbmMQResource> WithCredentials(
        this IResourceBuilder<IbmMQResource> builder, string password)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);
        builder.Resource.Password = password;

        return builder;
    }

    /// <summary>Creates local queues when the queue manager is created.</summary>
    public static IResourceBuilder<IbmMQResource> WithQueues(
        this IResourceBuilder<IbmMQResource> builder, params IReadOnlyList<IbmMQQueueConfig> queues)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(queues);
        builder.Resource.Queues.AddRange(queues);

        return builder;
    }

    /// <summary>Persists queue manager data.</summary>
    public static IResourceBuilder<IbmMQResource> WithDataVolume(
        this IResourceBuilder<IbmMQResource> builder, string volumeName)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(volumeName);

        return builder.WithVolume(volumeName, "/mnt/mqm");
    }

    /// <summary>Adds a connection string reference to the IBM MQ resource in a project.</summary>
    public static IResourceBuilder<ProjectResource> WithReference(
        this IResourceBuilder<ProjectResource> project, IResourceBuilder<IbmMQResource> mq)
        => WithReference<ProjectResource>(project, mq);

    /// <summary>Adds a connection string reference to the IBM MQ resource in an environment-capable consumer.</summary>
    /// <typeparam name="TResource">Consumer resource type.</typeparam>
    public static IResourceBuilder<TResource> WithReference<TResource>(
        this IResourceBuilder<TResource> project, IResourceBuilder<IbmMQResource> mq)
        where TResource : IResourceWithEnvironment
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(mq);

        return project.WithReference(source: mq);
    }
}
