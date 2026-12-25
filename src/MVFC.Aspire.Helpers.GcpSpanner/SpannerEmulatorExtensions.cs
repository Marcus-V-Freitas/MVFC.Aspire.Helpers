namespace MVFC.Aspire.Helpers.GcpSpanner;

/// <summary>
/// Extension methods para registrar o Google Cloud Spanner emulator no Aspire.
/// </summary>
public static class SpannerEmulatorExtensions
{
    /// <summary>
    /// Adds the Google Cloud Spanner emulator to the distributed application.
    /// </summary>
    public static IResourceBuilder<SpannerEmulatorResource> AddGcpSpanner(
        this IDistributedApplicationBuilder builder,
        string name,
        int port = SpannerDefaults.GRPC_PORT)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfLessThan(port, IPEndPoint.MinPort);

        var resource = new SpannerEmulatorResource(name);

        return builder.AddResource(resource)
                      .WithDockerImage(
                          image: SpannerDefaults.EMULATOR_IMAGE,
                          tag: SpannerDefaults.EMULATOR_IMAGE_TAG)
                      .WithImageSHA256(SpannerDefaults.EMULATOR_IMAGE_SHA256)
                      .WithSpannerEndpoint(builder, port, name);
    }

    /// <summary>
    /// Adds a Spanner instance and database configuration to be provisioned in the emulator.
    /// Repeated calls accumulate databases in declaration order.
    /// </summary>
    /// <param name="builder">The resource builder for the Spanner emulator.</param>
    /// <param name="projectId">GCP project ID.</param>
    /// <param name="instanceId">Spanner instance ID.</param>
    /// <param name="databaseId">Spanner database ID.</param>
    /// <param name="ddlStatements">Optional DDL statements to execute after database creation.</param>
    public static IResourceBuilder<SpannerEmulatorResource> WithDatabase(
        this IResourceBuilder<SpannerEmulatorResource> builder,
        string projectId,
        string instanceId,
        string databaseId,
        params string[] ddlStatements)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(projectId);
        ArgumentException.ThrowIfNullOrWhiteSpace(instanceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseId);
        ArgumentNullException.ThrowIfNull(ddlStatements);

        return builder.WithSpannerConfigs(new SpannerConfig(projectId, instanceId, databaseId, ddlStatements));
    }

    /// <summary>
    /// Adiciona configurações de instância + database a serem provisionadas no emulador.
    /// </summary>
    internal static IResourceBuilder<SpannerEmulatorResource> WithSpannerConfigs(
        this IResourceBuilder<SpannerEmulatorResource> builder,
        params SpannerConfig[] configs)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(configs);

        builder.Resource.SpannerConfigs = [.. builder.Resource.SpannerConfigs, .. configs];
        RegisterSpannerConfigurator(builder);
        return builder;
    }

    /// <summary>
    /// Substitui a imagem Docker usada pelo recurso Spanner.
    /// </summary>
    /// <param name="builder">Builder do recurso Spanner.</param>
    /// <param name="image">Nome da imagem Docker.</param>
    /// <param name="tag">Tag da imagem Docker.</param>
    /// <returns>O próprio builder, para encadeamento fluente.</returns>
    public static IResourceBuilder<SpannerEmulatorResource> WithDockerImage(
        this IResourceBuilder<SpannerEmulatorResource> builder,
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
    /// Define o timeout máximo de espera pela inicialização do emulador.
    /// </summary>
    public static IResourceBuilder<SpannerEmulatorResource> WithWaitTimeout(
        this IResourceBuilder<SpannerEmulatorResource> builder,
        int seconds)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentOutOfRangeException.ThrowIfLessThan(seconds, 0);

        builder.Resource.WaitTimeoutSeconds = seconds;
        return builder;
    }

    /// <summary>
    /// Adiciona referência ao Spanner no projeto consumidor, injetando SPANNER_EMULATOR_HOST
    /// e registrando o provisionamento de instâncias/databases via OnResourceReady.
    /// </summary>
    public static IResourceBuilder<ProjectResource> WithReference(
        this IResourceBuilder<ProjectResource> project,
        IResourceBuilder<SpannerEmulatorResource> spanner)
        => WithReference<ProjectResource>(project, spanner);

    /// <summary>
    /// Injects the Spanner emulator host and registers resource provisioning for an environment-capable consumer.
    /// </summary>
    /// <typeparam name="TResource">The consumer resource type.</typeparam>
    public static IResourceBuilder<TResource> WithReference<TResource>(
        this IResourceBuilder<TResource> project,
        IResourceBuilder<SpannerEmulatorResource> spanner)
        where TResource : IResourceWithEnvironment
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(spanner);

        project.WithReference(source: spanner)
               .WithEnvironment(SpannerDefaults.EMULATOR_HOST_ENV_VAR, spanner.Resource.ConnectionStringExpression);

        RegisterSpannerConfigurator(spanner);

        return project;
    }

    /// <summary>
    /// Registra um health check TCP para o Spanner Emulator na porta gRPC dinâmica do endpoint.
    /// </summary>
    /// <param name="builder">Builder da aplicação distribuída.</param>
    /// <param name="endpoint">Referência do endpoint gRPC do emulador.</param>
    /// <param name="name">Nome do recurso Spanner.</param>
    /// <returns>Chave de identificação do health check registrado.</returns>
    private static string RegisterTcpHealthCheck(
        this IDistributedApplicationBuilder builder,
        EndpointReference endpoint,
        string name)
    {
        var healthCheckKey = $"spanner_{name}";

        builder.Services
                      .AddHealthChecks()
                      .Add(new HealthCheckRegistration(
                          name: healthCheckKey,
                          factory: _ => new SpannerGrpcHealthCheck(endpoint),
                          failureStatus: null,
                          tags: null));

        return healthCheckKey;
    }

    /// <summary>
    /// Adiciona o endpoint gRPC e health check ao recurso Spanner Emulator.
    /// </summary>
    /// <param name="resource">Builder do recurso Spanner Emulator.</param>
    /// <param name="builder">Builder da aplicação distribuída.</param>
    /// <param name="port">Porta gRPC a ser exposta.</param>
    /// <param name="name">Nome do recurso Spanner.</param>
    /// <returns>O próprio builder do recurso, para encadeamento fluente.</returns>
    private static IResourceBuilder<SpannerEmulatorResource> WithSpannerEndpoint(
        this IResourceBuilder<SpannerEmulatorResource> resource,
        IDistributedApplicationBuilder builder,
        int port,
        string name)
    {
        ArgumentNullException.ThrowIfNull(resource);
        ArgumentOutOfRangeException.ThrowIfLessThan(port, IPEndPoint.MinPort);

        var healthCheckKey = builder.RegisterTcpHealthCheck(resource.Resource.GrpcEndpoint, name);

        return resource.WithEndpoint(
                          port: port,
                          targetPort: SpannerDefaults.GRPC_PORT,
                          name: SpannerEmulatorResource.GRPC_ENDPOINT_NAME,
                          isProxied: true)
                      .WithHealthCheck(healthCheckKey);
    }

    /// <summary>
    /// Registra a configuração do Spanner Emulator para provisionamento de instâncias e databases
    /// quando o recurso estiver pronto, evitando duplicidade de configuração.
    /// </summary>
    /// <param name="spanner">Builder do recurso Spanner Emulator.</param>
    private static void RegisterSpannerConfigurator(
        IResourceBuilder<SpannerEmulatorResource> spanner)
    {
        if (spanner.Resource.TryGetAnnotationsOfType<SpannerConfiguredAnnotation>(out _))
            return;

        spanner.WithAnnotation(new SpannerConfiguredAnnotation());

        spanner.OnResourceReady((_, _, ct) => SpannerEmulatorInitializer.ConfigureAsync(spanner.Resource, ct));
    }
}
