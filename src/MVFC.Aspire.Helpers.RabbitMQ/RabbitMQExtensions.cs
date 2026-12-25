namespace MVFC.Aspire.Helpers.RabbitMQ;

/// <summary>
/// Provides extension methods to simplify the configuration and integration of the RabbitMQ resource
/// in distributed applications using Aspire.
/// </summary>
public static class RabbitMQExtensions
{
    /// <summary>
    /// Adds a RabbitMQ resource to the distributed application with default settings.
    /// Use fluent methods such as WithCredentials, WithExchanges, WithQueues, WithDataVolume to customize.
    /// </summary>
    public static IResourceBuilder<RabbitMQResource> AddRabbitMQ(
        this IDistributedApplicationBuilder builder,
        string name,
        int amqpPort = RabbitMQDefaults.DEFAULT_AMQP_PORT,
        int httpPort = RabbitMQDefaults.DEFAULT_MANAGEMENT_PORT)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(builder);

        var resource = new RabbitMQResource(name);
        builder.AddResource(resource.UsernameParameter);
        builder.AddResource(resource.PasswordParameter);

        var rb = builder.AddResource(resource)
            .WithDockerImage(
                image: RabbitMQDefaults.DEFAULT_RABBIT_MQ_IMAGE,
                tag: RabbitMQDefaults.DEFAULT_RABBIT_MQ_TAG)
            .WithRabbitEndpoint(amqpPort, httpPort)
            .WithEnvironment(ctx =>
            {
                ctx.EnvironmentVariables[RabbitMQDefaults.DEFAULT_USER_ENV_VAR] = resource.Username;
                ctx.EnvironmentVariables[RabbitMQDefaults.DEFAULT_PASS_ENV_VAR] = resource.Password;
            });

        RegisterDefinitionsLoader(builder, resource, rb);

