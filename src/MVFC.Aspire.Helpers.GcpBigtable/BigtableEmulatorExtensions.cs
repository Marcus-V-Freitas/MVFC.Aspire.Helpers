namespace MVFC.Aspire.Helpers.GcpBigtable;

/// <summary>Registers, configures and connects the Bigtable emulator using Aspire resources.</summary>
public static class BigtableEmulatorExtensions
{
    /// <summary>Adds the official emulator with TCP health checks and deferred initialization.</summary>
    public static IResourceBuilder<BigtableEmulatorResource> AddGcpBigtable(
        this IDistributedApplicationBuilder builder, string name, int port = BigtableDefaults.PORT)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfLessThan(port, IPEndPoint.MinPort);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(port, IPEndPoint.MaxPort);

        var resource = new BigtableEmulatorResource(name);
        var emulator = builder.AddResource(resource)
            .WithDockerImage(BigtableDefaults.IMAGE, BigtableDefaults.IMAGE_TAG)
            .WithImageSHA256(BigtableDefaults.IMAGE_DIGEST)
            .WithArgs("gcloud", "beta", "emulators", "bigtable", "start", $"--host-port=0.0.0.0:{BigtableDefaults.PORT}")
            .WithEndpoint(port: port, targetPort: BigtableDefaults.PORT,
                name: BigtableEmulatorResource.GRPC_ENDPOINT_NAME, isProxied: true);

        var healthKey = $"bigtable_{name}";
        builder.Services.AddHealthChecks().Add(new HealthCheckRegistration(healthKey,
            _ => new BigtableTcpHealthCheck(resource.GrpcEndpoint), failureStatus: null, tags: null, TimeSpan.FromSeconds(3)));

        emulator.WithHealthCheck(healthKey);

        var initialization = new BigtableInitializationAnnotation();
        emulator.WithAnnotation(initialization);
        builder.Eventing.Subscribe<BeforeStartEvent>((_, _) =>
        {
            BigtableConfigurationValidator.GetTables(resource.Configs, resource.Seeds);
            return Task.CompletedTask;
        });

        emulator.OnResourceReady((_, ready, _) => initialization.ExecuteAsync(resource, ready.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping));

