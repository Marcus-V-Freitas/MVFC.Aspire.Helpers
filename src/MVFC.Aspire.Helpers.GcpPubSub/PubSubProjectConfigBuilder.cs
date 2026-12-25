namespace MVFC.Aspire.Helpers.GcpPubSub;

/// <summary>
/// Fluently configures topics and subscriptions for a Google Pub/Sub project.
/// </summary>
public sealed class PubSubProjectConfigBuilder
{
    private readonly string _projectId;
    private readonly List<MessageConfig> _messages = [];

    internal PubSubProjectConfigBuilder(string projectId)
    {
        _projectId = projectId;
    }

    /// <summary>
    /// Adds a topic to the project and optionally configures its subscriptions.
    /// </summary>
    /// <param name="name">Pub/Sub topic name.</param>
    /// <param name="configure">Optional callback to declare subscriptions for this topic.</param>
    public PubSubProjectConfigBuilder WithTopic(
        string name,
        Action<PubSubTopicConfigBuilder>? configure = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var topicBuilder = new PubSubTopicConfigBuilder(name);
        configure?.Invoke(topicBuilder);
        _messages.AddRange(topicBuilder.Build());

        return this;
    }

    internal PubSubConfig Build() => new(_projectId, messageConfigs: _messages);
}
