namespace MVFC.Aspire.Helpers.Solace;

/// <summary>Registers and configures Solace in an Aspire AppHost.</summary>
public static class SolaceExtensions
{
    private const string IMAGE = "solace/solace-pubsub-standard";
    private const string TAG = "10.26.0";
    private const int SMF_PORT = 55555;
    private const int SEMP_PORT = 8080;
    private const int HEALTH_PORT = 5550;

    /// <summary>Adds a standalone broker with its required shared memory and file limits.</summary>
    public static IResourceBuilder<SolaceResource> AddSolace(
        this IDistributedApplicationBuilder builder, string name, int? smfPort = null, int? sempPort = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var resource = new SolaceResource(name);
        builder.AddResource(resource.PasswordParameter);

        return builder.AddResource(resource)
            .WithImage(IMAGE, TAG)
            .WithContainerRuntimeArgs("--shm-size=1g", "--ulimit", "nofile=2448:1048576")
            .WithEnvironment("username_admin_globalaccesslevel", "admin")
            .WithEnvironment("username_admin_password", resource.PasswordParameter)
            .WithEndpoint(port: smfPort, targetPort: SMF_PORT, name: SolaceResource.SMF_ENDPOINT_NAME)
            .WithHttpEndpoint(port: sempPort, targetPort: SEMP_PORT, name: SolaceResource.SEMP_ENDPOINT_NAME)
            .WithHttpEndpoint(targetPort: HEALTH_PORT, name: SolaceResource.HEALTH_ENDPOINT_NAME)
            .WithHttpHealthCheck("/health-check/guaranteed-active", endpointName: SolaceResource.HEALTH_ENDPOINT_NAME)
            .OnResourceReady(async (solace, _, cancellationToken) =>
            {
                using var client = new HttpClient { BaseAddress = new Uri(solace.SempEndpoint.Url) };
                await SolaceInitializer.InitializeAsync(solace, client, cancellationToken).ConfigureAwait(false);
            });
    }

    /// <summary>Configures the password for the Solace <c>admin</c> management user.</summary>
    public static IResourceBuilder<SolaceResource> WithCredentials(
        this IResourceBuilder<SolaceResource> builder, string password)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);
        builder.Resource.Password = password;

        return builder;
    }

    /// <summary>Creates a durable queue in the default message VPN.</summary>
    /// <param name="builder">Solace resource builder.</param>
    /// <param name="name">Queue name.</param>
    /// <param name="topics">Topic subscriptions; wildcards such as orders/&gt; are supported.</param>
    public static IResourceBuilder<SolaceResource> WithQueue(
        this IResourceBuilder<SolaceResource> builder,
        string name,
        params string[] topics)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(topics);

        return builder.WithQueues(new SolaceQueueConfig(name, topics));
    }

    /// <summary>Creates durable queues in the default message VPN.</summary>
    internal static IResourceBuilder<SolaceResource> WithQueues(
        this IResourceBuilder<SolaceResource> builder, params IReadOnlyList<SolaceQueueConfig> queues)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(queues);
        builder.Resource.Queues.AddRange(queues);

        return builder;
    }

    /// <summary>Persists broker configuration and messages.</summary>
    public static IResourceBuilder<SolaceResource> WithDataVolume(
        this IResourceBuilder<SolaceResource> builder, string volumeName)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(volumeName);

        return builder.WithVolume(volumeName, "/var/lib/solace");
    }

    /// <summary>Adds a connection string reference to the Solace resource in a project.</summary>
    public static IResourceBuilder<ProjectResource> WithReference(
        this IResourceBuilder<ProjectResource> project, IResourceBuilder<SolaceResource> solace)
        => WithReference<ProjectResource>(project, solace);

    /// <summary>Adds a connection string reference to the Solace resource in an environment-capable consumer.</summary>
    /// <typeparam name="TResource">Consumer resource type.</typeparam>
    public static IResourceBuilder<TResource> WithReference<TResource>(
        this IResourceBuilder<TResource> project, IResourceBuilder<SolaceResource> solace)
        where TResource : IResourceWithEnvironment
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(solace);

        return project.WithReference(source: solace);
    }
}
