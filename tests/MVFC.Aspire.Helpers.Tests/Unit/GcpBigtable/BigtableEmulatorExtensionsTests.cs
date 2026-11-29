namespace MVFC.Aspire.Helpers.Tests.Unit.GcpBigtable;

public sealed class BigtableEmulatorExtensionsTests
{
    [Fact]
    public async Task Reference_ShouldResolveSdkAndNamedConnectionAndPreserveRepeatedWaits()
    {
        // Arrange
        var builder = DistributedApplication.CreateBuilder([]);
        var bigtable = builder.AddGcpBigtable("bigtable", 0);
        var project = builder.AddTestProject("api");
        var endpoint = bigtable.Resource.Annotations.OfType<EndpointAnnotation>().Single();
        endpoint.AllocatedEndpoint = new AllocatedEndpoint(endpoint, "localhost", 12345);

        // Act
        project.WithReference(bigtable).WithReference(bigtable).WaitForInitialization(bigtable).WaitForInitialization(bigtable);
        var environment = await builder.GetConfiguredEnvironmentAsync(project.Resource, TestContext.Current.CancellationToken);
        var connection = await ((IValueProvider)environment["ConnectionStrings__bigtable"]).GetValueAsync(TestContext.Current.CancellationToken);
        var sdk = await ((IValueProvider)environment["BIGTABLE_EMULATOR_HOST"]).GetValueAsync(TestContext.Current.CancellationToken);

        // Assert
        connection.Should().Be("localhost:12345");
        sdk.Should().Be(connection);
        project.Resource.Annotations.OfType<BigtableReferenceAnnotation>().Should().ContainSingle();
        project.Resource.Annotations.OfType<BigtableWaitAnnotation>().Should().ContainSingle();
        bigtable.Resource.Annotations.OfType<ContainerImageAnnotation>().Single().SHA256.Should().Be(BigtableDefaults.IMAGE_DIGEST);
    }

    [Fact]
    public void Reference_ShouldSupportGenericConsumerAndRejectAmbiguousEndpoint()
    {
        // Arrange
        var builder = DistributedApplication.CreateBuilder([]);
        var first = builder.AddGcpBigtable("first", 0);
        var second = builder.AddGcpBigtable("second", 0);
        var consumer = builder.AddContainer("consumer", "example");

        // Act
        consumer.WithReference(first).WithReference(first).WaitForInitialization(first).WaitForInitialization(first);
        var act = () => consumer.WithReference(second);

        // Assert
        act.Should().Throw<InvalidOperationException>().WithMessage("*multiple*BIGTABLE_EMULATOR_HOST*");
        consumer.Resource.Annotations.OfType<BigtableWaitAnnotation>().Should().ContainSingle();
    }

    [Fact]
    public void Configuration_ShouldAccumulateAndAllowExplicitImageOverride()
    {
        // Arrange
        var builder = DistributedApplication.CreateBuilder([]);
        var emulator = builder.AddGcpBigtable("bigtable");
        var config = new BigtableConfig("project", "instance", new BigtableTableConfig("table", "family"));
        var seed = new BigtableSeed("project", "instance", "table");

        // Act
        var result = emulator.WithBigtableConfigs(config).WithBigtableConfigs(config)
            .WithDataSeed(seed).WithDataSeed(seed).WithConfigurationTimeout(7).WithDockerImage("custom/image", "version");

        // Assert
        result.Should().BeSameAs(emulator);
        emulator.Resource.Configs.Should().Equal(config, config);
        emulator.Resource.Seeds.Should().Equal(seed, seed);
        emulator.Resource.ConfigurationTimeoutSeconds.Should().Be(7);
        var image = emulator.Resource.Annotations.OfType<ContainerImageAnnotation>().Single();
        image.Image.Should().Be("custom/image");
        image.Tag.Should().Be("version");
        image.SHA256.Should().BeNull();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(65536)]
    public void Add_ShouldRejectInvalidPort(int port)
    {
        // Arrange
        var builder = DistributedApplication.CreateBuilder([]);

        // Act
        var act = () => builder.AddGcpBigtable("bigtable", port);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4294968)]
    public void Configuration_ShouldRejectInvalidDeadline(int seconds)
    {
        // Arrange
        var emulator = DistributedApplication.CreateBuilder([]).AddGcpBigtable("bigtable");

        // Act
        var act = () => emulator.WithConfigurationTimeout(seconds);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void FluentMethods_ShouldValidateRequiredArguments()
    {
        // Arrange
        var builder = DistributedApplication.CreateBuilder([]);
        var emulator = builder.AddGcpBigtable("bigtable");
        IResourceBuilder<BigtableEmulatorResource> missing = null!;
        IResourceBuilder<ProjectResource> project = null!;
        var consumer = builder.AddTestProject("api");

        // Act
        Action[] actions = [() => BigtableEmulatorExtensions.AddGcpBigtable(null!, "name"),
            () => builder.AddGcpBigtable(" "), () => missing.WithBigtableConfigs(), () => emulator.WithBigtableConfigs(null!),
            () => missing.WithDataSeed(), () => emulator.WithDataSeed(null!), () => missing.WithConfigurationTimeout(1),
            () => missing.WithDockerImage("image", "tag"), () => emulator.WithDockerImage(" ", "tag"),
            () => emulator.WithDockerImage("image", " "), () => project.WithReference(emulator), () => consumer.WithReference(missing),
            () => project.WaitForInitialization(emulator), () => consumer.WaitForInitialization(missing)];

        // Assert
        foreach (var action in actions)
            action.Should().Throw<ArgumentException>();
    }
}
