namespace MVFC.Aspire.Helpers.GcpFirestore;

/// <summary>
/// Extension methods to register the Google Cloud Firestore emulator in Aspire.
/// </summary>
public static class FirestoreEmulatorExtensions
{
    /// <summary>
    /// Adds the Google Cloud Firestore emulator to the distributed application.
    /// Use fluent methods such as WithFirestoreConfigs and WithDockerImage to customize.
    /// </summary>
    /// <param name="builder">The distributed application builder.</param>
    /// <param name="name">The resource name.</param>
    /// <param name="port">The port to expose the emulator. Default is FirestoreDefaults.DEFAULT_EXTERNAL_PORT.</param>
    /// <returns>A resource builder for the Firestore emulator resource.</returns>
    public static IResourceBuilder<FirestoreEmulatorResource> AddGcpFirestore(
        this IDistributedApplicationBuilder builder,
        string name,
        int port = FirestoreDefaults.DEFAULT_EXTERNAL_PORT)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfLessThan(port, IPEndPoint.MinPort);

        var resource = new FirestoreEmulatorResource(name);

        return builder.AddResource(resource)
                      .WithDockerImage(
                          image: FirestoreDefaults.EMULATOR_IMAGE,
                          tag: FirestoreDefaults.EMULATOR_IMAGE_TAG)
                      .WithImageSHA256(FirestoreDefaults.EMULATOR_IMAGE_SHA256)
                      .WithFirestoreEndpoint(port);
    }

    /// <summary>
    /// Adds a Firestore project configuration to the emulator.
    /// Repeated calls accumulate projects in declaration order.
    /// </summary>
    /// <param name="builder">The resource builder for the Firestore emulator.</param>
    /// <param name="projectId">GCP project ID used by Firestore.</param>
    /// <returns>The resource builder for chaining.</returns>
    public static IResourceBuilder<FirestoreEmulatorResource> WithProject(
        this IResourceBuilder<FirestoreEmulatorResource> builder,
        string projectId)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(projectId);

        return builder.WithFirestoreConfigs(new FirestoreConfig(projectId));
    }

    /// <summary>
    /// Adds multiple Firestore project configurations to the emulator.
    /// </summary>
    /// <param name="builder">The resource builder for the Firestore emulator.</param>
    /// <param name="configs">Firestore project configurations to add.</param>
    /// <returns>The resource builder for chaining.</returns>
    internal static IResourceBuilder<FirestoreEmulatorResource> WithFirestoreConfigs(
        this IResourceBuilder<FirestoreEmulatorResource> builder,
        params FirestoreConfig[] configs)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(configs);

        builder.Resource.FirestoreConfigs = [.. builder.Resource.FirestoreConfigs, .. configs];
        return builder;
    }

    /// <summary>
    /// Replaces the Docker image used by the Firestore resource.
    /// </summary>
    /// <param name="builder">The resource builder for the Firestore emulator.</param>
    /// <param name="image">The Docker image name.</param>
    /// <param name="tag">The Docker image tag.</param>
    /// <returns>The resource builder for chaining.</returns>
    public static IResourceBuilder<FirestoreEmulatorResource> WithDockerImage(
        this IResourceBuilder<FirestoreEmulatorResource> builder,
        string image,
        string tag)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNullOrWhiteSpace(image);
        ArgumentNullException.ThrowIfNullOrWhiteSpace(tag);

        return builder.WithImage(image)
                      .WithImageTag(tag);
    }

    /// <summary>
    /// Adds a reference to the Firestore resource in the project, injecting
    /// FIRESTORE_EMULATOR_HOST and all ProjectIds as a delimited environment variable.
    /// </summary>
    /// <param name="project">The project resource builder.</param>
    /// <param name="firestore">The Firestore emulator resource builder.</param>
    /// <returns>The project resource builder for chaining.</returns>
    public static IResourceBuilder<ProjectResource> WithReference(
        this IResourceBuilder<ProjectResource> project,
        IResourceBuilder<FirestoreEmulatorResource> firestore)
        => WithReference<ProjectResource>(project, firestore);

    /// <summary>
    /// Injects the Firestore emulator host and configured project IDs into an environment-capable consumer.
    /// </summary>
    /// <typeparam name="TResource">The consumer resource type.</typeparam>
    public static IResourceBuilder<TResource> WithReference<TResource>(
        this IResourceBuilder<TResource> project,
        IResourceBuilder<FirestoreEmulatorResource> firestore)
        where TResource : IResourceWithEnvironment
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(firestore);

        project.WithReference(source: firestore)
               .WithEnvironment(
                   FirestoreDefaults.EMULATOR_HOST_ENV_VAR,
                   firestore.Resource.ConnectionStringExpression);

        project.WithEnvironment(FirestoreDefaults.GCP_PROJECT_IDS_ENV_VAR, () => string.Join(
            FirestoreDefaults.CREATION_DELIMITER,
            firestore.Resource.FirestoreConfigs.Select(c => c.ProjectId)));

        return project;
    }

    /// <summary>
    /// Configures the HTTP endpoint of the Firestore emulator, without proxy, with HTTP health check.
    /// </summary>
    /// <param name="resource">The Firestore emulator resource builder.</param>
    /// <param name="port">The port to expose the emulator.</param>
    /// <returns>The resource builder for chaining.</returns>
    private static IResourceBuilder<FirestoreEmulatorResource> WithFirestoreEndpoint(
        this IResourceBuilder<FirestoreEmulatorResource> resource,
        int port)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(port, IPEndPoint.MinPort);

        return resource.WithHttpEndpoint(
                           port: port,
                           targetPort: FirestoreDefaults.EMULATOR_PORT,
                           name: FirestoreEmulatorResource.HTTP_ENDPOINT_NAME,
                           isProxied: true)
                       .WithHttpHealthCheck("/");
    }
}
