namespace MVFC.Aspire.Helpers.Tests.Integration.Fixture;

internal sealed class ProjectAppHost() : DistributedApplicationFactory(typeof(MVFC_Aspire_Helpers_Playground_AppHost))
{
    /// <summary>
    /// Application captured before startup readiness is awaited.
    /// </summary>
    private DistributedApplication _application = default!;

    /// <summary>
    /// Captures the application so functional tests can wait for real HTTP readiness.
    /// </summary>
    protected override void OnBuilt(DistributedApplication application) => _application = application;

    /// <summary>
    /// Simulates a crash of one MongoDB member.
    /// </summary>
    internal Task KillMongoMemberAsync(string address, CancellationToken cancellationToken) =>
        MongoContainer.KillMemberAsync(_application, "mongo", address, cancellationToken);

    /// <summary>
    /// Waits for the resource checks under the caller's startup budget.
    /// </summary>
    internal Task WaitForHealthyAsync(string resourceName, CancellationToken cancellationToken) =>
        _application.ResourceNotifications.WaitForResourceHealthyAsync(resourceName, cancellationToken);

    protected override void OnBuilderCreating(DistributedApplicationOptions applicationOptions, HostApplicationBuilderSettings hostOptions)
    {
        applicationOptions.AllowUnsecuredTransport = true;
        hostOptions.Args = ["--testmode=true"];
    }

    protected override void OnBuilderCreated(DistributedApplicationBuilder builder)
    {
        // Aspire's test clients use the default name; health probes use dedicated names.
        FunctionalHttpResilience.AddClient(builder.Services);

        // MongoDB advertises its ports to clients, so OnBuilding chooses free ports for it and random ports for the others.
        builder.Configuration["DcpPublisher:RandomizePorts"] = "false";
    }

    /// <summary>
    /// Moves MongoDB to free consecutive ports and lets every other resource receive random ones.
    /// </summary>
    protected override void OnBuilding(DistributedApplicationBuilder applicationBuilder)
    {
        var endpoints = applicationBuilder.Resources
            .Where(resource => resource is not MongoReplicaSetResource)
            .SelectMany(resource => resource.Annotations.OfType<EndpointAnnotation>())
            .Where(endpoint => endpoint.IsProxied);

        foreach (var endpoint in endpoints)
            endpoint.Port = null;

        var mongo = applicationBuilder.CreateResourceBuilder(applicationBuilder.Resources.OfType<MongoReplicaSetResource>().Single());
        mongo.WithEndpoint(MongoReplicaSetResource.MONGO_ENDPOINT_NAME, endpoint => endpoint.Port = MongoContainer.FindFreePorts(mongo.Resource.Members))
            .WithReplicaSetMembers(mongo.Resource.Members);
    }
}
