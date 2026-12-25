namespace MVFC.Aspire.Helpers.Tests.Unit.GcpBigtable;

public class BigtableFluentApiTests
{
    [Fact]
    public void WithInstance_ShouldMatchLegacyConfigsAndSeeds()
    {
        // Arrange
        var legacyBuilder = DistributedApplication.CreateBuilder();
        var legacyBt = legacyBuilder.AddGcpBigtable("bt")
            .WithBigtableConfigs(new BigtableConfig("test-project", "dev-instance",
                new BigtableTableConfig("users", "profile"),
                new BigtableTableConfig("empty-table", "cf")))
            .WithDataSeed(new BigtableSeed("test-project", "dev-instance", "users",
                new BigtableSeedRow(ByteString.CopyFromUtf8("seed-alice"),
                    new BigtableSeedCell("profile", ByteString.CopyFromUtf8("name"), ByteString.CopyFromUtf8("Alice"))),
                new BigtableSeedRow(ByteString.CopyFromUtf8("seed-bob"),
                    new BigtableSeedCell("profile", ByteString.Empty, ByteString.CopyFrom([1, 2, 3]), TimestampMicros: 1000))));

        var fluentBuilder = DistributedApplication.CreateBuilder();

        // Act
        var fluentBt = fluentBuilder.AddGcpBigtable("bt")
            .WithInstance("test-project", "dev-instance", instance => instance
                .WithTable("users", table => table
                    .WithColumnFamily("profile")
                    .WithSeedRow("seed-alice", row => row.WithCell("profile", "name", "Alice"))
                    .WithSeedRow(ByteString.CopyFromUtf8("seed-bob"), row => row
                        .WithCell("profile", ByteString.Empty, ByteString.CopyFrom([1, 2, 3]), timestampMicros: 1000)))
                .WithTable("empty-table", table => table.WithColumnFamily("cf")));

        // Assert
        fluentBt.Resource.Configs.Should().BeEquivalentTo(legacyBt.Resource.Configs, o => o.WithStrictOrdering());
        fluentBt.Resource.Seeds.Should().BeEquivalentTo(legacyBt.Resource.Seeds, o => o.WithStrictOrdering());
    }

    [Fact]
    public void WithInstance_WithOmittedCallbacks_ShouldCreateEmptyConfigAndNoSeeds()
    {
        // Arrange
        var builder = DistributedApplication.CreateBuilder();

        // Act
        var bt = builder.AddGcpBigtable("bt")
            .WithInstance("p", "i")
            .WithInstance("p2", "i2", i => i
                .WithTable("t1")
                .WithTable("t2", t => t.WithSeedRow("r1")));

        // Assert
        bt.Resource.Configs.Should().HaveCount(2);
        bt.Resource.Configs[0].Tables.Should().BeEmpty();
        bt.Resource.Seeds.Should().ContainSingle(s => s.TableId == "t2" && s.Rows.Count == 1 && s.Rows[0].Cells.Count == 0);
    }

    [Fact]
    public void FluentMethods_ShouldRejectNullAndBlankArguments()
    {
        // Arrange
        var builder = DistributedApplication.CreateBuilder();
        var bt = builder.AddGcpBigtable("bt");

        // Act & Assert
        Action nullBuilder = () => BigtableEmulatorExtensions.WithInstance(null!, "p", "i");
        nullBuilder.Should().Throw<ArgumentNullException>();

        Action blankProject = () => bt.WithInstance(" ", "i");
        blankProject.Should().Throw<ArgumentException>();

        Action blankInstance = () => bt.WithInstance("p", " ");
        blankInstance.Should().Throw<ArgumentException>();

        Action blankTable = () => bt.WithInstance("p", "i", i => i.WithTable(" "));
        blankTable.Should().Throw<ArgumentException>();

        Action blankFamily = () => bt.WithInstance("p", "i", i => i.WithTable("t", t => t.WithColumnFamily(" ")));
        blankFamily.Should().Throw<ArgumentException>();

        Action blankRowKey = () => bt.WithInstance("p", "i", i => i.WithTable("t", t => t.WithSeedRow(" ")));
        blankRowKey.Should().Throw<ArgumentException>();

        Action nullRowKey = () => bt.WithInstance("p", "i", i => i.WithTable("t", t => t.WithSeedRow((ByteString)null!)));
        nullRowKey.Should().Throw<ArgumentNullException>();

        Action blankCellFamily = () => bt.WithInstance("p", "i", i => i.WithTable("t", t => t.WithSeedRow("k", r => r.WithCell(" ", "q", "v"))));
        blankCellFamily.Should().Throw<ArgumentException>();

        Action nullStrQual = () => bt.WithInstance("p", "i", i => i.WithTable("t", t => t.WithSeedRow("k", r => r.WithCell("f", (string)null!, "v"))));
        nullStrQual.Should().Throw<ArgumentNullException>();

        Action nullStrVal = () => bt.WithInstance("p", "i", i => i.WithTable("t", t => t.WithSeedRow("k", r => r.WithCell("f", "q", (string)null!))));
        nullStrVal.Should().Throw<ArgumentNullException>();

        Action blankBinFamily = () => bt.WithInstance("p", "i", i => i.WithTable("t", t => t.WithSeedRow("k", r => r.WithCell(" ", ByteString.Empty, ByteString.Empty))));
        blankBinFamily.Should().Throw<ArgumentException>();

        Action nullBinQual = () => bt.WithInstance("p", "i", i => i.WithTable("t", t => t.WithSeedRow("k", r => r.WithCell("f", null!, ByteString.Empty))));
        nullBinQual.Should().Throw<ArgumentNullException>();

        Action nullBinVal = () => bt.WithInstance("p", "i", i => i.WithTable("t", t => t.WithSeedRow("k", r => r.WithCell("f", ByteString.Empty, null!))));
        nullBinVal.Should().Throw<ArgumentNullException>();
    }
}
