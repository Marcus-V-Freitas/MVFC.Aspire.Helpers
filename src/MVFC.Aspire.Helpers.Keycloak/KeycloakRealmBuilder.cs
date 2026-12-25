namespace MVFC.Aspire.Helpers.Keycloak;

/// <summary>
/// Fluently configures a Keycloak realm seed, including roles, clients, groups, and users.
/// </summary>
public sealed class KeycloakRealmBuilder
{
    private readonly string _realmName;
    private bool _enabled = true;
    private readonly List<KeycloakRoleConfig> _roles = [];
    private readonly List<KeycloakClientConfig> _clients = [];
    private readonly List<KeycloakGroupConfig> _groups = [];
    private readonly List<KeycloakUserConfig> _users = [];

    internal KeycloakRealmBuilder(string realmName)
    {
        _realmName = realmName;
    }

    /// <summary>
    /// Sets whether the realm is enabled upon import.
    /// </summary>
    public KeycloakRealmBuilder WithEnabled(bool enabled = true)
    {
        _enabled = enabled;
        return this;
    }

    /// <summary>
    /// Adds a realm role definition.
    /// </summary>
    /// <param name="name">Role name.</param>
    /// <param name="description">Optional role description.</param>
    public KeycloakRealmBuilder WithRole(string name, string? description = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        _roles.Add(new KeycloakRoleConfig(name, description));
        return this;
    }

    /// <summary>
    /// Adds an OAuth/OpenID Connect client to the realm.
    /// </summary>
    /// <param name="clientId">Unique client identifier.</param>
    /// <param name="configure">Optional callback to configure client options.</param>
    public KeycloakRealmBuilder WithClient(
        string clientId,
        Action<KeycloakClientBuilder>? configure = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(clientId);

        var clientBuilder = new KeycloakClientBuilder(clientId);
        configure?.Invoke(clientBuilder);
        _clients.Add(clientBuilder.Build());
        return this;
    }

    /// <summary>
    /// Adds a group to the realm with optional assigned realm roles.
    /// When no roles are specified, the serialized role list remains omitted (<see langword="null"/>).
    /// </summary>
    /// <param name="name">Group name.</param>
    /// <param name="realmRoles">Optional realm role names assigned to the group.</param>
    public KeycloakRealmBuilder WithGroup(string name, params string[] realmRoles)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(realmRoles);

        _groups.Add(new KeycloakGroupConfig(name, realmRoles.Length == 0 ? null : realmRoles));
        return this;
    }

    /// <summary>
    /// Adds a user to the realm.
    /// </summary>
    /// <param name="username">Internal username.</param>
    /// <param name="email">User email address.</param>
    /// <param name="configure">Optional callback to configure user details, password, and roles.</param>
    public KeycloakRealmBuilder WithUser(
        string username,
        string email,
        Action<KeycloakUserBuilder>? configure = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(username);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        var userBuilder = new KeycloakUserBuilder(username, email);
        configure?.Invoke(userBuilder);
        _users.Add(userBuilder.Build());
        return this;
    }

    internal IKeycloakRealmSeed Build() => new FluentRealmSeed(
        _realmName,
        _enabled,
        _roles,
        _clients,
        _groups,
        _users);

    private sealed class FluentRealmSeed(
        string realmName,
        bool enabled,
        IReadOnlyList<KeycloakRoleConfig> roles,
        IReadOnlyList<KeycloakClientConfig> clients,
        IReadOnlyList<KeycloakGroupConfig> groups,
        IReadOnlyList<KeycloakUserConfig> users) : IKeycloakRealmSeed
    {
        public string RealmName => realmName;
        public bool Enabled => enabled;
        public IReadOnlyList<KeycloakRoleConfig> Roles => roles;
        public IReadOnlyList<KeycloakClientConfig> Clients => clients;
        public IReadOnlyList<KeycloakGroupConfig> Groups => groups;
        public IReadOnlyList<KeycloakUserConfig> Users => users;
    }
}
