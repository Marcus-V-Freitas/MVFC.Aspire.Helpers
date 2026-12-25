namespace MVFC.Aspire.Helpers.Tests.Unit.GcpPubSub;

public class PubSubFluentApiTests
{
    [Fact]
    public void WithProject_ShouldProduceSameConfigsAndEnvironmentAsWithPubSubConfigs()
    {
        // Arrange
        var legacyBuilder = DistributedApplication.CreateBuilder();
        var legacyApi = legacyBuilder.AddContainer("api", "nginx").WithHttpEndpoint(name: "http");
        var legacyMessage = new MessageConfig("test-topic", "test-subscription", "/api/pub-sub-exit")
        {
            PushEndpointReference = legacyApi.GetEndpoint("http"),
            DeadLetterTopic = "test-dead-letter-topic",
            MaxDeliveryAttempts = 5,
            AckDeadlineSeconds = 300,
        };
        var legacyPubSub = legacyBuilder.AddGcpPubSub("pubsub")
            .WithPubSubConfigs(
                new PubSubConfig("test-project", legacyMessage),
                new PubSubConfig("test-project-2", new MessageConfig("empty-topic")));
        legacyApi.WithReference(legacyPubSub);

        var fluentBuilder = DistributedApplication.CreateBuilder();
        var fluentApi = fluentBuilder.AddContainer("api", "nginx").WithHttpEndpoint(name: "http");

        // Act
        var fluentPubSub = fluentBuilder.AddGcpPubSub("pubsub")
            .WithProject("test-project", project => project
                .WithTopic("test-topic", topic => topic
                    .WithSubscription("test-subscription", subscription => subscription
                        .WithPushEndpoint(fluentApi.GetEndpoint("http"), "/api/pub-sub-exit")
                        .WithDeadLetter("test-dead-letter-topic", maxDeliveryAttempts: 5)
                        .WithAckDeadline(seconds: 300))))
            .WithProject("test-project-2", project => project
                .WithTopic("empty-topic"));
        fluentApi.WithReference(fluentPubSub);

        // Assert
        fluentPubSub.Resource.PubSubConfigs.Should().HaveCount(legacyPubSub.Resource.PubSubConfigs.Count);

        for (var i = 0; i < legacyPubSub.Resource.PubSubConfigs.Count; i++)
        {
            var expected = legacyPubSub.Resource.PubSubConfigs[i];
            var actual = fluentPubSub.Resource.PubSubConfigs[i];

            actual.ProjectId.Should().Be(expected.ProjectId);
            actual.MessageConfigs.Should().HaveCount(expected.MessageConfigs.Count);

            for (var j = 0; j < expected.MessageConfigs.Count; j++)
            {
                actual.MessageConfigs[j].TopicName.Should().Be(expected.MessageConfigs[j].TopicName);
                actual.MessageConfigs[j].SubscriptionName.Should().Be(expected.MessageConfigs[j].SubscriptionName);
                actual.MessageConfigs[j].PushEndpoint.Should().Be(expected.MessageConfigs[j].PushEndpoint);
                actual.MessageConfigs[j].DeadLetterTopic.Should().Be(expected.MessageConfigs[j].DeadLetterTopic);
                actual.MessageConfigs[j].MaxDeliveryAttempts.Should().Be(expected.MessageConfigs[j].MaxDeliveryAttempts);
                actual.MessageConfigs[j].AckDeadlineSeconds.Should().Be(expected.MessageConfigs[j].AckDeadlineSeconds);
                actual.MessageConfigs[j].PushEndpointReference?.EndpointName
                    .Should().Be(expected.MessageConfigs[j].PushEndpointReference?.EndpointName);
            }
        }
    }

