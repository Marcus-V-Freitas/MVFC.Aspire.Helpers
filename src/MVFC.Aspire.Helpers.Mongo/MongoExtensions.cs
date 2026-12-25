namespace MVFC.Aspire.Helpers.Mongo;

/// <summary>
/// Provides extension methods to simplify the configuration and integration of a MongoDB service (with Replica Set)
/// in distributed applications using containers based on the official MongoDB image.
/// </summary>
public static class MongoExtensions
{
    /// <summary>
    /// Adds an opt-in writable-primary probe with a three-second deadline per check.
    /// Consumers must use WaitFor explicitly. Dump completion is not part of this check.
    /// </summary>
    public static IResourceBuilder<MongoReplicaSetResource> WithPrimaryHealthCheck(
        this IResourceBuilder<MongoReplicaSetResource> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var key = $"mongo_{builder.Resource.Name}_primary";
        if (builder.Resource.Annotations.OfType<HealthCheckAnnotation>().Any(annotation => annotation.Key == key))
            return builder;

        var check = new MongoMembersHealthCheck(builder.Resource);
        builder.ApplicationBuilder.Services.AddHealthChecks().Add(new HealthCheckRegistration(
            key, _ => check, failureStatus: null, tags: null, timeout: TimeSpan.FromSeconds(3)));

        return builder.WithHealthCheck(key);
    }

    /// <summary>
    /// Adds a MongoDB resource configured as a Replica Set to the distributed application.
    /// Use fluent methods such as WithDumps and WithDataVolume to customize.
    /// </summary>
    public static IResourceBuilder<MongoReplicaSetResource> AddMongoReplicaSet(
        this IDistributedApplicationBuilder builder,
        string name,
        int port = MongoDefaults.HOST_PORT)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(builder);

        var resource = new MongoReplicaSetResource(name);

