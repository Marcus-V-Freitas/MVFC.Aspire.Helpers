namespace MVFC.Aspire.Helpers.Tests.Integration;

/// <summary>
/// Exercises multi-member replica sets in isolated containers.
/// </summary>
public sealed class MongoReplicaSetMembersTests
{
    [Fact]
    public async Task ThreeMembers_ShouldKeepAcceptingWritesAfterPrimaryStops()
    {
        // Arrange
        using var cts = CreateTimeout();
        await using var app = await StartAsync(3, volume: null, cts.Token);
        var connection = await app.GetConnectionStringAsync("members-mongo", cts.Token);
        var client = new MongoClient(connection);
        var collection = client.GetDatabase("failover").GetCollection<BsonDocument>("items").WithWriteConcern(WriteConcern.WMajority);
        await collection.WithWriteConcern(new WriteConcern(3)).InsertOneAsync(new BsonDocument("_id", 1), cancellationToken: cts.Token);
        var admin = client.GetDatabase("admin");
        var before = await admin.RunCommandAsync<BsonDocument>(new BsonDocument("hello", 1), ReadPreference.Primary, cts.Token);

        // Act
        await MongoContainer.KillMemberAsync(app, "members-mongo", before["me"].AsString, cts.Token);
        await collection.InsertOneAsync(new BsonDocument("_id", 2), cancellationToken: cts.Token);
        var after = await admin.RunCommandAsync<BsonDocument>(new BsonDocument("hello", 1), ReadPreference.Primary, cts.Token);
        var count = await collection.CountDocumentsAsync(Builders<BsonDocument>.Filter.Empty, cancellationToken: cts.Token);

        // Assert
        connection.Should().Contain("replicaSet=rs0");
        after["me"].Should().NotBe(before["me"]);
        count.Should().Be(2);
    }

    [Fact]
    public async Task ThreeMembers_WhenPortsAreRemapped_ShouldConnectDirectlyToWritableMember()
    {
        // Arrange
        using var cts = CreateTimeout();
        await using var app = await StartAsync(3, volume: null, cts.Token, port: 0);
        var connection = await app.GetConnectionStringAsync("members-mongo", cts.Token);
        var collection = new MongoClient(connection).GetDatabase("remapped").GetCollection<BsonDocument>("items");

        // Act
        await collection.WithWriteConcern(new WriteConcern(3)).InsertOneAsync(new BsonDocument("_id", 1), cancellationToken: cts.Token);
        var count = await collection.CountDocumentsAsync(Builders<BsonDocument>.Filter.Empty, cancellationToken: cts.Token);

        // Assert
        connection.Should().EndWith("directConnection=true");
        count.Should().Be(1);
    }

    [Fact]
    public async Task DataVolume_ShouldKeepDataWhenMemberCountChanges()
    {
        // Arrange
        using var cts = CreateTimeout();
        var volume = $"mvfc-mongo-members-{Guid.NewGuid():N}";
        var counts = new List<long>();
        var members = new List<int>();

        try
        {
            // Act: default container, growth, reduction, and default container again.
            foreach (int? requested in new int?[] { null, 3, 1, null })
            {
                await using var app = await StartAsync(requested, volume, cts.Token);
                var client = new MongoClient(await app.GetConnectionStringAsync("members-mongo", cts.Token));
                var collection = client.GetDatabase("lifecycle").GetCollection<BsonDocument>("items").WithWriteConcern(WriteConcern.WMajority);
                await collection.InsertOneAsync([], cancellationToken: cts.Token);
                counts.Add(await collection.CountDocumentsAsync(Builders<BsonDocument>.Filter.Empty, cancellationToken: cts.Token));
                var hello = await client.GetDatabase("admin").RunCommandAsync<BsonDocument>(new BsonDocument("hello", 1), cancellationToken: cts.Token);
                members.Add(hello["hosts"].AsBsonArray.Count);
                await app.StopAsync(cts.Token);
            }

            // Assert
            counts.Should().Equal(1, 2, 3, 4);
            members.Should().Equal(1, 3, 1, 1);
        }
        finally
        {
            await MongoContainer.RemoveVolumeAsync(volume);
        }
    }

    private static CancellationTokenSource CreateTimeout()
    {
        var cts = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        cts.CancelAfter(TimeSpan.FromMinutes(5));
        return cts;
    }

    /// <summary>
    /// Starts MongoDB on the given port or on free consecutive ports, using the default container when no member count is given.
    /// </summary>
    private static async Task<DistributedApplication> StartAsync(int? members, string? volume, CancellationToken cancellationToken, int? port = null)
    {
        var builder = DistributedApplication.CreateBuilder(new DistributedApplicationOptions
        {
            AssemblyName = "MVFC.Aspire.Helpers.Playground.AppHost",
            DisableDashboard = true,
            AllowUnsecuredTransport = true,
        });
        var mongo = builder.AddMongoReplicaSet("members-mongo", port ?? MongoContainer.FindFreePorts(3)).WithPrimaryHealthCheck();
        if (members is not null)
            mongo.WithReplicaSetMembers(members.Value);
        if (volume is not null)
            mongo.WithDataVolume(volume);

        var app = builder.Build();
        try
        {
            await app.StartAsync(cancellationToken);
            await app.ResourceNotifications.WaitForResourceHealthyAsync("members-mongo", cancellationToken);
            return app;
        }
        catch
        {
            await app.DisposeAsync();
            throw;
        }
    }
}
