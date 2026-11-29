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

    public static TheoryData<BigtableConfig[], BigtableSeed[]> InvalidDeclarations => new()
    {
        { [null!], [] },
        { [new("", "instance")], [] },
        { [new("project", "bad/id")], [] },
        { [new("-project", "instance")], [] },
        { [new("project", "instance", null!)], [] },
        { [new("project", "instance", new BigtableTableConfig(new string('t', 51)))], [] },
        { [new("project", "instance", new BigtableTableConfig("table", null!))], [] },
        { [new("project", "instance", new BigtableTableConfig("table", new string('f', 65)))], [] },
        { [new("project", "instance", new BigtableTableConfig("table", "!bad"))], [] },
        { ValidConfigs(), [null!] },
        { ValidConfigs(), [new("project", "instance", "missing")] },
        { ValidConfigs(), [new("project", "instance", "table", null!)] },
        { ValidConfigs(), [Seed(null!)] },
        { ValidConfigs(), [Seed(new BigtableSeedRow(null!))] },
        { ValidConfigs(), [Seed(new BigtableSeedRow(ByteString.Empty))] },
        { ValidConfigs(), [Seed(new BigtableSeedRow(ByteString.CopyFrom(new byte[4097])))] },
        { ValidConfigs(), [Seed(new BigtableSeedRow(ByteString.CopyFromUtf8("key"), null!))] },
        { ValidConfigs(), [Seed(Row(null!))] },
        { ValidConfigs(), [Seed(Row(new("family", null!, ByteString.Empty)))] },
        { ValidConfigs(), [Seed(Row(new("family", ByteString.Empty, null!)))] },
        { ValidConfigs(), [Seed(Row(new("missing", ByteString.Empty, ByteString.Empty)))] },
        { ValidConfigs(), [Seed(Row(new("family", ByteString.Empty, ByteString.Empty, -1000)))] },
        { ValidConfigs(), [Seed(Row(new("family", ByteString.Empty, ByteString.Empty, 1)))] },
        { ValidConfigs(), [Seed(Row(new("family", ByteString.Empty, ByteString.Empty))),
            Seed(Row(new("family", ByteString.Empty, ByteString.CopyFromUtf8("conflict"))))] },
    };

    [Theory]
    [MemberData(nameof(InvalidDeclarations))]
    public void GetTables_ShouldRejectInvalidDeclarationsBeforeMutation(BigtableConfig[] configs, BigtableSeed[] seeds)
    {
        // Arrange & Act
        var act = () => BigtableConfigurationValidator.GetTables(configs, seeds);

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    private static BigtableConfig[] ValidConfigs() => [new("project", "instance", new BigtableTableConfig("table", "family"))];

    private static BigtableSeed Seed(BigtableSeedRow row) => new("project", "instance", "table", [row]);

    private static BigtableSeedRow Row(BigtableSeedCell cell) => new(ByteString.CopyFromUtf8("key"), [cell]);
}
