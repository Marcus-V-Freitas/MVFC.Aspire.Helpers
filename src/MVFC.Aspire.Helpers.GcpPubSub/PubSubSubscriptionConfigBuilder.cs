namespace MVFC.Aspire.Helpers.GcpPubSub;

/// <summary>
/// Fluently configures options for a Google Pub/Sub subscription.
/// </summary>
public sealed class PubSubSubscriptionConfigBuilder
{
    private readonly string _topicName;
    private readonly string _subscriptionName;
    private EndpointReference? _pushEndpointReference;
    private string? _pushEndpoint;
    private string? _deadLetterTopic;
    private int? _maxDeliveryAttempts;
    private int? _ackDeadlineSeconds;
    private string? _filter;

    internal PubSubSubscriptionConfigBuilder(string topicName, string subscriptionName)
    {
        _topicName = topicName;
        _subscriptionName = subscriptionName;
    }

    /// <summary>
    /// Configures push delivery for this subscription using the given endpoint reference and HTTP route.
    /// </summary>
    /// <param name="endpoint">Consumer endpoint reference used for push delivery.</param>
    /// <param name="route">HTTP route combined with <paramref name="endpoint"/>.</param>
    public PubSubSubscriptionConfigBuilder WithPushEndpoint(EndpointReference endpoint, string route)
    {
        ArgumentNullException.ThrowIfNull(endpoint);
        ArgumentException.ThrowIfNullOrWhiteSpace(route);

        _pushEndpointReference = endpoint;
        _pushEndpoint = route;
        return this;
    }

    /// <summary>
    /// Configures dead-letter forwarding for unprocessed messages on this subscription.
    /// </summary>
    /// <param name="topicName">Dead-letter topic name.</param>
    /// <param name="maxDeliveryAttempts">
    /// Optional maximum delivery attempts before forwarding. When omitted, the default of 5 is used.
    /// </param>
    public PubSubSubscriptionConfigBuilder WithDeadLetter(string topicName, int? maxDeliveryAttempts = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(topicName);

        _deadLetterTopic = topicName;
        _maxDeliveryAttempts = maxDeliveryAttempts;
        return this;
    }

    /// <summary>
    /// Sets the acknowledgment deadline for this subscription in seconds.
    /// </summary>
    /// <param name="seconds">Acknowledgment deadline in seconds (validated by the emulator configurator).</param>
    public PubSubSubscriptionConfigBuilder WithAckDeadline(int seconds)
    {
        _ackDeadlineSeconds = seconds;
        return this;
    }

    /// <summary>
    /// Sets a Pub/Sub filter expression evaluated against message attributes for this subscription.
    /// </summary>
    /// <param name="filter">Filter expression (for example, <c>attributes.type = "order"</c>).</param>
    public PubSubSubscriptionConfigBuilder WithFilter(string filter)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filter);

        _filter = filter;
        return this;
    }

    internal MessageConfig Build() => new(_topicName, _subscriptionName, _pushEndpoint)
    {
        PushEndpointReference = _pushEndpointReference,
        DeadLetterTopic = _deadLetterTopic,
        MaxDeliveryAttempts = _maxDeliveryAttempts,
        AckDeadlineSeconds = _ackDeadlineSeconds,
        Filter = _filter
    };
}
