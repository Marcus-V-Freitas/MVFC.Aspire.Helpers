namespace MVFC.Aspire.Helpers.Tests.Integration;

[Collection("PubSub emulator environment")]
public sealed class PubSubConfiguratorEmulatorTests
{
    [Fact]
    public async Task ModifyPushEndpoint_WithEmulatorEnvironment_ShouldPersistSubscriptionUpdate()
    {
        // Arrange
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        deadline.CancelAfter(TimeSpan.FromMinutes(2));
        var builder = DistributedApplication.CreateBuilder(new DistributedApplicationOptions
        {
            AssemblyName = "MVFC.Aspire.Helpers.Playground.AppHost",
            DisableDashboard = true,
            AllowUnsecuredTransport = true,
        });
        var emulator = builder.AddGcpPubSub("pubsub-configuration", port: 0);
        await using var app = builder.Build();
        await app.StartAsync(deadline.Token);
        await app.ResourceNotifications.WaitForResourceHealthyAsync(emulator.Resource.Name, deadline.Token);

        var endpoint = await app.GetConnectionStringAsync(emulator.Resource.Name, deadline.Token);
        var publisher = await new PublisherServiceApiClientBuilder
        {
            Endpoint = endpoint,
            ChannelCredentials = ChannelCredentials.Insecure,
        }.BuildAsync(deadline.Token);
        var subscriber = await new SubscriberServiceApiClientBuilder
        {
            Endpoint = endpoint,
            ChannelCredentials = ChannelCredentials.Insecure,
        }.BuildAsync(deadline.Token);
        var topicName = TopicName.FromProjectTopic("coverage-project", "test-topic");
        var subscriptionName = SubscriptionName.FromProjectSubscription("coverage-project", "test-subscription");
        await publisher.CreateTopicAsync(topicName, deadline.Token);
        await subscriber.CreateSubscriptionAsync(subscriptionName, topicName, pushConfig: null, ackDeadlineSeconds: 10, deadline.Token);

        var previous = Environment.GetEnvironmentVariable(PubSubDefaults.EMULATOR_HOST_ENV_VAR);
        var message = new MessageConfig("test-topic", "test-subscription", "/callback") { AckDeadlineSeconds = 20 };

        try
        {
            Environment.SetEnvironmentVariable(PubSubDefaults.EMULATOR_HOST_ENV_VAR, endpoint);

            // Act
            await PubSubConfigurator.ModifyPushEndpoint("coverage-project", message, "http://localhost:1234", deadline.Token);
            var subscription = await subscriber.GetSubscriptionAsync(subscriptionName, deadline.Token);

            // Assert
            subscription.Name.Should().Be(subscriptionName.ToString());
            subscription.AckDeadlineSeconds.Should().Be(20);
            subscription.PushConfig.PushEndpoint.Should().Be("http://localhost:1234/callback");
        }
        finally
        {
            Environment.SetEnvironmentVariable(PubSubDefaults.EMULATOR_HOST_ENV_VAR, previous);
        }
    }

