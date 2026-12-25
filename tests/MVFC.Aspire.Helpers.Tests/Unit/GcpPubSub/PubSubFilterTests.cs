namespace MVFC.Aspire.Helpers.Tests.Unit.GcpPubSub;

public class PubSubFilterTests
{
    [Fact]
    public void WithFilter_ShouldSetFilterOnMessageConfig()
    {
        // Arrange
        var builder = DistributedApplication.CreateBuilder();

        // Act
        var pubSub = builder.AddGcpPubSub("pubsub")
            .WithProject(projectId: "test-project", project => project
                .WithTopic(name: "events", topic => topic
                    .WithSubscription(name: "orders-sub", subscription => subscription
                        .WithFilter(filter: "attributes.type = \"order\""))));

        // Assert
        pubSub.Resource.PubSubConfigs.Single().MessageConfigs.Single().Filter
            .Should().Be("attributes.type = \"order\"");
    }

    [Fact]
    public void WithFilter_ShouldRejectNullOrWhiteSpace()
    {
        // Arrange
        var builder = DistributedApplication.CreateBuilder();
        var pubSub = builder.AddGcpPubSub("pubsub");

        // Act & Assert
        Action act = () => pubSub.WithProject(projectId: "p", project => project
            .WithTopic(name: "t", topic => topic
                .WithSubscription(name: "s", subscription => subscription.WithFilter(filter: " "))));
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Build_WhenFilterIsSet_ShouldEmitTopicOnlyWithoutSubscription()
    {
        // Arrange
        var config = new PubSubConfig(
            projectId: "test-project",
            messageConfig: new MessageConfig(TopicName: "events", SubscriptionName: "orders-sub")
            {
                Filter = "attributes.type = \"order\"",
            });

        // Act
        var result = PubSubProjectBuilder.Build(config);

        // Assert
        result.Should().Be("test-project,events");
    }

    [Fact]
    public void GetSubscriptions_WhenFiltersConflict_ShouldThrowInvalidOperationException()
    {
        // Arrange
        PubSubConfig[] configs =
        [
            new("p", new MessageConfig("events", "sub") { Filter = "attributes.type = \"a\"" }),
            new("p", new MessageConfig("events", "sub") { Filter = "attributes.type = \"b\"" }),
        ];

        // Act
        var act = () => PubSubConfigurationValidator.GetSubscriptions(configs);

        // Assert
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void GetSubscriptions_WhenFiltersAreEquivalent_ShouldCoalesce()
    {
        // Arrange
        PubSubConfig[] configs =
        [
            new("p", new MessageConfig("events", "sub") { Filter = "attributes.type = \"a\"" }),
            new("p", new MessageConfig("events", "sub") { Filter = "attributes.type = \"a\"" }),
        ];

        // Act
        var result = PubSubConfigurationValidator.GetSubscriptions(configs);

        // Assert
        result.Should().ContainSingle();
    }

    [Fact]
    public async Task ModifyPushEndpoint_WithFilter_ShouldCreateSubscriptionWithFilter()
    {
        // Arrange
        var client = Substitute.For<SubscriberServiceApiClient>();
        var message = new MessageConfig("events", "orders-sub", "/callback")
        {
            Filter = "attributes.type = \"order\"",
            AckDeadlineSeconds = 60,
        };
        Subscription? captured = null;
        client.CreateSubscriptionAsync(Arg.Do<Subscription>(s => captured = s), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new Subscription()));

        // Act
        await PubSubConfigurator.ModifyPushEndpoint(client, "p", message, "http://localhost:5000", CancellationToken.None);

        // Assert
        captured.Should().NotBeNull();
        captured!.Filter.Should().Be("attributes.type = \"order\"");
        captured.AckDeadlineSeconds.Should().Be(60);
        captured.PushConfig.PushEndpoint.Should().Be("http://localhost:5000/callback");
        await client.DidNotReceive().GetSubscriptionAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ModifyPushEndpoint_WithFilterWhenAlreadyExists_ShouldFallbackToUpdate()
    {
        // Arrange
        var client = Substitute.For<SubscriberServiceApiClient>();
        var message = new MessageConfig("events", "orders-sub", "/callback")
        {
            Filter = "attributes.type = \"order\"",
            AckDeadlineSeconds = 60,
        };
        client.CreateSubscriptionAsync(Arg.Any<Subscription>(), Arg.Any<CancellationToken>())
            .Returns<Task<Subscription>>(_ => throw new RpcException(new Status(StatusCode.AlreadyExists, "exists")));
        client.GetSubscriptionAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new Subscription { Name = "projects/p/subscriptions/orders-sub" }));
        client.UpdateSubscriptionAsync(Arg.Any<Subscription>(), Arg.Any<Google.Protobuf.WellKnownTypes.FieldMask>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new Subscription()));

        // Act
        await PubSubConfigurator.ModifyPushEndpoint(client, "p", message, "http://localhost:5000", CancellationToken.None);

        // Assert
        await client.Received(1).GetSubscriptionAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
        await client.Received(1).UpdateSubscriptionAsync(
            Arg.Any<Subscription>(),
            Arg.Any<Google.Protobuf.WellKnownTypes.FieldMask>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public void CreateSubscriberSettings_ShouldRetryWhileTopicOrSubscriptionIsMissing()
    {
        // Arrange
        var missing = new RpcException(new Status(StatusCode.NotFound, "missing"));
        var invalid = new RpcException(new Status(StatusCode.InvalidArgument, "invalid"));

        // Act
        var settings = PubSubConfigurator.CreateSubscriberSettings();
        CallSettings[] startupCalls = [settings.CreateSubscriptionSettings, settings.GetSubscriptionSettings];

        // Assert
        startupCalls.Should().OnlyContain(call => call.Retry.RetryFilter(missing) && !call.Retry.RetryFilter(invalid));
        settings.UpdateSubscriptionSettings.Retry.RetryFilter(missing).Should().BeFalse();
    }
}
