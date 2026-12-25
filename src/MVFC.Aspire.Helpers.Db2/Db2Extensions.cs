namespace MVFC.Aspire.Helpers.Db2;

/// <summary>Registers and configures IBM Db2 in an Aspire AppHost.</summary>
public static class Db2Extensions
{
    private const string REGISTRY = "icr.io";
    private const string IMAGE = "db2_community/db2";
    private const string TAG = "12.1.6.0";
    private const int PORT = 50000;

    /// <summary>Adds a privileged Db2 container. Startup fails until AcceptLicense is called.</summary>
    public static IResourceBuilder<Db2Resource> AddDb2(
        this IDistributedApplicationBuilder builder, string name, string database, int? port = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(database);

        if (database.Length > 8)
            throw new ArgumentException("Db2 database names have at most 8 characters.", nameof(database));

        var resource = new Db2Resource(name, database);
        builder.AddResource(resource.PasswordParameter);

        var healthKey = $"db2_{name}";
        Db2SetupHealthCheck? check = null;
        builder.Services.AddHealthChecks().Add(new HealthCheckRegistration(healthKey,
            services => check ??= new Db2SetupHealthCheck(services.GetRequiredService<ResourceLoggerService>(), resource),
            failureStatus: null, tags: null));

        builder.Eventing.Subscribe<BeforeStartEvent>((_, _) => resource.LicenseAccepted
            ? Task.CompletedTask
            : throw new InvalidOperationException($"Db2 resource '{name}' requires AcceptLicense(). Read the IBM terms first."));

        return builder.AddResource(resource)
            .WithImage(IMAGE, TAG)
            .WithImageRegistry(REGISTRY)
            .WithContainerRuntimeArgs("--privileged")
            .WithEnvironment("DBNAME", database)
            .WithEnvironment("DB2INSTANCE", Db2Resource.INSTANCE_USER)
            .WithEnvironment("DB2INST1_PASSWORD", resource.PasswordParameter)
            .WithEndpoint(port: port, targetPort: PORT, name: Db2Resource.TCP_ENDPOINT_NAME)
            .WithHealthCheck(healthKey);
    }

    /// <summary>Records that the AppHost author accepts the Db2 Community Edition terms.</summary>
    public static IResourceBuilder<Db2Resource> AcceptLicense(this IResourceBuilder<Db2Resource> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Resource.LicenseAccepted = true;

        return builder.WithEnvironment("LICENSE", "accept");
    }

    /// <summary>Configures the password for the Db2 <c>db2inst1</c> instance user.</summary>
    public static IResourceBuilder<Db2Resource> WithCredentials(
        this IResourceBuilder<Db2Resource> builder, string password)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);
        builder.Resource.Password = password;

        return builder;
    }

    /// <summary>Persists databases, avoiding instance setup on later runs.</summary>
    public static IResourceBuilder<Db2Resource> WithDataVolume(
        this IResourceBuilder<Db2Resource> builder, string volumeName)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(volumeName);

        return builder.WithVolume(volumeName, "/database");
    }

    /// <summary>Adds a connection string reference to the Db2 resource in a project.</summary>
    public static IResourceBuilder<ProjectResource> WithReference(
        this IResourceBuilder<ProjectResource> project, IResourceBuilder<Db2Resource> db2)
        => WithReference<ProjectResource>(project, db2);

    /// <summary>Adds a connection string reference to the Db2 resource in an environment-capable consumer.</summary>
    /// <typeparam name="TResource">Consumer resource type.</typeparam>
    public static IResourceBuilder<TResource> WithReference<TResource>(
        this IResourceBuilder<TResource> project, IResourceBuilder<Db2Resource> db2)
        where TResource : IResourceWithEnvironment
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(db2);

        return project.WithReference(source: db2);
    }
}