    [Fact]
    public async Task ModifyPushEndpoint_WithFilter_ShouldDeliverOnlyMatchingAttributes()
    {
        // Arrange
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        deadline.CancelAfter(TimeSpan.FromMinutes(2));
        var builder = DistributedApplication.CreateBuilder(new DistributedApplicationOptions
        {
            AssemblyName = "MVFC.Aspire.Helpers.Playground.AppHost",
            DisableDashboard = true,
            AllowUnsecuredTransport = true,
        });
        var emulator = builder.AddGcpPubSub("pubsub-filter", port: 0);
        await using var app = builder.Build();
        await app.StartAsync(deadline.Token);
        await app.ResourceNotifications.WaitForResourceHealthyAsync(emulator.Resource.Name, deadline.Token);

        var endpoint = await app.GetConnectionStringAsync(emulator.Resource.Name, deadline.Token);
        var publisher = await new PublisherServiceApiClientBuilder
        {
            Endpoint = endpoint,
            ChannelCredentials = ChannelCredentials.Insecure,
        }.BuildAsync(deadline.Token);
        var subscriber = await new SubscriberServiceApiClientBuilder
        {
            Endpoint = endpoint,
            ChannelCredentials = ChannelCredentials.Insecure,
        }.BuildAsync(deadline.Token);

        var topicName = TopicName.FromProjectTopic("filter-project", "events");
        var subscriptionName = SubscriptionName.FromProjectSubscription("filter-project", "orders-only");
        await publisher.CreateTopicAsync(topicName, deadline.Token);

        var message = new MessageConfig("events", "orders-only")
        {
            Filter = "attributes.type = \"order\"",
            AckDeadlineSeconds = 30,
        };

        // Act
        await PubSubConfigurator.ModifyPushEndpoint(subscriber, "filter-project", message, string.Empty, deadline.Token);

        var withoutAttributes = new PubsubMessage { Data = ByteString.CopyFromUtf8("no-attributes") };
        var nonMatching = new PubsubMessage { Data = ByteString.CopyFromUtf8("ignored") };
        nonMatching.Attributes["type"] = "invoice";
        var matching = new PubsubMessage { Data = ByteString.CopyFromUtf8("accepted") };
        matching.Attributes["type"] = "order";

        await publisher.PublishAsync(topicName, [withoutAttributes, nonMatching, matching], deadline.Token);
        var subscription = await subscriber.GetSubscriptionAsync(subscriptionName, deadline.Token);
        var pulled = await subscriber.PullAsync(subscriptionName, maxMessages: 10, deadline.Token);

        // Assert
        subscription.Filter.Should().Be("attributes.type = \"order\"");
        pulled.ReceivedMessages.Should().ContainSingle();
        pulled.ReceivedMessages[0].Message.Data.ToStringUtf8().Should().Be("accepted");
        pulled.ReceivedMessages[0].Message.Attributes["type"].Should().Be("order");

        await subscriber.AcknowledgeAsync(subscriptionName, [pulled.ReceivedMessages[0].AckId], deadline.Token);
    }

    [Fact]
    public async Task SharedTopic_ShouldCreateEverySubscriptionAndFollowingTopics()
    {
        // Arrange
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        deadline.CancelAfter(TimeSpan.FromMinutes(2));
        var builder = DistributedApplication.CreateBuilder(new DistributedApplicationOptions
        {
            AssemblyName = "MVFC.Aspire.Helpers.Playground.AppHost",
            DisableDashboard = true,
            AllowUnsecuredTransport = true,
        });
        var emulator = builder.AddGcpPubSub("pubsub-shared", port: 0)
            .WithProject(projectId: "first-project", project => project
                .WithTopic(name: "events", topic => topic
                    .WithSubscription(name: "orders", subscription => subscription.WithFilter(filter: "attributes.type = \"order\""))
                    .WithSubscription(name: "all")
                    .WithSubscription(name: "audit"))
                .WithTopic(name: "after-shared"))
            .WithProject(projectId: "second-project", project => project.WithTopic(name: "other-project"));
        await using var app = builder.Build();

        // Act
        await app.StartAsync(deadline.Token);
        await app.ResourceNotifications.WaitForResourceHealthyAsync(emulator.Resource.Name, deadline.Token);
        var publisher = await new PublisherServiceApiClientBuilder
        {
            Endpoint = await app.GetConnectionStringAsync(emulator.Resource.Name, deadline.Token),
            ChannelCredentials = ChannelCredentials.Insecure,
        }.BuildAsync(deadline.Token);

        // Assert
        await WaitForAsync(() => publisher.ListTopicSubscriptions(TopicName.FromProjectTopic("first-project", "events"))
            .Select(name => name.Split('/')[^1]), ["orders", "all", "audit"], deadline.Token);
        await WaitForAsync(() => publisher.ListTopics("projects/first-project").Select(topic => topic.TopicName.TopicId),
            ["events", "after-shared"], deadline.Token);
        await WaitForAsync(() => publisher.ListTopics("projects/second-project").Select(topic => topic.TopicName.TopicId),
            ["other-project"], deadline.Token);
    }

    /// <summary>
    /// Waits until the emulator image finishes creating the expected resources.
    /// </summary>
    private static async Task WaitForAsync(Func<IEnumerable<string>> read, string[] expected, CancellationToken cancellationToken)
    {
        string[] current = [];
        for (var attempt = 0; attempt < 60; attempt++)
        {
            try
            {
                current = [.. read()];
            }
            catch (RpcException ex) when (ex.StatusCode is StatusCode.NotFound or StatusCode.Unavailable)
            {
                current = [];
            }

            if (current.Order(StringComparer.Ordinal).SequenceEqual(expected.Order(StringComparer.Ordinal)))
                return;
            await Task.Delay(500, cancellationToken);
        }

        current.Should().BeEquivalentTo(expected);
    }
}
