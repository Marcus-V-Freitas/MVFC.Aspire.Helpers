namespace MVFC.Aspire.Helpers.Tests.Unit.Solace;

public class SolaceFluentApiTests
{
    [Fact]
    public void WithQueue_ShouldMatchWithQueues()
    {
        // Arrange
        var legacyBuilder = DistributedApplication.CreateBuilder();
        var legacySolace = legacyBuilder.AddSolace("solace")
            .WithQueues(
                new SolaceQueueConfig("orders-in", "orders/>", "returns/>"),
                new SolaceQueueConfig("empty-q"));

        var fluentBuilder = DistributedApplication.CreateBuilder();

        // Act
        var fluentSolace = fluentBuilder.AddSolace("solace")
            .WithQueue("orders-in", "orders/>", "returns/>")
            .WithQueue("empty-q");

        // Assert
        fluentSolace.Resource.Queues.Should().BeEquivalentTo(
            legacySolace.Resource.Queues,
            options => options.WithStrictOrdering());
    }

    [Fact]
    public void WithQueue_ShouldRejectNullAndBlankArguments()
    {
        // Arrange
        var builder = DistributedApplication.CreateBuilder();
        var solace = builder.AddSolace("solace");

        // Act & Assert
        Action nullBuilder = () => SolaceExtensions.WithQueue(null!, "q");
        nullBuilder.Should().Throw<ArgumentNullException>();

        Action blankName = () => solace.WithQueue(" ");
        blankName.Should().Throw<ArgumentException>();

        Action nullTopics = () => solace.WithQueue("q", null!);
        nullTopics.Should().Throw<ArgumentNullException>();
    }
}
