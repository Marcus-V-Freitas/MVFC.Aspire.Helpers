namespace MVFC.Aspire.Helpers.Keycloak;

/// <summary>
/// Fluently configures a Keycloak user.
/// </summary>
public sealed class KeycloakUserBuilder
{
    private readonly string _username;
    private readonly string _email;
    private string? _temporaryPassword;
    private List<string>? _realmRoles;
    private bool _enabled = true;
    private string? _firstName;
    private string? _lastName;

    internal KeycloakUserBuilder(string username, string email)
    {
        _username = username;
        _email = email;
    }

    /// <summary>
    /// Sets the user's first and last name.
    /// </summary>
    public KeycloakUserBuilder WithName(string? firstName, string? lastName)
    {
        _firstName = firstName;
        _lastName = lastName;
        return this;
    }

    /// <summary>
    /// Sets a temporary password for the user.
    /// </summary>
    public KeycloakUserBuilder WithTemporaryPassword(string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        _temporaryPassword = password;
        return this;
    }

    /// <summary>
    /// Appends realm roles assigned to the user.
    /// When never called, the serialized list remains omitted (<see langword="null"/>).
    /// </summary>
    public KeycloakUserBuilder WithRealmRoles(params string[] roles)
    {
        ArgumentNullException.ThrowIfNull(roles);

        if (roles.Length > 0)
        {
            _realmRoles ??= [];
            _realmRoles.AddRange(roles);
        }

        return this;
    }

    /// <summary>
    /// Sets whether the user account is enabled.
    /// </summary>
    public KeycloakUserBuilder WithEnabled(bool enabled = true)
    {
        _enabled = enabled;
        return this;
    }

    internal KeycloakUserConfig Build() => new(
        Username: _username,
        Email: _email,
        TemporaryPassword: _temporaryPassword,
        RealmRoles: _realmRoles,
        Enabled: _enabled,
        FirstName: _firstName,
        LastName: _lastName);
}