    [Fact]
    public async Task WithProject_ShouldEmitSameEnvVarsAndProjectIdsOrder()
    {
        // Arrange
        var legacyBuilder = DistributedApplication.CreateBuilder();
        var legacyApi = legacyBuilder.AddContainer("api", "nginx");
        var legacyPubSub = legacyBuilder.AddGcpPubSub("pubsub")
            .WithPubSubConfigs(
                new PubSubConfig("project-a", new MessageConfig("topic-a", "sub-a")),
                new PubSubConfig("project-b", new MessageConfig("topic-b")));
        legacyApi.WithReference(legacyPubSub);

        var fluentBuilder = DistributedApplication.CreateBuilder();
        var fluentApi = fluentBuilder.AddContainer("api", "nginx");
        var fluentPubSub = fluentBuilder.AddGcpPubSub("pubsub")
            .WithProject("project-a", project => project
                .WithTopic("topic-a", topic => topic.WithSubscription("sub-a")))
            .WithProject("project-b", project => project
                .WithTopic("topic-b"));
        fluentApi.WithReference(fluentPubSub);

        // Act
        var legacyEnv = await GetEnvironmentAsync(legacyPubSub.Resource);
        var fluentEnv = await GetEnvironmentAsync(fluentPubSub.Resource);
        var legacyApiEnv = await GetEnvironmentAsync(legacyApi.Resource);
        var fluentApiEnv = await GetEnvironmentAsync(fluentApi.Resource);

        // Assert
        fluentEnv.Should().BeEquivalentTo(legacyEnv);
        fluentApiEnv["GCP_PROJECT_IDS"].Should().Be(legacyApiEnv["GCP_PROJECT_IDS"]);
    }

    [Fact]
    public void WithProject_WithOmittedCallbacks_ShouldCreateEmptyProjectAndTopicAndDefaultSubscription()
    {
        // Arrange
        var builder = DistributedApplication.CreateBuilder();

        // Act
        var pubSub = builder.AddGcpPubSub("pubsub")
            .WithProject("empty-project")
            .WithProject("topic-only", p => p.WithTopic("t1"))
            .WithProject("sub-only", p => p.WithTopic("t2", t => t.WithSubscription("s1")));

        // Assert
        pubSub.Resource.PubSubConfigs.Should().HaveCount(3);
        pubSub.Resource.PubSubConfigs[0].MessageConfigs.Should().BeEmpty();
        pubSub.Resource.PubSubConfigs[1].MessageConfigs.Should().ContainSingle(m => m.TopicName == "t1" && m.SubscriptionName == null);
        pubSub.Resource.PubSubConfigs[2].MessageConfigs.Should().ContainSingle(m =>
            m.TopicName == "t2" &&
            m.SubscriptionName == "s1" &&
            m.DeadLetterTopic == null &&
            m.MaxDeliveryAttempts == null &&
            m.AckDeadlineSeconds == null);
    }

    [Fact]
    public void WithProject_ShouldRejectNullAndBlankArguments()
    {
        // Arrange
        var builder = DistributedApplication.CreateBuilder();
        var api = builder.AddContainer("api", "nginx").WithHttpEndpoint(name: "http");
        var pubSub = builder.AddGcpPubSub("pubsub");

        // Act & Assert
        Action nullBuilder = () => PubSubEmulatorExtensions.WithProject(null!, "p");
        nullBuilder.Should().Throw<ArgumentNullException>();

        Action blankProject = () => pubSub.WithProject(" ");
        blankProject.Should().Throw<ArgumentException>();

        Action blankTopic = () => pubSub.WithProject("p", p => p.WithTopic(" "));
        blankTopic.Should().Throw<ArgumentException>();

        Action blankSub = () => pubSub.WithProject("p", p => p.WithTopic("t", t => t.WithSubscription(" ")));
        blankSub.Should().Throw<ArgumentException>();

        Action nullEndpoint = () => pubSub.WithProject("p", p => p.WithTopic("t", t => t.WithSubscription("s", s => s.WithPushEndpoint(null!, "/r"))));
        nullEndpoint.Should().Throw<ArgumentNullException>();

        Action blankRoute = () => pubSub.WithProject("p", p => p.WithTopic("t", t => t.WithSubscription("s", s => s.WithPushEndpoint(api.GetEndpoint("http"), " "))));
        blankRoute.Should().Throw<ArgumentException>();

        Action blankDlq = () => pubSub.WithProject("p", p => p.WithTopic("t", t => t.WithSubscription("s", s => s.WithDeadLetter(" "))));
        blankDlq.Should().Throw<ArgumentException>();
    }

    private static async Task<Dictionary<string, object>> GetEnvironmentAsync(IResourceWithEnvironment resource)
    {
        var env = new Dictionary<string, object>();
        if (resource.TryGetAnnotationsOfType<EnvironmentCallbackAnnotation>(out var annotations))
        {
            var context = new EnvironmentCallbackContext(new DistributedApplicationExecutionContext(DistributedApplicationOperation.Run), env);
            foreach (var annotation in annotations)
                await annotation.Callback(context);
        }

        return env;
    }
}
