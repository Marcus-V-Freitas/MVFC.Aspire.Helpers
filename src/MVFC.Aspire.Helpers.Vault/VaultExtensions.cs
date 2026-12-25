namespace MVFC.Aspire.Helpers.Vault;

/// <summary>Registers and configures HashiCorp Vault in an Aspire AppHost.</summary>
public static class VaultExtensions
{
    private const string IMAGE = "hashicorp/vault";
    private const string TAG = "2.2.3";
    private const int PORT = 8200;

    /// <summary>Adds an in-memory development server.</summary>
    public static IResourceBuilder<VaultResource> AddVault(
        this IDistributedApplicationBuilder builder, string name, int? port = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var resource = new VaultResource(name);
        builder.AddResource(resource.RootTokenParameter);

        return builder.AddResource(resource)
            .WithImage(IMAGE, TAG)
            .WithEnvironment("VAULT_DEV_ROOT_TOKEN_ID", resource.RootTokenParameter)
            .WithEnvironment("SKIP_SETCAP", "true")
            .WithHttpEndpoint(port: port, targetPort: PORT, name: VaultResource.HTTP_ENDPOINT_NAME)
            .WithHttpHealthCheck("/v1/sys/health", endpointName: VaultResource.HTTP_ENDPOINT_NAME)
            .OnResourceReady(async (vault, _, cancellationToken) =>
            {
                using var client = new HttpClient { BaseAddress = new Uri(vault.HttpEndpoint.Url) };
                await VaultInitializer.InitializeAsync(vault, client, cancellationToken).ConfigureAwait(false);
            });
    }

    /// <summary>Writes a KV v2 secret under the default secret/ mount.</summary>
    /// <param name="builder">Vault resource.</param>
    /// <param name="path">Path relative to the mount, such as orders/api.</param>
    /// <param name="data">Object serialized as the secret's key/value pairs.</param>
    public static IResourceBuilder<VaultResource> WithSecret(
        this IResourceBuilder<VaultResource> builder, string path, object data)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(data);
        builder.Resource.Secrets[path.Trim('/')] = data;

        return builder;
    }

    /// <summary>Creates an ACL policy from HCL text.</summary>
    public static IResourceBuilder<VaultResource> WithPolicy(
        this IResourceBuilder<VaultResource> builder, string name, string hcl)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(hcl);
        builder.Resource.Policies[name] = hcl;

        return builder;
    }

    /// <summary>Creates an AppRole bound to the given policies.</summary>
    public static IResourceBuilder<VaultResource> WithAppRole(
        this IResourceBuilder<VaultResource> builder, string name, params IReadOnlyList<string> policies)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(policies);
        builder.Resource.AppRoles[name] = new VaultAppRole(name, policies);

        return builder;
    }

    /// <summary>Injects the address and AppRole credentials, never the root token.</summary>
    /// <typeparam name="TResource">Consumer type.</typeparam>
    public static IResourceBuilder<TResource> WithVaultAppRole<TResource>(
        this IResourceBuilder<TResource> consumer, IResourceBuilder<VaultResource> vault, string appRole)
        where TResource : IResourceWithEnvironment
    {
        ArgumentNullException.ThrowIfNull(consumer);
        ArgumentNullException.ThrowIfNull(vault);

        if (!vault.Resource.AppRoles.TryGetValue(appRole, out var role))
            throw new ArgumentException($"AppRole '{appRole}' was not declared with WithAppRole.", nameof(appRole));

        return consumer
            .WithEnvironment("VAULT_ADDR", vault.Resource.ConnectionStringExpression)
            .WithEnvironment("VAULT_ROLE_ID", role.RoleId)
            .WithEnvironment("VAULT_SECRET_ID", role.SecretId);
    }

    /// <summary>Adds a connection string reference to the Vault resource in a project.</summary>
    public static IResourceBuilder<ProjectResource> WithReference(
        this IResourceBuilder<ProjectResource> project, IResourceBuilder<VaultResource> vault)
        => WithReference<ProjectResource>(project, vault);

    /// <summary>Adds a connection string reference to the Vault resource in an environment-capable consumer.</summary>
    /// <typeparam name="TResource">Consumer resource type.</typeparam>
    public static IResourceBuilder<TResource> WithReference<TResource>(
        this IResourceBuilder<TResource> project, IResourceBuilder<VaultResource> vault)
        where TResource : IResourceWithEnvironment
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(vault);

        return project.WithReference(source: vault);
    }
}
