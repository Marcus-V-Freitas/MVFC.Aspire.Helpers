namespace MVFC.Aspire.Helpers.Vault;

/// <summary>AppRole whose identifiers are known before Vault starts.</summary>
internal sealed record VaultAppRole(string Name, IReadOnlyList<string> Policies)
{
    /// <summary>Role identifier injected into consumers.</summary>
    internal string RoleId { get; } = Guid.NewGuid().ToString();

    /// <summary>Secret identifier injected into consumers.</summary>
    internal string SecretId { get; } = Guid.NewGuid().ToString();
}
