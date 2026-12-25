namespace MVFC.Aspire.Helpers.Keycloak;

/// <summary>
/// Fluently configures a Keycloak OAuth/OpenID Connect client.
/// </summary>
public sealed class KeycloakClientBuilder
{
    private readonly string _clientId;
    private string? _clientSecret;
    private bool _publicClient;
    private bool _serviceAccountsEnabled;
    private bool _directAccessGrantsEnabled;
    private bool _addAudienceMapper = true;
    private List<string>? _redirectUris;
    private List<string>? _webOrigins;

    internal KeycloakClientBuilder(string clientId)
    {
        _clientId = clientId;
    }

    /// <summary>
    /// Sets the client secret for confidential clients.
    /// </summary>
    public KeycloakClientBuilder WithSecret(string secret)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(secret);

        _clientSecret = secret;
        return this;
    }

    /// <summary>
    /// Marks this client as a public client (without a secret).
    /// </summary>
    public KeycloakClientBuilder AsPublic()
    {
        _publicClient = true;
        return this;
    }

    /// <summary>
    /// Enables or disables service accounts (Client Credentials Grant).
    /// </summary>
    public KeycloakClientBuilder WithServiceAccounts(bool enabled = true)
    {
        _serviceAccountsEnabled = enabled;
        return this;
    }

    /// <summary>
    /// Enables or disables direct access grants (Resource Owner Password Credentials Grant).
    /// </summary>
    public KeycloakClientBuilder WithDirectAccessGrants(bool enabled = true)
    {
        _directAccessGrantsEnabled = enabled;
        return this;
    }

    /// <summary>
    /// Disables automatic audience mapper generation for tokens issued to this client.
    /// </summary>
    public KeycloakClientBuilder WithoutAudienceMapper()
    {
        _addAudienceMapper = false;
        return this;
    }

    /// <summary>
    /// Appends valid redirect URIs for this client.
    /// When never called, the serialized list remains omitted (<see langword="null"/>).
    /// </summary>
    public KeycloakClientBuilder WithRedirectUris(params string[] uris)
    {
        ArgumentNullException.ThrowIfNull(uris);

        if (uris.Length > 0)
        {
            _redirectUris ??= [];
            _redirectUris.AddRange(uris);
        }

        return this;
    }

    /// <summary>
    /// Appends valid CORS web origins for this client.
    /// When never called, the serialized list remains omitted (<see langword="null"/>).
    /// </summary>
    public KeycloakClientBuilder WithWebOrigins(params string[] origins)
    {
        ArgumentNullException.ThrowIfNull(origins);

        if (origins.Length > 0)
        {
            _webOrigins ??= [];
            _webOrigins.AddRange(origins);
        }

        return this;
    }

    internal KeycloakClientConfig Build() => new(
        ClientId: _clientId,
        ClientSecret: _clientSecret,
        PublicClient: _publicClient,
        ServiceAccountsEnabled: _serviceAccountsEnabled,
        DirectAccessGrantsEnabled: _directAccessGrantsEnabled,
        AddAudienceMapper: _addAudienceMapper,
        RedirectUris: _redirectUris,
        WebOrigins: _webOrigins);
}