        return rb;
    }

    /// <summary>
    /// Replaces the Docker image used by the RabbitMQ resource.
    /// </summary>
    public static IResourceBuilder<RabbitMQResource> WithDockerImage(
        this IResourceBuilder<RabbitMQResource> builder,
        string image,
        string tag)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(image);
        ArgumentNullException.ThrowIfNullOrWhiteSpace(tag);
        ArgumentNullException.ThrowIfNull(builder);

        return builder.WithImage(image).WithImageTag(tag);
    }

    /// <summary>
    /// Configures RabbitMQ access credentials.
    /// </summary>
    public static IResourceBuilder<RabbitMQResource> WithCredentials(
        this IResourceBuilder<RabbitMQResource> builder,
        string username,
        string password)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(username);
        ArgumentNullException.ThrowIfNullOrWhiteSpace(password);
        ArgumentNullException.ThrowIfNull(builder);

        builder.Resource.Username = username;
        builder.Resource.Password = password;
        return builder;
    }

    /// <summary>
    /// Configures a single exchange to be automatically created in RabbitMQ via definitions.json.
    /// Repeated calls accumulate exchanges in declaration order.
    /// </summary>
    /// <param name="builder">RabbitMQ resource builder.</param>
    /// <param name="name">Exchange name.</param>
    /// <param name="type">Exchange type (direct, topic, fanout, headers).</param>
    /// <param name="durable">Whether the exchange should be durable.</param>
    /// <param name="autoDelete">Whether the exchange should be auto-deleted when unused.</param>
    public static IResourceBuilder<RabbitMQResource> WithExchange(
        this IResourceBuilder<RabbitMQResource> builder,
        string name,
        string type = "direct",
        bool durable = true,
        bool autoDelete = false)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(type);

        return builder.WithExchanges(new ExchangeConfig(name, type, durable, autoDelete));
    }

    /// <summary>
    /// Configures exchanges to be automatically created in RabbitMQ via definitions.json.
    /// </summary>
    internal static IResourceBuilder<RabbitMQResource> WithExchanges(
        this IResourceBuilder<RabbitMQResource> builder,
        params IReadOnlyList<ExchangeConfig> exchanges)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(exchanges);

        builder.Resource.Exchanges ??= [];
        builder.Resource.Exchanges.AddRange(exchanges);
        return builder;
    }

    /// <summary>
    /// Configures a single queue to be automatically created in RabbitMQ via definitions.json.
    /// Repeated calls accumulate queues in declaration order, and multiple bindings per queue are supported.
    /// </summary>
    /// <param name="builder">RabbitMQ resource builder.</param>
    /// <param name="name">Queue name.</param>
    /// <param name="configure">Optional callback to configure bindings, durability, dead-lettering, and TTL.</param>
    public static IResourceBuilder<RabbitMQResource> WithQueue(
        this IResourceBuilder<RabbitMQResource> builder,
        string name,
        Action<RabbitMQQueueConfigBuilder>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var queueBuilder = new RabbitMQQueueConfigBuilder(name);
        configure?.Invoke(queueBuilder);
        var (queue, extraBindings) = queueBuilder.Build();

        builder.WithQueues(queue);

        if (extraBindings.Count > 0)
        {
            builder.Resource.ExtraBindings ??= [];
            builder.Resource.ExtraBindings.AddRange(extraBindings);
        }

        return builder;
    }

    /// <summary>
    /// Configures queues to be automatically created in RabbitMQ via definitions.json.
    /// </summary>
    internal static IResourceBuilder<RabbitMQResource> WithQueues(
        this IResourceBuilder<RabbitMQResource> builder,
        params IReadOnlyList<QueueConfig> queues)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(queues);

        builder.Resource.Queues ??= [];
        builder.Resource.Queues.AddRange(queues);
        return builder;
    }

    /// <summary>
    /// Configures a Docker volume for RabbitMQ data persistence.
    /// </summary>
    public static IResourceBuilder<RabbitMQResource> WithDataVolume(
        this IResourceBuilder<RabbitMQResource> builder,
        string volumeName)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(volumeName);
        ArgumentNullException.ThrowIfNull(builder);

        return builder.WithVolume(volumeName, RabbitMQDefaults.DATA_VOLUME_PATH);
    }

    /// <summary>
    /// Adds a reference to the RabbitMQ resource in the project, configuring WaitFor
    /// and the connection string via native WithReference.
    /// </summary>
    public static IResourceBuilder<ProjectResource> WithReference(
        this IResourceBuilder<ProjectResource> project,
        IResourceBuilder<RabbitMQResource> rabbitMQ)
        => WithReference<ProjectResource>(project, rabbitMQ);

    /// <summary>
    /// Adds the RabbitMQ connection reference to an environment-capable consumer.
    /// </summary>
    /// <typeparam name="TResource">The consumer resource type.</typeparam>
    public static IResourceBuilder<TResource> WithReference<TResource>(
        this IResourceBuilder<TResource> project,
        IResourceBuilder<RabbitMQResource> rabbitMQ)
        where TResource : IResourceWithEnvironment
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(rabbitMQ);

        return project.WithReference(source: rabbitMQ);
    }

    /// <summary>
    /// Configures the AMQP and Management HTTP endpoints for the RabbitMQ resource, without proxy, with health check.
    /// </summary>
    private static IResourceBuilder<RabbitMQResource> WithRabbitEndpoint(
        this IResourceBuilder<RabbitMQResource> resource,
        int amqpPort,
        int httpPort)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(amqpPort, IPEndPoint.MinPort);
        ArgumentOutOfRangeException.ThrowIfLessThan(httpPort, IPEndPoint.MinPort);

        return resource.WithEndpoint(
                port: amqpPort,
                targetPort: RabbitMQDefaults.DEFAULT_AMQP_PORT,
                name: RabbitMQResource.AMQP_ENDPOINT_NAME,
                isProxied: true)
            .WithHttpEndpoint(
                port: httpPort,
                targetPort: RabbitMQDefaults.DEFAULT_MANAGEMENT_PORT,
                name: RabbitMQResource.MANAGEMENT_ENDPOINT_NAME,
                isProxied: true)
            .WithHttpHealthCheck(endpointName: RabbitMQResource.MANAGEMENT_ENDPOINT_NAME);
    }

    /// <summary>
    /// Registers the BeforeStartEvent subscriber responsible for generating and mounting the RabbitMQ definitions.json
    /// file before resource initialization, if exchanges or queues are configured.
    /// </summary>
    private static void RegisterDefinitionsLoader(
        IDistributedApplicationBuilder appBuilder,
        RabbitMQResource resource,
        IResourceBuilder<RabbitMQResource> rb)
    {
        // Deferred definitions.json generation - runs after all With* calls
        appBuilder.Eventing.Subscribe<BeforeStartEvent>((_, _) =>
        {
            if (resource.Exchanges?.Count > 0 || resource.Queues?.Count > 0)
            {
                var definitions = RabbitMQDefinitionsBuilder.Build(resource);
                var definitionsJson = JsonSerializer.Serialize(definitions, RabbitMQDefinitionsBuilder.JsonOptions);

                rb.WithContainerFiles(RabbitMQDefaults.DEFINITIONS_DIR_PATH,
                [
                    new ContainerFile
                    {
                        Name = RabbitMQDefaults.DEFINITIONS_FILENAME,
                        Contents = definitionsJson,
                        Mode = UnixFileMode.UserRead | UnixFileMode.UserWrite |
                               UnixFileMode.GroupRead | UnixFileMode.OtherRead
                    }
                ])
                .WithEnvironment(RabbitMQDefaults.ADDITIONAL_ERL_ARGS_ENV_VAR, RabbitMQDefaults.ADDITIONAL_ERL_ARGS_VALUE);
            }
            return Task.CompletedTask;
        });
    }
}
