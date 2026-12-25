namespace MVFC.Aspire.Helpers.Vault;

/// <summary>Applies policies, roles and secrets through the Vault HTTP API.</summary>
internal static class VaultInitializer
{
    /// <summary>Runs every step in dependency order. Safe to repeat against the same server.</summary>
    internal static async Task InitializeAsync(VaultResource resource, HttpClient client, CancellationToken cancellationToken)
    {
        client.DefaultRequestHeaders.Add("X-Vault-Token", resource.RootToken);

        foreach (var (name, policy) in resource.Policies)
            await PostAsync(client, $"v1/sys/policies/acl/{name}", new { policy }, cancellationToken).ConfigureAwait(false);

        if (resource.AppRoles.Count > 0)
            await EnableAppRoleAsync(client, cancellationToken).ConfigureAwait(false);

        foreach (var role in resource.AppRoles.Values)
        {
            var path = $"v1/auth/approle/role/{role.Name}";
            await PostAsync(client, path, new { token_policies = role.Policies, bind_secret_id = true }, cancellationToken).ConfigureAwait(false);
            await PostAsync(client, $"{path}/role-id", new { role_id = role.RoleId }, cancellationToken).ConfigureAwait(false);
            await PostAsync(client, $"{path}/custom-secret-id", new { secret_id = role.SecretId }, cancellationToken).ConfigureAwait(false);
        }

        foreach (var (path, data) in resource.Secrets)
            await PostAsync(client, $"v1/secret/data/{path}", new { data }, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Mounts AppRole only when absent, because Vault rejects a repeated mount.</summary>
    private static async Task EnableAppRoleAsync(HttpClient client, CancellationToken cancellationToken)
    {
        var mounts = await client.GetFromJsonAsync<JsonElement>("v1/sys/auth", cancellationToken).ConfigureAwait(false);

        if (!mounts.TryGetProperty("approle/", out _))
            await PostAsync(client, "v1/sys/auth/approle", new { type = "approle" }, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Posts JSON preserving secret key casing; errors never include the payload.</summary>
    private static async Task PostAsync<T>(HttpClient client, string path, T body, CancellationToken cancellationToken)
    {
        using var response = await client.PostAsJsonAsync(new Uri(path, UriKind.Relative), body, JsonSerializerOptions.Default, cancellationToken).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"Vault rejected '{path}' with status {(int)response.StatusCode}.", inner: null, response.StatusCode);
    }
}
