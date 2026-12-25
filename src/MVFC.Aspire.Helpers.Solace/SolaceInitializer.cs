namespace MVFC.Aspire.Helpers.Solace;

/// <summary>Creates queues and subscriptions through SEMP v2.</summary>
internal static class SolaceInitializer
{
    private const string QUEUES_PATH = "SEMP/v2/config/msgVpns/default/queues";

    /// <summary>Provisions all declarations, accepting objects that already exist.</summary>
    internal static async Task InitializeAsync(SolaceResource resource, HttpClient client, CancellationToken cancellationToken)
    {
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{SolaceResource.ADMIN_USER}:{resource.Password}"));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", credentials);

        foreach (var queue in resource.Queues)
        {
            await CreateAsync(client, QUEUES_PATH, new
            {
                queueName = queue.Name,
                accessType = "non-exclusive",
                permission = "consume",
                ingressEnabled = true,
                egressEnabled = true,
            }, cancellationToken).ConfigureAwait(false);

            foreach (var topic in queue.Topics)
            {
                await CreateAsync(client, $"{QUEUES_PATH}/{Uri.EscapeDataString(queue.Name)}/subscriptions",
                    new { subscriptionTopic = topic }, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    /// <summary>SEMP answers 400 for duplicates, so the body distinguishes them from real errors.</summary>
    private static async Task CreateAsync<T>(HttpClient client, string path, T body, CancellationToken cancellationToken)
    {
        using var response = await client.PostAsJsonAsync(new Uri(path, UriKind.Relative), body, cancellationToken).ConfigureAwait(false);

        if (response.IsSuccessStatusCode)
            return;

        var error = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        if (response.StatusCode != HttpStatusCode.BadRequest || !error.Contains("ALREADY_EXISTS", StringComparison.Ordinal))
            throw new HttpRequestException($"Solace rejected '{path}': {error}", inner: null, response.StatusCode);
    }
}
