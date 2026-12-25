namespace MVFC.Aspire.Helpers.Tests.Unit.Mongo;

public class MongoFluentApiTests
{
    [Fact]
    public void WithDumpAndWithUpsertDump_ShouldAccumulateAndMatchLegacyRecords()
    {
        // Arrange
        var faker = new Faker<SampleDocument>().RuleFor(x => x.Id, f => f.Random.Guid().ToString());
        var builder = DistributedApplication.CreateBuilder();

        // Act
        var mongo = builder.AddMongoReplicaSet("mongo")
            .WithDump("db1", "col1", quantity: 10, faker)
            .WithUpsertDump("db2", "col2", quantity: 5, faker);

        // Assert
        mongo.Resource.Dumps.Should().NotBeNull();
        mongo.Resource.Dumps.Should().HaveCount(2);

        var dumps = mongo.Resource.Dumps!.ToList();
        dumps[0].Should().Be(new MongoClassDump<SampleDocument>("db1", "col1", 10, faker));
        dumps[1].Should().Be(new MongoUpsertDump<SampleDocument>("db2", "col2", 5, faker));
    }

    [Fact]
    public void WithDumps_AfterFluentCalls_ShouldReplacePreviousDumps()
    {
        // Arrange
        var faker = new Faker<SampleDocument>();
        var replacement = new MongoClassDump<SampleDocument>("replacement-db", "col", 1, faker);
        var builder = DistributedApplication.CreateBuilder();

        // Act
        var mongo = builder.AddMongoReplicaSet("mongo")
            .WithDump("db1", "col1", quantity: 10, faker)
            .WithUpsertDump("db2", "col2", quantity: 5, faker)
            .WithDumps(replacement);

        // Assert
        mongo.Resource.Dumps.Should().ContainSingle().Which.Should().Be(replacement);
    }

    [Fact]
    public void WithDumpAndWithUpsertDump_ShouldRejectNullAndBlankArguments()
    {
        // Arrange
        var faker = new Faker<SampleDocument>();
        var builder = DistributedApplication.CreateBuilder();
        var mongo = builder.AddMongoReplicaSet("mongo");

        // Act & Assert
        Action nullBuilderDump = () => MongoExtensions.WithDump(null!, "db", "col", 1, faker);
        nullBuilderDump.Should().Throw<ArgumentNullException>();
        Action blankDbDump = () => mongo.WithDump(" ", "col", 1, faker);
        blankDbDump.Should().Throw<ArgumentException>();
        Action blankColDump = () => mongo.WithDump("db", " ", 1, faker);
        blankColDump.Should().Throw<ArgumentException>();
        Action nullFakerDump = () => mongo.WithDump<SampleDocument>("db", "col", 1, null!);
        nullFakerDump.Should().Throw<ArgumentNullException>();

        Action nullBuilderUpsert = () => MongoExtensions.WithUpsertDump(null!, "db", "col", 1, faker);
        nullBuilderUpsert.Should().Throw<ArgumentNullException>();
        Action blankDbUpsert = () => mongo.WithUpsertDump(" ", "col", 1, faker);
        blankDbUpsert.Should().Throw<ArgumentException>();
        Action blankColUpsert = () => mongo.WithUpsertDump("db", " ", 1, faker);
        blankColUpsert.Should().Throw<ArgumentException>();
        Action nullFakerUpsert = () => mongo.WithUpsertDump<SampleDocument>("db", "col", 1, null!);
        nullFakerUpsert.Should().Throw<ArgumentNullException>();
    }

    private sealed class SampleDocument
    {
        public string Id { get; set; } = string.Empty;
    }
}
