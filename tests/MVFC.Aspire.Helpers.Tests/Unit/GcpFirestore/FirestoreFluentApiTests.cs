namespace MVFC.Aspire.Helpers.Tests.Unit.GcpFirestore;

public class FirestoreFluentApiTests
{
    [Fact]
    public async Task WithProject_ShouldMatchWithFirestoreConfigs()
    {
        // Arrange
        var legacyBuilder = DistributedApplication.CreateBuilder();
        var legacyApi = legacyBuilder.AddContainer("api", "nginx");
        var legacyFirestore = legacyBuilder.AddGcpFirestore("firestore")
            .WithFirestoreConfigs(new FirestoreConfig("proj-1"), new FirestoreConfig("proj-2"));
        legacyApi.WithReference(legacyFirestore);

        var fluentBuilder = DistributedApplication.CreateBuilder();
        var fluentApi = fluentBuilder.AddContainer("api", "nginx");

        // Act
        var fluentFirestore = fluentBuilder.AddGcpFirestore("firestore")
            .WithProject("proj-1")
            .WithProject("proj-2");
        fluentApi.WithReference(fluentFirestore);

        var legacyEnv = await GetEnvironmentAsync(legacyApi.Resource);
        var fluentEnv = await GetEnvironmentAsync(fluentApi.Resource);

        // Assert
        fluentFirestore.Resource.FirestoreConfigs.Should().Equal(legacyFirestore.Resource.FirestoreConfigs);
        fluentEnv["Firestore__ProjectIds"].Should().Be(legacyEnv["Firestore__ProjectIds"]);
    }

    [Fact]
    public void WithProject_ShouldRejectNullAndBlankArguments()
    {
        // Arrange
        var builder = DistributedApplication.CreateBuilder();
        var firestore = builder.AddGcpFirestore("firestore");

        // Act & Assert
        Action nullBuilder = () => FirestoreEmulatorExtensions.WithProject(null!, "p");
        nullBuilder.Should().Throw<ArgumentNullException>();

        Action blankProject = () => firestore.WithProject(" ");
        blankProject.Should().Throw<ArgumentException>();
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
