namespace MVFC.Aspire.Helpers.Vault;

/// <summary>HashiCorp Vault running in development mode.</summary>
public sealed class VaultResource(string name) : ContainerResource(name), IResourceWithConnectionString
{
    internal const string HTTP_ENDPOINT_NAME = "http";

    private ParameterResource? _rootTokenParameter;

    /// <summary>Vault API endpoint.</summary>
    public EndpointReference HttpEndpoint => new(this, HTTP_ENDPOINT_NAME);

    /// <summary>Vault address, without credentials.</summary>
    public ReferenceExpression ConnectionStringExpression => ReferenceExpression.Create($"{HttpEndpoint.Property(EndpointProperty.Url)}");

    internal ParameterResource RootTokenParameter => _rootTokenParameter ??= new($"{Name}-root-token", _ => RootToken, secret: true);

    internal string RootToken { get; } = Guid.NewGuid().ToString("N");

    internal Dictionary<string, object> Secrets { get; } = new(StringComparer.Ordinal);

    internal Dictionary<string, string> Policies { get; } = new(StringComparer.Ordinal);

    internal Dictionary<string, VaultAppRole> AppRoles { get; } = new(StringComparer.Ordinal);
}
