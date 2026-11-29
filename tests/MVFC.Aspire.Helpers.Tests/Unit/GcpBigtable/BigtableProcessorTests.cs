namespace MVFC.Aspire.Helpers.Tests.Unit.GcpBigtable;

public sealed class BigtableProcessorTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ConfigureAsync_ShouldAddOnlyMissingFamilies(bool existing)
    {
        // Arrange
        var client = Substitute.For<BigtableTableAdminClient>();
        var table = new BigtableTable();
        table.ColumnFamilies.Add("kept", new ColumnFamily());
        if (existing)
            table.ColumnFamilies.Add("required", new ColumnFamily());

        client.GetTableAsync(Arg.Any<BigtableTableName>(), Arg.Any<CancellationToken>()).Returns(table);
        var tables = new Dictionary<BigtableTableName, HashSet<string>> { [Name()] = ["required"] };

        // Act
        await BigtableConfigProcessor.ConfigureAsync(tables, client, TestContext.Current.CancellationToken);

        // Assert
        await client.Received(existing ? 0 : 1).ModifyColumnFamiliesAsync(
            Arg.Is<ModifyColumnFamiliesRequest>(request => request.Modifications.Count == 1 && request.Modifications[0].Id == "required"),
            TestContext.Current.CancellationToken);
        await client.DidNotReceive().CreateTableAsync(Arg.Any<CreateTableRequest>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ConfigureAsync_WhenMissing_ShouldCreateOrReconcileCreationRace(bool race)
    {
        // Arrange
        var client = Substitute.For<BigtableTableAdminClient>();
        var table = new BigtableTable();
        table.ColumnFamilies.Add("family", new ColumnFamily());
        client.GetTableAsync(Arg.Any<BigtableTableName>(), Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromException<BigtableTable>(Error(StatusCode.NotFound)), _ => Task.FromResult(table));
        client.CreateTableAsync(Arg.Any<CreateTableRequest>(), Arg.Any<CancellationToken>())
            .Returns(call => race ? Task.FromException<BigtableTable>(Error(StatusCode.AlreadyExists)) : Task.FromResult(call.Arg<CreateTableRequest>().Table));

        // Act
        await BigtableConfigProcessor.ConfigureAsync(new() { [Name()] = ["family"] }, client, TestContext.Current.CancellationToken);

        // Assert
        await client.Received(1).CreateTableAsync(Arg.Is<CreateTableRequest>(request => request.TableId == "table" && request.Table.ColumnFamilies.ContainsKey("family")),
            TestContext.Current.CancellationToken);
        await client.Received(race ? 2 : 1).GetTableAsync(Name(), TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task ConfigureAsync_ShouldPropagatePermissionFailure()
    {
        // Arrange
        var client = Substitute.For<BigtableTableAdminClient>();
        client.GetTableAsync(Arg.Any<BigtableTableName>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<BigtableTable>(Error(StatusCode.PermissionDenied)));

        // Act
        var act = () => BigtableConfigProcessor.ConfigureAsync(new() { [Name()] = ["family"] }, client, TestContext.Current.CancellationToken);

        // Assert
        (await act.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.PermissionDenied);
        await client.DidNotReceive().CreateTableAsync(Arg.Any<CreateTableRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SeedAsync_ShouldBatchBinaryCellsAndSkipEmptyRows()
    {
        // Arrange
        var client = Substitute.For<BigtableClient>();
        var requests = new List<MutateRowsRequest>();
        client.MutateRowsAsync(Arg.Any<BigtableTableName>(), Arg.Any<IEnumerable<MutateRowsRequest.Types.Entry>>(), Arg.Any<CallSettings>())
            .Returns(call =>
            {
                var request = new MutateRowsRequest { TableName = call.Arg<BigtableTableName>().ToString() };
                request.Entries.Add(call.Arg<IEnumerable<MutateRowsRequest.Types.Entry>>());
                requests.Add(request);
                return Task.FromResult(new MutateRowsResponse());
            });
        var cell = new BigtableSeedCell("family", ByteString.CopyFrom([0, 255]), ByteString.CopyFrom([255, 0]), 2000);
        var rows = Enumerable.Range(0, 101).Select(index => new BigtableSeedRow(ByteString.CopyFromUtf8(index.ToString(CultureInfo.InvariantCulture)), cell)).ToList();
        rows.Add(new BigtableSeedRow(ByteString.CopyFromUtf8("empty")));

        // Act
        await BigtableSeedProcessor.SeedAsync([new("project", "instance", "table", rows)], client, TestContext.Current.CancellationToken);

        // Assert
        requests.Select(request => request.Entries.Count).Should().Equal(100, 1);
        var mutation = requests[0].Entries[0].Mutations.Single().SetCell;
        mutation.Value.Should().Equal(cell.Value);
        mutation.ColumnQualifier.Should().Equal(cell.Qualifier);
        mutation.TimestampMicros.Should().Be(2000);
        requests.Should().OnlyContain(request => request.TableName == Name().ToString());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    public async Task SeedAsync_ShouldObserveIndividualEntryStatus(int code)
    {
        // Arrange
        var client = Substitute.For<BigtableClient>();
        var response = new MutateRowsResponse();
        response.Entries.Add(new MutateRowsResponse.Types.Entry { Index = 0, Status = new Google.Rpc.Status { Code = code, Message = "entry result" } });
        client.MutateRowsAsync(Arg.Any<BigtableTableName>(), Arg.Any<IEnumerable<MutateRowsRequest.Types.Entry>>(), Arg.Any<CallSettings>()).Returns(response);
        var seed = new BigtableSeed("project", "instance", "table", new BigtableSeedRow(ByteString.CopyFromUtf8("key"),
            new BigtableSeedCell("family", ByteString.Empty, ByteString.Empty)));

        // Act
        var act = () => BigtableSeedProcessor.SeedAsync([seed], client, TestContext.Current.CancellationToken);

        // Assert
        if (code == 0)
            await act.Should().NotThrowAsync();
        else
            (await act.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.PermissionDenied);
    }

    private static BigtableTableName Name() => BigtableTableName.FromProjectInstanceTable("project", "instance", "table");

    private static RpcException Error(StatusCode code) => new(new Status(code, "test"));
}