        return builder.AddResource(resource)
                      .WithDockerImage(
                           image: MongoDefaults.DEFAULT_MONGO_IMAGE,
                           tag: MongoDefaults.DEFAULT_IMAGE_TAG)
                      .WithImageSHA256(MongoDefaults.DEFAULT_IMAGE_SHA256)
                      .WithReplicaSetArgs()
                      .WithMongoEndpoint(port)
                      .WithReplicaSetInitScript();
    }

    /// <summary>
    /// Sets the total number of Replica Set members, which run in the same container and can elect a new primary.
    /// Consecutive ports are used, starting at the port given to <see cref="AddMongoReplicaSet"/>.
    /// Host clients receive all members; containers and remapped ports connect directly to member 0, without failover.
    /// </summary>
    /// <remarks>
    /// Requires the official MongoDB image, version 5 or later. An existing data volume is adjusted to the new count.
    /// To stop using this method with a persistent volume, first run once with one member.
    /// </remarks>
    /// <param name="builder">MongoDB replica set resource builder.</param>
    /// <param name="members">Total members, including the primary: from 1 to 7. Prefer odd numbers.</param>
    /// <returns>The resource builder for chaining.</returns>
    public static IResourceBuilder<MongoReplicaSetResource> WithReplicaSetMembers(
        this IResourceBuilder<MongoReplicaSetResource> builder,
        int members)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentOutOfRangeException.ThrowIfLessThan(members, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(members, MongoDefaults.MAX_MEMBERS);

        var resource = builder.Resource;
        var firstEndpoint = resource.Annotations.OfType<EndpointAnnotation>()
            .Single(endpoint => endpoint.Name == MongoReplicaSetResource.MONGO_ENDPOINT_NAME);
        var hostPort = firstEndpoint.Port ?? 0;
        ArgumentOutOfRangeException.ThrowIfGreaterThan(members, IPEndPoint.MaxPort - hostPort + 1);

        // Advertised addresses work on both sides only when the container and host ports are equal.
        var containerPort = members == 1 || hostPort == 0 ? MongoDefaults.HOST_PORT : hostPort;
        firstEndpoint.TargetPort = containerPort;

        foreach (var endpoint in resource.Annotations.OfType<EndpointAnnotation>().Where(endpoint => endpoint != firstEndpoint).ToArray())
            resource.Annotations.Remove(endpoint);

        for (var index = 1; index < members; index++)
        {
            builder.WithEndpoint(
                port: hostPort == 0 ? 0 : hostPort + index,
                targetPort: containerPort + index,
                scheme: MongoReplicaSetResource.MONGO_ENDPOINT_NAME,
                name: MongoReplicaSetResource.GetMemberEndpointName(index),
                isProxied: true,
                isExternal: true);
        }

        builder.WithEnvironment(MongoDefaults.MEMBERS_ENV_VAR, members.ToString(CultureInfo.InvariantCulture))
               .WithEnvironment(MongoDefaults.BASE_PORT_ENV_VAR, containerPort.ToString(CultureInfo.InvariantCulture));

        resource.Members = members;
        if (resource.UsesMembersScript)
            return builder;

        resource.UsesMembersScript = true;
        return builder.WithEntrypoint("bash")
            .WithContainerFiles(MongoDefaults.MEMBERS_SCRIPTS_PATH,
            [
                CreateScript(MongoDefaults.MEMBERS_SCRIPT_FILENAME, ReplicaSetScriptProvider.GetMembersScript()),
                CreateScript(MongoDefaults.RECONCILE_SCRIPT_FILENAME, ReplicaSetScriptProvider.GetReconcileScript()),
            ]);
    }

    /// <summary>
    /// Replaces the Docker image used by the MongoDB resource.
    /// </summary>
    public static IResourceBuilder<MongoReplicaSetResource> WithDockerImage(
        this IResourceBuilder<MongoReplicaSetResource> builder,
        string image,
        string tag)
    {
        ArgumentNullException.ThrowIfNullOrEmpty(image);
        ArgumentNullException.ThrowIfNullOrEmpty(tag);
        ArgumentNullException.ThrowIfNull(builder);

        return builder.WithImage(image).WithImageTag(tag);
    }

    /// <summary>
    /// Appends a generated document dump to be executed when the first referencing project becomes ready.
    /// Repeated calls accumulate dumps in declaration order. Note that calling <see cref="WithDumps"/> afterwards replaces all previously declared dumps.
    /// </summary>
    /// <typeparam name="T">Document type to generate.</typeparam>
    /// <param name="builder">MongoDB replica set resource builder.</param>
    /// <param name="databaseName">Target database name.</param>
    /// <param name="collectionName">Target collection name.</param>
    /// <param name="quantity">Number of documents to generate.</param>
    /// <param name="faker">Bogus faker used to generate documents.</param>
    public static IResourceBuilder<MongoReplicaSetResource> WithDump<T>(
        this IResourceBuilder<MongoReplicaSetResource> builder,
        string databaseName,
        string collectionName,
        int quantity,
        Faker<T> faker) where T : class
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseName);
        ArgumentException.ThrowIfNullOrWhiteSpace(collectionName);
        ArgumentNullException.ThrowIfNull(faker);

        return AppendDump(builder, new MongoClassDump<T>(databaseName, collectionName, quantity, faker));
    }

    /// <summary>
    /// Appends an idempotent upsert dump to be executed when the first referencing project becomes ready.
    /// Repeated calls accumulate dumps in declaration order. Note that calling <see cref="WithDumps"/> afterwards replaces all previously declared dumps.
    /// </summary>
    /// <typeparam name="T">Document type whose serializer supplies a stable non-null <c>_id</c>.</typeparam>
    /// <param name="builder">MongoDB replica set resource builder.</param>
    /// <param name="databaseName">Target database name.</param>
    /// <param name="collectionName">Target collection name.</param>
    /// <param name="quantity">Number of documents to generate.</param>
    /// <param name="faker">Bogus faker used to generate documents with stable identities.</param>
    public static IResourceBuilder<MongoReplicaSetResource> WithUpsertDump<T>(
        this IResourceBuilder<MongoReplicaSetResource> builder,
        string databaseName,
        string collectionName,
        int quantity,
        Faker<T> faker) where T : class
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseName);
        ArgumentException.ThrowIfNullOrWhiteSpace(collectionName);
        ArgumentNullException.ThrowIfNull(faker);

        return AppendDump(builder, new MongoUpsertDump<T>(databaseName, collectionName, quantity, faker));
    }

    /// <summary>
    /// Configures data dumps to be executed when the first referencing project becomes ready.
    /// Can be called before or after WithReference.
    /// </summary>
    internal static IResourceBuilder<MongoReplicaSetResource> WithDumps(
        this IResourceBuilder<MongoReplicaSetResource> builder,
        params IReadOnlyCollection<IMongoClassDump> dumps)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(dumps);

        builder.Resource.Dumps = dumps;
        return builder;
    }

    private static IResourceBuilder<MongoReplicaSetResource> AppendDump(
        IResourceBuilder<MongoReplicaSetResource> builder,
        IMongoClassDump dump)
    {
        builder.Resource.Dumps = builder.Resource.Dumps is null
            ? [dump]
            : [.. builder.Resource.Dumps, dump];
        return builder;
    }

    /// <summary>
    /// Configures a Docker volume for MongoDB data persistence.
    /// </summary>
    public static IResourceBuilder<MongoReplicaSetResource> WithDataVolume(
        this IResourceBuilder<MongoReplicaSetResource> builder,
        string volumeName)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNullOrWhiteSpace(volumeName);

        return builder.WithVolume(volumeName, MongoDefaults.DATA_VOLUME_PATH);
    }

    /// <summary>
    /// Adds a reference to the MongoDB resource in the project, configuring an environment variable
    /// with the connection string, and automatic dump execution (if configured).
    /// </summary>
    public static IResourceBuilder<ProjectResource> WithReference(
        this IResourceBuilder<ProjectResource> project,
        IResourceBuilder<MongoReplicaSetResource> mongo)
        => WithReference<ProjectResource>(project, mongo);

    /// <summary>
    /// Injects MongoDB connection settings and registers shared dump execution for an environment-capable consumer.
    /// </summary>
    /// <typeparam name="TResource">The consumer resource type.</typeparam>
    public static IResourceBuilder<TResource> WithReference<TResource>(
        this IResourceBuilder<TResource> project,
        IResourceBuilder<MongoReplicaSetResource> mongo)
        where TResource : IResourceWithEnvironment
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(mongo);

        project.WithReference(source: mongo)
               .WithEnvironment(context => context.EnvironmentVariables[MongoDefaults.DEFAULT_CONNECTION_STRING_SECTION] = mongo.Resource.ConnectionStringExpression);

        RegisterDumpsExecutor(project, mongo);

        return project;
    }

    /// <summary>
    /// Waits for a writable primary and successful dump completion before starting this consumer.
    /// Adds a startup dependency; use WithReference separately to inject the connection string.
    /// Shared dumps run once per AppHost lifetime, even with multiple consumers.
    /// </summary>
    /// <param name="project">The consumer whose startup requires the configured data.</param>
    /// <param name="mongo">The MongoDB resource containing the dumps.</param>
    /// <returns>The consumer builder for chaining.</returns>
    public static IResourceBuilder<ProjectResource> WaitForDumps(
        this IResourceBuilder<ProjectResource> project,
        IResourceBuilder<MongoReplicaSetResource> mongo)
        => WaitForDumps<ProjectResource>(project, mongo);

    /// <summary>
    /// Waits for a writable primary and successful shared dumps before starting an environment-capable consumer.
    /// </summary>
    /// <typeparam name="TResource">The consumer resource type.</typeparam>
    public static IResourceBuilder<TResource> WaitForDumps<TResource>(
        this IResourceBuilder<TResource> project,
        IResourceBuilder<MongoReplicaSetResource> mongo)
        where TResource : IResourceWithEnvironment, IResourceWithWaitSupport
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(mongo);

        if (project.Resource.Annotations.OfType<MongoDumpsWaitAnnotation>().Any(annotation => ReferenceEquals(annotation.Resource, mongo.Resource)))
            return project;

        project.WithAnnotation(new MongoDumpsWaitAnnotation(mongo.Resource));
        project.WaitFor(mongo.WithPrimaryHealthCheck());
        var execution = RegisterDumpsExecutor(project, mongo);

        return project.OnBeforeResourceStarted(async (_, startEvent, ct) =>
        {
            var notifications = startEvent.Services.GetRequiredService<ResourceNotificationService>();
            var lifetime = startEvent.Services.GetRequiredService<IHostApplicationLifetime>();
            await execution.WaitAsync(mongo.Resource,
                notifications.WaitForResourceHealthyAsync(mongo.Resource.Name, ct),
                lifetime.ApplicationStopping, ct).ConfigureAwait(false);
        });
    }

    /// <summary>
    /// Registers the OnResourceReady callback responsible for executing MongoDB dumps after
    /// resource initialization, ensuring single execution via annotation.
    /// </summary>
    private static MongoDumpsExecutedAnnotation RegisterDumpsExecutor<TResource>(
        IResourceBuilder<TResource> project,
        IResourceBuilder<MongoReplicaSetResource> mongo)
        where TResource : IResourceWithEnvironment
    {
        var existing = mongo.Resource.Annotations.OfType<MongoDumpsExecutedAnnotation>().SingleOrDefault();
        if (existing is not null)
            return existing;

        var execution = new MongoDumpsExecutedAnnotation();
        mongo.WithAnnotation(execution);

        project.OnResourceReady((_, _, ct) => execution.ExecuteAsync(mongo.Resource, ct));

        return execution;
    }

    /// <summary>
    /// Adds the arguments required to enable the Replica Set or to run the member management script.
    /// </summary>
    private static IResourceBuilder<MongoReplicaSetResource> WithReplicaSetArgs(
        this IResourceBuilder<MongoReplicaSetResource> resource) =>
            resource.WithArgs(context =>
            {
                string[] args = resource.Resource.UsesMembersScript
                    ? [$"{MongoDefaults.MEMBERS_SCRIPTS_PATH}/{MongoDefaults.MEMBERS_SCRIPT_FILENAME}"]
                    : [MongoDefaults.REPL_SET_ARG, MongoDefaults.REPLICA_SET_NAME, MongoDefaults.BIND_IP_ALL_ARG];

                foreach (var arg in args)
                    context.Args.Add(arg);
            });

    /// <summary>
    /// Configures the MongoDB endpoint in the container.
    /// </summary>
    private static IResourceBuilder<MongoReplicaSetResource> WithMongoEndpoint(
        this IResourceBuilder<MongoReplicaSetResource> resource, int port)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(port, IPEndPoint.MinPort);

        return resource.WithEndpoint(
            port: port,
            targetPort: MongoDefaults.HOST_PORT,
            scheme: MongoReplicaSetResource.MONGO_ENDPOINT_NAME,
            name: MongoReplicaSetResource.MONGO_ENDPOINT_NAME,
            isProxied: true,
            isExternal: true);
    }

    /// <summary>
    /// Adds the Replica Set initialization script to the container.
    /// </summary>
    private static IResourceBuilder<MongoReplicaSetResource> WithReplicaSetInitScript(
        this IResourceBuilder<MongoReplicaSetResource> resource)
    {
        return resource.WithContainerFiles(MongoDefaults.INIT_SCRIPTS_PATH,
        [
            CreateScript(MongoDefaults.REPLICA_SET_INIT_SCRIPT_FILENAME, ReplicaSetScriptProvider.GetInitScript()),
        ]);
    }

    /// <summary>
    /// Creates a readable script file for the container.
    /// </summary>
    private static ContainerFile CreateScript(string name, string contents) => new()
    {
        Name = name,
        Contents = contents,
        Mode = UnixFileMode.UserRead | UnixFileMode.UserWrite |
               UnixFileMode.GroupRead | UnixFileMode.OtherRead,
    };
}
