namespace MVFC.Aspire.Helpers.Solace;

/// <summary>Durable queue and the topics it attracts.</summary>
/// <param name="Name">Queue name.</param>
/// <param name="Topics">Topic subscriptions; wildcards such as orders/&gt; are supported.</param>
internal sealed record SolaceQueueConfig(string Name, params IReadOnlyList<string> Topics);
