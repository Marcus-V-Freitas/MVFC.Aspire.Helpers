using System.Net.Http.Json;
using System.Text.Json;

namespace MVFC.Aspire.Helpers.Playground.Api.Endpoints;

public static class VaultEndpoints
{
    public static void MapVaultEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/vault", async (CancellationToken cancellationToken) =>
        {
            var address = Environment.GetEnvironmentVariable("VAULT_ADDR");
            var roleId = Environment.GetEnvironmentVariable("VAULT_ROLE_ID");
            var secretId = Environment.GetEnvironmentVariable("VAULT_SECRET_ID");

            if (string.IsNullOrWhiteSpace(address) || string.IsNullOrWhiteSpace(roleId) || string.IsNullOrWhiteSpace(secretId))
                return Results.Problem("Vault AppRole environment variables are not configured.", statusCode: StatusCodes.Status503ServiceUnavailable);

            using var client = new HttpClient { BaseAddress = new Uri(address.TrimEnd('/') + "/") };
            using var loginResponse = await client.PostAsJsonAsync(
                new Uri("v1/auth/approle/login", UriKind.Relative),
                new { role_id = roleId, secret_id = secretId },
                cancellationToken).ConfigureAwait(false);

            if (!loginResponse.IsSuccessStatusCode)
                return Results.Problem($"Vault AppRole login failed with status {(int)loginResponse.StatusCode}.", statusCode: StatusCodes.Status503ServiceUnavailable);

            return Results.Ok(new { Status = "Connected", Address = address });
        });

        app.MapGet("/vault/secrets/{*path}", async (string path, CancellationToken cancellationToken) =>
        {
            var address = Environment.GetEnvironmentVariable("VAULT_ADDR");
            var roleId = Environment.GetEnvironmentVariable("VAULT_ROLE_ID");
            var secretId = Environment.GetEnvironmentVariable("VAULT_SECRET_ID");

            if (string.IsNullOrWhiteSpace(address) || string.IsNullOrWhiteSpace(roleId) || string.IsNullOrWhiteSpace(secretId))
                return Results.Problem("Vault AppRole environment variables are not configured.", statusCode: StatusCodes.Status503ServiceUnavailable);

            using var client = new HttpClient { BaseAddress = new Uri(address.TrimEnd('/') + "/") };
            using var loginResponse = await client.PostAsJsonAsync(
                new Uri("v1/auth/approle/login", UriKind.Relative),
                new { role_id = roleId, secret_id = secretId },
                cancellationToken).ConfigureAwait(false);

            if (!loginResponse.IsSuccessStatusCode)
                return Results.Problem($"Vault AppRole login failed with status {(int)loginResponse.StatusCode}.", statusCode: StatusCodes.Status503ServiceUnavailable);

            var loginJson = await loginResponse.Content.ReadFromJsonAsync<JsonElement>(cancellationToken).ConfigureAwait(false);
            var clientToken = loginJson.GetProperty("auth").GetProperty("client_token").GetString();

            using var request = new HttpRequestMessage(HttpMethod.Get, new Uri($"v1/secret/data/{path.Trim('/')}", UriKind.Relative));
            request.Headers.Add("X-Vault-Token", clientToken);

            using var secretResponse = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (!secretResponse.IsSuccessStatusCode)
                return Results.StatusCode((int)secretResponse.StatusCode);

            var secretJson = await secretResponse.Content.ReadFromJsonAsync<JsonElement>(cancellationToken).ConfigureAwait(false);
            var data = secretJson.GetProperty("data").GetProperty("data").Clone();

            return Results.Ok(data);
        });
    }
}
