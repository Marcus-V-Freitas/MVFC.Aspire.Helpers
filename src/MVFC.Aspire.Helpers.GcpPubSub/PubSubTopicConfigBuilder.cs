namespace MVFC.Aspire.Helpers.GcpPubSub;

/// <summary>
/// Fluently configures subscriptions for a Google Pub/Sub topic.
/// </summary>
public sealed class PubSubTopicConfigBuilder
{
    private readonly string _topicName;
    private readonly List<MessageConfig> _subscriptions = [];

    internal PubSubTopicConfigBuilder(string topicName)
    {
        _topicName = topicName;
    }

    /// <summary>
    /// Adds a subscription to the topic and optionally configures push delivery, dead lettering, and ack deadline.
    /// </summary>
    /// <param name="name">Pub/Sub subscription name.</param>
    /// <param name="configure">Optional callback to configure subscription options.</param>
    public PubSubTopicConfigBuilder WithSubscription(
        string name,
        Action<PubSubSubscriptionConfigBuilder>? configure = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var subscriptionBuilder = new PubSubSubscriptionConfigBuilder(_topicName, name);
        configure?.Invoke(subscriptionBuilder);
        _subscriptions.Add(subscriptionBuilder.Build());

        return this;
    }

    internal IReadOnlyList<MessageConfig> Build() =>
        _subscriptions.Count == 0
            ? [new MessageConfig(_topicName)]
            : _subscriptions;
}
