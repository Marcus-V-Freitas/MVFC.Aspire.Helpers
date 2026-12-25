namespace MVFC.Aspire.Helpers.GcpPubSub;

/// <summary>
/// Builds the Pub/Sub project identification string for the PUBSUBn_PROJECT
/// environment variables of the emulator.
/// </summary>
internal static class PubSubProjectBuilder
{
    /// <summary>
    /// Builds the string with projectId, topics, and subscriptions in the format expected by the emulator.
    /// Each topic appears once, because the emulator image stops creating resources when a topic is repeated.
    /// </summary>
    internal static string Build(PubSubConfig pubSubConfig)
    {
        ArgumentNullException.ThrowIfNull(pubSubConfig);

        var topics = pubSubConfig.MessageConfigs
            .SelectMany(GetDeclarations)
            .GroupBy(declaration => declaration.Topic, StringComparer.Ordinal)
            .Select(topic => string.Join(PubSubDefaults.SUBSCRIPTION_DELIMITER,
                topic.Select(declaration => declaration.Subscription).OfType<string>().Distinct(StringComparer.Ordinal).Prepend(topic.Key)));

        return string.Join(PubSubDefaults.CREATION_DELIMITER, topics.Prepend(pubSubConfig.ProjectId));
    }

    /// <summary>
    /// Lists the topics declared by a message. Filtered subscriptions are omitted because the helper creates them later.
    /// </summary>
    private static IEnumerable<(string Topic, string? Subscription)> GetDeclarations(MessageConfig messageConfig)
    {
        var createdByEmulator = !string.IsNullOrWhiteSpace(messageConfig.SubscriptionName) && string.IsNullOrWhiteSpace(messageConfig.Filter);
        yield return (messageConfig.TopicName, createdByEmulator ? messageConfig.SubscriptionName : null);

        if (!string.IsNullOrWhiteSpace(messageConfig.DeadLetterTopic))
            yield return (messageConfig.DeadLetterTopic, $"{messageConfig.DeadLetterTopic}-subscription");
    }
}
