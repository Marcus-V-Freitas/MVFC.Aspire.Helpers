namespace MVFC.Aspire.Helpers.Tests.Unit.GcpBigtable;

public sealed class BigtableConfigurationValidatorTests
{
    [Fact]
    public void GetTables_ShouldMergeFamiliesAndAcceptIdenticalBinaryVersions()
    {
        // Arrange
        BigtableConfig[] configs = [new("project", "instance", new BigtableTableConfig("table", "first")),
            new("project", "instance", new BigtableTableConfig("table", "second", "first"))];
        var cell = new BigtableSeedCell("first", ByteString.Empty, ByteString.CopyFrom([0, 255]), 1000);
        var seed = new BigtableSeed("project", "instance", "table", new BigtableSeedRow(ByteString.CopyFrom([255, 0]), cell, cell));

        // Act
        var tables = BigtableConfigurationValidator.GetTables(configs, [seed, seed]);

        // Assert
        tables.Should().ContainSingle();
        tables.Values.Single().Should().BeEquivalentTo("first", "second");
    }

    public static TheoryData<object, object> InvalidDeclarations => new()
    {
        { new BigtableConfig[] { null! }, Array.Empty<BigtableSeed>() },
        { new BigtableConfig[] { new("", "instance") }, Array.Empty<BigtableSeed>() },
        { new BigtableConfig[] { new("project", "bad/id") }, Array.Empty<BigtableSeed>() },
        { new BigtableConfig[] { new("-project", "instance") }, Array.Empty<BigtableSeed>() },
        { new BigtableConfig[] { new("project", "instance", null!) }, Array.Empty<BigtableSeed>() },
        { new BigtableConfig[] { new("project", "instance", new BigtableTableConfig(new string('t', 51))) }, Array.Empty<BigtableSeed>() },
        { new BigtableConfig[] { new("project", "instance", new BigtableTableConfig("table", null!)) }, Array.Empty<BigtableSeed>() },
        { new BigtableConfig[] { new("project", "instance", new BigtableTableConfig("table", new string('f', 65))) }, Array.Empty<BigtableSeed>() },
        { new BigtableConfig[] { new("project", "instance", new BigtableTableConfig("table", "!bad")) }, Array.Empty<BigtableSeed>() },
        { ValidConfigs(), new BigtableSeed[] { null! } },
        { ValidConfigs(), new BigtableSeed[] { new("project", "instance", "missing") } },
        { ValidConfigs(), new BigtableSeed[] { new("project", "instance", "table", null!) } },
        { ValidConfigs(), new BigtableSeed[] { Seed(null!) } },
        { ValidConfigs(), new BigtableSeed[] { Seed(new BigtableSeedRow(null!)) } },
        { ValidConfigs(), new BigtableSeed[] { Seed(new BigtableSeedRow(ByteString.Empty)) } },
        { ValidConfigs(), new BigtableSeed[] { Seed(new BigtableSeedRow(ByteString.CopyFrom(new byte[4097]))) } },
        { ValidConfigs(), new BigtableSeed[] { Seed(new BigtableSeedRow(ByteString.CopyFromUtf8("key"), null!)) } },
        { ValidConfigs(), new BigtableSeed[] { Seed(Row(null!)) } },
        { ValidConfigs(), new BigtableSeed[] { Seed(Row(new("family", null!, ByteString.Empty))) } },
        { ValidConfigs(), new BigtableSeed[] { Seed(Row(new("family", ByteString.Empty, null!))) } },
        { ValidConfigs(), new BigtableSeed[] { Seed(Row(new("missing", ByteString.Empty, ByteString.Empty))) } },
        { ValidConfigs(), new BigtableSeed[] { Seed(Row(new("family", ByteString.Empty, ByteString.Empty, -1000))) } },
        { ValidConfigs(), new BigtableSeed[] { Seed(Row(new("family", ByteString.Empty, ByteString.Empty, 1))) } },
        { ValidConfigs(), new BigtableSeed[] { Seed(Row(new("family", ByteString.Empty, ByteString.Empty))),
            Seed(Row(new("family", ByteString.Empty, ByteString.CopyFromUtf8("conflict")))) } },
    };

    [Theory]
    [MemberData(nameof(InvalidDeclarations))]
    public void GetTables_ShouldRejectInvalidDeclarationsBeforeMutation(object configs, object seeds)
    {
        // Arrange & Act
        var act = () => BigtableConfigurationValidator.GetTables((BigtableConfig[])configs, (BigtableSeed[])seeds);

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    private static BigtableConfig[] ValidConfigs() => [new("project", "instance", new BigtableTableConfig("table", "family"))];

    private static BigtableSeed Seed(BigtableSeedRow row) => new("project", "instance", "table", [row]);

    private static BigtableSeedRow Row(BigtableSeedCell cell) => new(ByteString.CopyFromUtf8("key"), [cell]);
}
