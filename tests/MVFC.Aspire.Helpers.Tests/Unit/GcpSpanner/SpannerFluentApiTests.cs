namespace MVFC.Aspire.Helpers.Tests.Unit.GcpSpanner;

public class SpannerFluentApiTests
{
    [Fact]
    public void WithDatabase_ShouldMatchWithSpannerConfigs()
    {
        // Arrange
        var ddl = "CREATE TABLE Users (UserId STRING(36) NOT NULL) PRIMARY KEY (UserId)";

        var legacyBuilder = DistributedApplication.CreateBuilder();
        var legacySpanner = legacyBuilder.AddGcpSpanner("spanner")
            .WithSpannerConfigs(
                new SpannerConfig("p1", "i1", "d1", [ddl]),
                new SpannerConfig("p2", "i2", "d2"));

        var fluentBuilder = DistributedApplication.CreateBuilder();

        // Act
        var fluentSpanner = fluentBuilder.AddGcpSpanner("spanner")
            .WithDatabase("p1", "i1", "d1", ddl)
            .WithDatabase("p2", "i2", "d2");

        // Assert
        fluentSpanner.Resource.SpannerConfigs.Should().BeEquivalentTo(
            legacySpanner.Resource.SpannerConfigs,
            options => options.WithStrictOrdering());
    }

    [Fact]
    public void WithDatabase_ShouldRejectNullAndBlankArguments()
    {
        // Arrange
        var builder = DistributedApplication.CreateBuilder();
        var spanner = builder.AddGcpSpanner("spanner");

        // Act & Assert
        Action nullBuilder = () => SpannerEmulatorExtensions.WithDatabase(null!, "p", "i", "d");
        nullBuilder.Should().Throw<ArgumentNullException>();

        Action blankProject = () => spanner.WithDatabase(" ", "i", "d");
        blankProject.Should().Throw<ArgumentException>();

        Action blankInstance = () => spanner.WithDatabase("p", " ", "d");
        blankInstance.Should().Throw<ArgumentException>();

        Action blankDb = () => spanner.WithDatabase("p", "i", " ");
        blankDb.Should().Throw<ArgumentException>();

        Action nullDdl = () => spanner.WithDatabase("p", "i", "d", null!);
        nullDdl.Should().Throw<ArgumentNullException>();
    }
}