        return emulator;
    }

    /// <summary>
    /// Declares a Bigtable project and logical instance with tables and optional seed rows using a fluent callback.
    /// Repeated calls accumulate configurations and seeds in declaration order.
    /// </summary>
    /// <param name="builder">Bigtable emulator resource builder.</param>
    /// <param name="projectId">GCP project identifier.</param>
    /// <param name="instanceId">Logical Bigtable instance identifier.</param>
    /// <param name="configure">Optional callback to declare tables, column families, and seed rows.</param>
    public static IResourceBuilder<BigtableEmulatorResource> WithInstance(
        this IResourceBuilder<BigtableEmulatorResource> builder,
        string projectId,
        string instanceId,
        Action<BigtableInstanceConfigBuilder>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(projectId);
        ArgumentException.ThrowIfNullOrWhiteSpace(instanceId);

        var instanceBuilder = new BigtableInstanceConfigBuilder(projectId, instanceId);
        configure?.Invoke(instanceBuilder);
        var (config, seeds) = instanceBuilder.Build();

        builder.WithBigtableConfigs(config);
        if (seeds.Count > 0)
            builder.WithDataSeed([.. seeds]);

        return builder;
    }

    /// <summary>Adds table declarations; repeated declarations merge their required families.</summary>
    internal static IResourceBuilder<BigtableEmulatorResource> WithBigtableConfigs(
        this IResourceBuilder<BigtableEmulatorResource> builder, params BigtableConfig[] configs)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(configs);
        builder.Resource.Configs = [.. builder.Resource.Configs, .. configs];

        return builder;
    }

    /// <summary>Adds repeatable seeds that are validated against all configured tables before startup.</summary>
    internal static IResourceBuilder<BigtableEmulatorResource> WithDataSeed(
        this IResourceBuilder<BigtableEmulatorResource> builder, params BigtableSeed[] seeds)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(seeds);
        builder.Resource.Seeds = [.. builder.Resource.Seeds, .. seeds];

        return builder;
    }

    /// <summary>Sets the shared endpoint, provisioning and seed deadline in whole seconds.</summary>
    public static IResourceBuilder<BigtableEmulatorResource> WithConfigurationTimeout(
        this IResourceBuilder<BigtableEmulatorResource> builder, int seconds)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentOutOfRangeException.ThrowIfLessThan(seconds, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(seconds, 4_294_967);
        builder.Resource.ConfigurationTimeoutSeconds = seconds;

        return builder;
    }

    /// <summary>Overrides the image and tag, clearing any previously selected digest.</summary>
    public static IResourceBuilder<BigtableEmulatorResource> WithDockerImage(
        this IResourceBuilder<BigtableEmulatorResource> builder, string image, string tag)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(image);
        ArgumentException.ThrowIfNullOrWhiteSpace(tag);

        return builder.WithImage(image).WithImageTag(tag);
    }

    /// <summary>Injects the named connection and SDK endpoint into a legacy project consumer.</summary>
    public static IResourceBuilder<ProjectResource> WithReference(
        this IResourceBuilder<ProjectResource> project, IResourceBuilder<BigtableEmulatorResource> bigtable)
        => WithReference<ProjectResource>(project, bigtable);

    /// <summary>Injects the named connection and BIGTABLE_EMULATOR_HOST without adding a startup wait.</summary>
    /// <typeparam name="TResource">Environment-capable consumer type.</typeparam>
    public static IResourceBuilder<TResource> WithReference<TResource>(
        this IResourceBuilder<TResource> project, IResourceBuilder<BigtableEmulatorResource> bigtable)
        where TResource : IResourceWithEnvironment
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(bigtable);
        var existing = project.Resource.Annotations.OfType<BigtableReferenceAnnotation>().SingleOrDefault();

        if (existing is not null)
        {
            if (!ReferenceEquals(existing.Resource, bigtable.Resource))
                throw new InvalidOperationException("A consumer cannot reference multiple BIGTABLE_EMULATOR_HOST destinations. Use separate consumers or explicitly configured named clients.");

            return project;
        }

        return project.WithAnnotation(new BigtableReferenceAnnotation(bigtable.Resource))
            .WithReference(source: bigtable)
            .WithEnvironment(BigtableDefaults.EMULATOR_HOST, bigtable.Resource.ConnectionStringExpression);
    }

    /// <summary>Waits for initialization before a legacy project starts.</summary>
    public static IResourceBuilder<ProjectResource> WaitForInitialization(
        this IResourceBuilder<ProjectResource> project, IResourceBuilder<BigtableEmulatorResource> bigtable)
        => WaitForInitialization<ProjectResource>(project, bigtable);

    /// <summary>Waits for transport readiness, table provisioning and shared seed completion before startup.</summary>
    /// <typeparam name="TResource">Consumer with environment and wait support.</typeparam>
    public static IResourceBuilder<TResource> WaitForInitialization<TResource>(
        this IResourceBuilder<TResource> project, IResourceBuilder<BigtableEmulatorResource> bigtable)
        where TResource : IResourceWithEnvironment, IResourceWithWaitSupport
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(bigtable);

        if (project.Resource.Annotations.OfType<BigtableWaitAnnotation>().Any(wait => ReferenceEquals(wait.Resource, bigtable.Resource)))
            return project;

        project.WithAnnotation(new BigtableWaitAnnotation(bigtable.Resource)).WaitFor(bigtable);
        var initialization = bigtable.Resource.Annotations.OfType<BigtableInitializationAnnotation>().Single();

        return project.OnBeforeResourceStarted(async (_, starting, ct) =>
        {
            var notifications = starting.Services.GetRequiredService<ResourceNotificationService>();
            var lifetime = starting.Services.GetRequiredService<IHostApplicationLifetime>();
            await initialization.WaitAsync(bigtable.Resource,
                notifications.WaitForResourceHealthyAsync(bigtable.Resource.Name, ct),
                lifetime.ApplicationStopping, ct).ConfigureAwait(false);
        });
    }
}
