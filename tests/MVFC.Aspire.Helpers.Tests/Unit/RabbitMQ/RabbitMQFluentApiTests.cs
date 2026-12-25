namespace MVFC.Aspire.Helpers.Tests.Unit.RabbitMQ;

public class RabbitMQFluentApiTests
{
    [Fact]
    public void WithExchangeAndWithQueue_ShouldMatchLegacyDefinitions()
    {
        // Arrange
        var legacyBuilder = DistributedApplication.CreateBuilder();
        var legacyRabbit = legacyBuilder.AddRabbitMQ("rabbit")
            .WithCredentials("user", "pass")
            .WithExchanges(
                new ExchangeConfig("test-exchange", "topic"),
                new ExchangeConfig("dead-letter", "fanout", Durable: false, AutoDelete: true))
            .WithQueues(
                new QueueConfig(Name: "test-queue", ExchangeName: "test-exchange", RoutingKey: "test.*",
                    DeadLetterExchange: "dead-letter", MessageTTL: 100),
                new QueueConfig(Name: "dlq", ExchangeName: "dead-letter", Durable: false, AutoDelete: true),
                new QueueConfig(Name: "standalone"));

        var fluentBuilder = DistributedApplication.CreateBuilder();
        var fluentRabbit = fluentBuilder.AddRabbitMQ("rabbit")
            .WithCredentials("user", "pass")
            .WithExchange("test-exchange", "topic")
            .WithExchange("dead-letter", "fanout", durable: false, autoDelete: true)
            .WithQueue("test-queue", queue => queue
                .WithBinding("test-exchange", routingKey: "test.*")
                .WithDeadLetter("dead-letter")
                .WithMessageTtl(milliseconds: 100))
            .WithQueue("dlq", queue => queue
                .WithBinding("dead-letter")
                .WithDurable(false)
                .WithAutoDelete(true))
            .WithQueue("standalone");

        // Act
        var legacyDefs = RabbitMQDefinitionsBuilder.Build(legacyRabbit.Resource);
        var fluentDefs = RabbitMQDefinitionsBuilder.Build(fluentRabbit.Resource);

        // Assert
        fluentDefs.Exchanges.Should().BeEquivalentTo(legacyDefs.Exchanges, o => o.WithStrictOrdering());
        fluentDefs.Queues.Should().BeEquivalentTo(legacyDefs.Queues, o => o.WithStrictOrdering());
        fluentDefs.Bindings.Should().BeEquivalentTo(legacyDefs.Bindings, o => o.WithStrictOrdering());
    }

    [Fact]
    public void WithQueue_ShouldSupportMultipleBindingsInDeclarationOrder()
    {
        // Arrange
        var builder = DistributedApplication.CreateBuilder();
        var rabbit = builder.AddRabbitMQ("rabbit")
            .WithExchange("ex-1", "topic")
            .WithExchange("ex-2", "direct")
            .WithExchange("ex-3", "fanout")
            .WithQueue("multi-q", queue => queue
                .WithBinding("ex-1", routingKey: "orders.*")
                .WithBinding("ex-2")
                .WithBinding("ex-3", routingKey: "all"))
            .WithQueue("other-q", queue => queue.WithBinding("ex-1", routingKey: "other.*"));

        // Act
        var defs = RabbitMQDefinitionsBuilder.Build(rabbit.Resource);

        // Assert
        defs.Queues.Should().HaveCount(2);
        defs.Bindings.Should().HaveCount(4);

        defs.Bindings[0].Source.Should().Be("ex-1");
        defs.Bindings[0].Destination.Should().Be("multi-q");
        defs.Bindings[0].RoutingKey.Should().Be("orders.*");

        defs.Bindings[1].Source.Should().Be("ex-2");
        defs.Bindings[1].Destination.Should().Be("multi-q");
        defs.Bindings[1].RoutingKey.Should().Be("multi-q");

        defs.Bindings[2].Source.Should().Be("ex-3");
        defs.Bindings[2].Destination.Should().Be("multi-q");
        defs.Bindings[2].RoutingKey.Should().Be("all");

        defs.Bindings[3].Source.Should().Be("ex-1");
        defs.Bindings[3].Destination.Should().Be("other-q");
        defs.Bindings[3].RoutingKey.Should().Be("other.*");
    }

    [Fact]
    public void FluentMethods_ShouldRejectNullAndBlankArguments()
    {
        // Arrange
        var builder = DistributedApplication.CreateBuilder();
        var rabbit = builder.AddRabbitMQ("rabbit");

        // Act & Assert
        Action nullExBuilder = () => RabbitMQExtensions.WithExchange(null!, "ex");
        nullExBuilder.Should().Throw<ArgumentNullException>();

        Action blankExName = () => rabbit.WithExchange(" ");
        blankExName.Should().Throw<ArgumentException>();

        Action blankExType = () => rabbit.WithExchange("ex", " ");
        blankExType.Should().Throw<ArgumentException>();

        Action nullQBuilder = () => RabbitMQExtensions.WithQueue(null!, "q");
        nullQBuilder.Should().Throw<ArgumentNullException>();

        Action blankQName = () => rabbit.WithQueue(" ");
        blankQName.Should().Throw<ArgumentException>();

        Action blankBinding = () => rabbit.WithQueue("q", q => q.WithBinding(" "));
        blankBinding.Should().Throw<ArgumentException>();

        Action blankDlq = () => rabbit.WithQueue("q", q => q.WithDeadLetter(" "));
        blankDlq.Should().Throw<ArgumentException>();
    }
}
