namespace MVFC.Aspire.Helpers.Tests.Unit.Mongo;

public sealed class MongoReplicaSetMembersTests
{
    [Theory]
    [InlineData(27017, 3, 27017)]
    [InlineData(30000, 3, 30000)]
    [InlineData(30000, 1, 27017)]
    [InlineData(0, 2, 27017)]
    public async Task WithReplicaSetMembers_ShouldExposeConsecutiveProxiedPorts(int port, int members, int containerPort)
    {
        // Arrange
        var mongo = CreateMongo(port);

        // Act
        mongo.WithReplicaSetMembers(members);
        var endpoints = mongo.Resource.Annotations.OfType<EndpointAnnotation>().ToArray();
        var environment = await GetEnvironmentAsync(mongo.Resource);

        // Assert
        endpoints.Should().HaveCount(members).And.OnlyContain(endpoint => endpoint.IsProxied);
        endpoints.Select(endpoint => endpoint.TargetPort).Should().Equal(Enumerable.Range(containerPort, members).Select(value => (int?)value));
        endpoints.Skip(1).Select(endpoint => endpoint.Port ?? 0).Should().Equal(Enumerable.Range(1, members - 1).Select(index => port == 0 ? 0 : port + index));
        environment["MVFC_MONGO_MEMBERS"].Should().Be(members.ToString(CultureInfo.InvariantCulture));
        environment["MVFC_MONGO_BASE_PORT"].Should().Be(containerPort.ToString(CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task WithReplicaSetMembers_WhenRepeated_ShouldUseLastCount()
    {
        // Arrange
        var mongo = CreateMongo(30000);
        var defaultArgs = await GetArgsAsync(mongo.Resource);

        // Act
        mongo.WithReplicaSetMembers(5).WithReplicaSetMembers(2);
        var args = await GetArgsAsync(mongo.Resource);
        var environment = await GetEnvironmentAsync(mongo.Resource);

        // Assert
        defaultArgs.Should().Equal("--replSet", "rs0", "--bind_ip_all");
        args.Should().Equal("/mvfc-mongo/replica-set-members.sh");
        mongo.Resource.Entrypoint.Should().Be("bash");
        mongo.Resource.Annotations.OfType<EndpointAnnotation>().Select(endpoint => endpoint.Name).Should().Equal("mongodb", "mongodb-1");
        mongo.Resource.Annotations.OfType<ContainerFileSystemCallbackAnnotation>().Count(files => files.DestinationPath == "/mvfc-mongo").Should().Be(1);
        environment["MVFC_MONGO_MEMBERS"].Should().Be("2");
    }

    [Theory]
    [InlineData(27017, 0)]
    [InlineData(27017, 8)]
    [InlineData(65534, 3)]
    public void WithReplicaSetMembers_WhenCountIsUnsupported_ShouldReject(int port, int members)
    {
        // Arrange
        var mongo = CreateMongo(port);

        // Act
        var act = () => mongo.WithReplicaSetMembers(members);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName(nameof(members));
        mongo.Resource.Annotations.OfType<EndpointAnnotation>().Should().ContainSingle();
    }

    [Fact]
    public void WithReplicaSetMembers_WhenBuilderIsNull_ShouldReject()
    {
        // Arrange
        IResourceBuilder<MongoReplicaSetResource> mongo = null!;

        // Act
        var act = () => mongo.WithReplicaSetMembers(3);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Theory]
    [InlineData("localhost", 0, "mongodb://127.0.0.1:30000,127.0.0.1:30001,127.0.0.1:30002/?replicaSet=rs0")]
    [InlineData("localhost", 100, "mongodb://localhost:30100/?directConnection=true")]
    [InlineData("mongo.internal", 0, "mongodb://mongo.internal:30000/?directConnection=true")]
    public async Task ConnectionString_ShouldListMembersOnlyWhenAdvertisedAddressesAreReachable(string host, int portOffset, string expected)
    {
        // Arrange
        var mongo = CreateMongo(30000).WithReplicaSetMembers(3);
        Allocate(mongo.Resource, host, portOffset);

        // Act
        var value = await mongo.Resource.ConnectionStringExpression.GetValueAsync(TestContext.Current.CancellationToken);
        var direct = await new MongoReplicaSetConnectionString(mongo.Resource).GetValueAsync(TestContext.Current.CancellationToken);

        // Assert
        value.Should().Be(expected);
        direct.Should().Be(expected);
        mongo.Resource.ConnectionStringExpression.ValueExpression.Should().Contain("directConnection=true");
    }

    [Theory]
    [InlineData("localhost", "127.0.0.1")]
    [InlineData("127.0.0.1", "127.0.0.1")]
    public async Task ConnectionString_WhenMembersAreSetAfterReference_ShouldUseFinalCount(string host, string expectedHost)
    {
        // Arrange
        var builder = DistributedApplication.CreateBuilder([]);
        var mongo = builder.AddMongoReplicaSet("mongo", 30000);
        var consumer = builder.AddContainer("consumer", "image");
        MongoExtensions.WithReference(consumer, mongo);

        // Act
        mongo.WithReplicaSetMembers(2);
        Allocate(mongo.Resource, host, 0);
        var environment = await GetEnvironmentAsync(consumer.Resource);
        var value = await ((IValueProvider)environment["ConnectionStrings:mongo"]).GetValueAsync(TestContext.Current.CancellationToken);

        // Assert
        value.Should().Be($"mongodb://{expectedHost}:30000,{expectedHost}:30001/?replicaSet=rs0");
    }

    [Theory]
    [InlineData(HealthStatus.Healthy, HealthStatus.Unhealthy, HealthStatus.Healthy)]
    [InlineData(HealthStatus.Unhealthy, HealthStatus.Healthy, HealthStatus.Healthy)]
    [InlineData(HealthStatus.Unhealthy, HealthStatus.Unhealthy, HealthStatus.Unhealthy)]
    public async Task MembersHealthCheck_ShouldAcceptPrimaryOnAnyMember(HealthStatus first, HealthStatus second, HealthStatus expected)
    {
        // Arrange
        var mongo = CreateMongo(30000);
        var probes = new List<(string Endpoint, int Members)>();
        var check = new MongoMembersHealthCheck(mongo.Resource, (endpoint, members) =>
        {
            probes.Add((endpoint.EndpointName, members));
            var probe = Substitute.For<IHealthCheck>();
            probe.CheckHealthAsync(Arg.Any<HealthCheckContext>(), Arg.Any<CancellationToken>())
                .Returns(new HealthCheckResult(probes.Count == 1 ? first : second));
            return probe;
        });
        mongo.WithReplicaSetMembers(2);

        // Act
        await check.CheckHealthAsync(new(), TestContext.Current.CancellationToken);
        var result = await check.CheckHealthAsync(new(), TestContext.Current.CancellationToken);

        // Assert
        result.Status.Should().Be(expected);
        probes.Should().Equal(("mongodb", 2), ("mongodb-1", 2));
    }

    [Fact]
    public async Task MembersHealthCheck_WhenUnallocated_ShouldBeUnhealthy()
    {
        // Arrange
        var check = new MongoMembersHealthCheck(CreateMongo(30000).WithReplicaSetMembers(3).Resource);

        // Act
        var result = await check.CheckHealthAsync(new(), TestContext.Current.CancellationToken);

        // Assert
        result.Status.Should().Be(HealthStatus.Unhealthy);
    }

    [Theory]
    [InlineData(3, HealthStatus.Healthy)]
    [InlineData(1, HealthStatus.Unhealthy)]
    [InlineData(null, HealthStatus.Unhealthy)]
    [InlineData(-1, HealthStatus.Unhealthy)]
    public async Task PrimaryHealthCheck_ShouldRequireEveryConfiguredMember(int? hosts, HealthStatus expected)
    {
        // Arrange
        var hello = new BsonDocument("isWritablePrimary", true);
        if (hosts is not null)
            hello["hosts"] = hosts < 0 ? "invalid" : new BsonArray(Enumerable.Range(0, hosts.Value));
        var mongo = CreateMongo(30000).WithReplicaSetMembers(3);
        Allocate(mongo.Resource, "mongo.internal", 0);
        var check = new MongoPrimaryHealthCheck(mongo.Resource.MongoEndpoint, _ => Task.FromResult(hello), expectedMembers: 3);

        // Act
        var result = await check.CheckHealthAsync(new(), TestContext.Current.CancellationToken);

        // Assert
        result.Status.Should().Be(expected);
    }

    [Fact]
    public void Scripts_ShouldUseLinuxLineEndings()
    {
        // Act
        string[] scripts = [ReplicaSetScriptProvider.GetInitScript(), ReplicaSetScriptProvider.GetMembersScript(), ReplicaSetScriptProvider.GetReconcileScript()];

        // Assert
        scripts.Should().OnlyContain(script => script.Length > 0 && !script.Contains('\r'));
        scripts[1].Should().StartWith("#!/bin/bash\n");
        scripts[2].Should().Contain("rs.initiate");
    }

    private static IResourceBuilder<MongoReplicaSetResource> CreateMongo(int port) =>
        DistributedApplication.CreateBuilder([]).AddMongoReplicaSet("mongo", port);

    /// <summary>
    /// Simulates endpoint allocation at an offset from each container port.
    /// </summary>
    private static void Allocate(MongoReplicaSetResource resource, string host, int portOffset)
    {
        foreach (var endpoint in resource.Annotations.OfType<EndpointAnnotation>())
            endpoint.AllocatedEndpoint = new AllocatedEndpoint(endpoint, host, endpoint.TargetPort!.Value + portOffset);
    }

    private static async Task<Dictionary<string, object>> GetEnvironmentAsync(IResource resource)
    {
        var context = new EnvironmentCallbackContext(new DistributedApplicationExecutionContext(DistributedApplicationOperation.Run));
        foreach (var annotation in resource.Annotations.OfType<EnvironmentCallbackAnnotation>())
            await annotation.Callback(context);
        return context.EnvironmentVariables;
    }

    private static async Task<IList<object>> GetArgsAsync(MongoReplicaSetResource resource)
    {
        var context = new CommandLineArgsCallbackContext([]);
        foreach (var annotation in resource.Annotations.OfType<CommandLineArgsCallbackAnnotation>())
            await annotation.Callback(context);
        return context.Args;
    }
}
