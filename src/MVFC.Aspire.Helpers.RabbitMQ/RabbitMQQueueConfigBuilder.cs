namespace MVFC.Aspire.Helpers.RabbitMQ;

/// <summary>
/// Fluently configures a RabbitMQ queue, including bindings, durability, dead-lettering, and message TTL.
/// </summary>
public sealed class RabbitMQQueueConfigBuilder
{
    private readonly string _name;
    private readonly List<(string ExchangeName, string? RoutingKey)> _bindings = [];
    private bool _durable = true;
    private bool _autoDelete;
    private string? _deadLetterExchange;
    private int? _messageTtl;

    internal RabbitMQQueueConfigBuilder(string name)
    {
        _name = name;
    }

    /// <summary>
    /// Adds a binding from the specified exchange to this queue.
    /// Multiple calls register multiple bindings in declaration order.
    /// </summary>
    /// <param name="exchangeName">Source exchange name.</param>
    /// <param name="routingKey">Optional routing key. Defaults to the queue name when omitted.</param>
    public RabbitMQQueueConfigBuilder WithBinding(string exchangeName, string? routingKey = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(exchangeName);

        _bindings.Add((exchangeName, routingKey));
        return this;
    }

    /// <summary>
    /// Configures whether the queue survives broker restarts.
    /// </summary>
    public RabbitMQQueueConfigBuilder WithDurable(bool durable = true)
    {
        _durable = durable;
        return this;
    }

    /// <summary>
    /// Configures whether the queue is automatically deleted when unused.
    /// </summary>
    public RabbitMQQueueConfigBuilder WithAutoDelete(bool autoDelete = true)
    {
        _autoDelete = autoDelete;
        return this;
    }

    /// <summary>
    /// Configures the dead-letter exchange for rejected or expired messages.
    /// </summary>
    /// <param name="exchangeName">Dead-letter exchange name.</param>
    public RabbitMQQueueConfigBuilder WithDeadLetter(string exchangeName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(exchangeName);

        _deadLetterExchange = exchangeName;
        return this;
    }

    /// <summary>
    /// Sets the per-queue message time-to-live in milliseconds.
    /// </summary>
    /// <param name="milliseconds">Message TTL in milliseconds.</param>
    public RabbitMQQueueConfigBuilder WithMessageTtl(int milliseconds)
    {
        _messageTtl = milliseconds;
        return this;
    }

    internal (QueueConfig Queue, IReadOnlyList<RabbitMQBinding> ExtraBindings) Build()
    {
        var primary = _bindings.Count > 0 ? _bindings[0] : (ExchangeName: (string?)null, RoutingKey: (string?)null);

        var queue = new QueueConfig(
            Name: _name,
            ExchangeName: primary.ExchangeName,
            RoutingKey: primary.RoutingKey,
            Durable: _durable,
            AutoDelete: _autoDelete,
            DeadLetterExchange: _deadLetterExchange,
            MessageTTL: _messageTtl);

        List<RabbitMQBinding> extraBindings = [];
        for (var i = 1; i < _bindings.Count; i++)
        {
            var binding = _bindings[i];
            extraBindings.Add(new RabbitMQBinding(
                Source: binding.ExchangeName,
                Vhost: "/",
                Destination: _name,
                DestinationType: "queue",
                RoutingKey: binding.RoutingKey ?? _name,
                Arguments: []));
        }

        return (queue, extraBindings);
    }
}
