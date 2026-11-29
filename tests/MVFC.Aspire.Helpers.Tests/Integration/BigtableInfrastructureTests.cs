namespace MVFC.Aspire.Helpers.Tests.Integration;

public sealed class BigtableInfrastructureTests
{
    [Fact]
    public async Task Initialization_ShouldProvisionIndependentEmulatorsAndReplayOneCellVersion()
    {
        // Arrange
        using var startup = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);

        startup.CancelAfter(TimeSpan.FromMinutes(5));
        var builder = DistributedApplication.CreateBuilder(new DistributedApplicationOptions
        {
            AssemblyName = "MVFC.Aspire.Helpers.Playground.AppHost",
            DisableDashboard = true,
            AllowUnsecuredTransport = true,
        });
        var first = builder.AddGcpBigtable("first-bigtable", 0);
        var second = builder.AddGcpBigtable("second-bigtable", 0);
        first.WithBigtableConfigs(new BigtableConfig("project", "instance", new BigtableTableConfig("table", "family")))
            .WithDataSeed(Seed("first"));
        second.WithBigtableConfigs(new BigtableConfig("project", "instance", new BigtableTableConfig("table", "family")))
            .WithDataSeed(Seed("second"));
        await using var app = builder.Build();

        // Act
        await app.StartAsync(startup.Token);
        await Task.WhenAll(app.ResourceNotifications.WaitForResourceHealthyAsync(first.Resource.Name, startup.Token),
            app.ResourceNotifications.WaitForResourceHealthyAsync(second.Resource.Name, startup.Token));

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        deadline.CancelAfter(TimeSpan.FromMinutes(1));
        await Task.WhenAll(first.Resource.Annotations.OfType<BigtableInitializationAnnotation>().Single().ExecuteAsync(first.Resource, deadline.Token),
            second.Resource.Annotations.OfType<BigtableInitializationAnnotation>().Single().ExecuteAsync(second.Resource, deadline.Token));
        await BigtableEmulatorInitializer.InitializeAsync(first.Resource, deadline.Token);
        var firstClient = await ClientAsync(first.Resource, deadline.Token);
        var secondClient = await ClientAsync(second.Resource, deadline.Token);
        var table = BigtableTableName.FromProjectInstanceTable("project", "instance", "table");
        var settings = CallSettings.FromCancellationToken(deadline.Token);
        var firstRow = await firstClient.ReadRowAsync(table, ByteString.CopyFrom([0, 255]), callSettings: settings);
        var secondRow = await secondClient.ReadRowAsync(table, ByteString.CopyFrom([0, 255]), callSettings: settings);

        // Assert
        firstRow.Families.Single().Columns.Single().Cells.Should().ContainSingle();
        firstRow.Families[0].Columns[0].Cells[0].Value.ToStringUtf8().Should().Be("first");
        secondRow.Families[0].Columns[0].Cells[0].Value.ToStringUtf8().Should().Be("second");

        // Arrange
        first.WithBigtableConfigs(new BigtableConfig("project", "instance", new BigtableTableConfig("table", "additional")));
        var admin = await new BigtableTableAdminClientBuilder
        {
            Endpoint = await first.Resource.ConnectionStringExpression.GetValueAsync(deadline.Token),
            ChannelCredentials = ChannelCredentials.Insecure,
        }.BuildAsync(deadline.Token);

        // Act
        await BigtableEmulatorInitializer.InitializeAsync(first.Resource, deadline.Token);
        var reconciled = await admin.GetTableAsync(table, deadline.Token);

        // Assert
        reconciled.ColumnFamilies.Keys.Should().BeEquivalentTo("family", "additional");
    }

    private static BigtableSeed Seed(string value) => new("project", "instance", "table",
        new BigtableSeedRow(ByteString.CopyFrom([0, 255]), new BigtableSeedCell("family", ByteString.Empty, ByteString.CopyFromUtf8(value))));

    private static async Task<BigtableClient> ClientAsync(BigtableEmulatorResource resource, CancellationToken cancellationToken) =>
        await new BigtableClientBuilder
        {
            Endpoint = await resource.ConnectionStringExpression.GetValueAsync(cancellationToken),
            ChannelCredentials = ChannelCredentials.Insecure,
        }.BuildAsync(cancellationToken);
}
