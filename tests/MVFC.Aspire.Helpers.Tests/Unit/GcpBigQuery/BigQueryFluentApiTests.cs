namespace MVFC.Aspire.Helpers.Tests.Unit.GcpBigQuery;

public class BigQueryFluentApiTests
{
    [Fact]
    public async Task WithProject_ShouldMatchWithBigQueryConfigsAndArgsOrder()
    {
        // Arrange
        var legacyBuilder = DistributedApplication.CreateBuilder();
        var legacyBq = legacyBuilder.AddGcpBigQuery("bq")
            .WithBigQueryConfigs(
                new BigQueryConfig("proj-1", "ds-1"),
                new BigQueryConfig("proj-2"));

        var fluentBuilder = DistributedApplication.CreateBuilder();

        // Act
        var fluentBq = fluentBuilder.AddGcpBigQuery("bq")
            .WithProject("proj-1", dataset: "ds-1")
            .WithProject("proj-2");

        var legacyArgs = await GetArgsAsync(legacyBq.Resource);
        var fluentArgs = await GetArgsAsync(fluentBq.Resource);

        // Assert
        fluentBq.Resource.BigQueryConfigs.Should().Equal(legacyBq.Resource.BigQueryConfigs);
        fluentArgs.Should().Equal(legacyArgs);
    }

    [Fact]
    public void WithProject_ShouldRejectNullAndBlankArguments()
    {
        // Arrange
        var builder = DistributedApplication.CreateBuilder();
        var bq = builder.AddGcpBigQuery("bq");

        // Act & Assert
        Action nullBuilder = () => BigQueryEmulatorExtensions.WithProject(null!, "p");
        nullBuilder.Should().Throw<ArgumentNullException>();

        Action blankProject = () => bq.WithProject(" ");
        blankProject.Should().Throw<ArgumentException>();
    }

    private static async Task<List<object>> GetArgsAsync(IResource resource)
    {
        var args = new List<object>();
        if (resource.TryGetAnnotationsOfType<CommandLineArgsCallbackAnnotation>(out var annotations))
        {
            var context = new CommandLineArgsCallbackContext(args);
            foreach (var annotation in annotations)
                await annotation.Callback(context);
        }

        return args;
    }
}
