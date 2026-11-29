namespace MVFC.Aspire.Helpers.Tests.Unit.GcpBigtable;

public sealed class BigtableReadinessTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TcpHealth_ShouldDistinguishUnallocatedOpenAndCancelledEndpoints(bool allocated)
    {
        // Arrange
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var resource = DistributedApplication.CreateBuilder([]).AddGcpBigtable("bigtable").Resource;
        if (allocated)
        {
            var endpoint = resource.Annotations.OfType<EndpointAnnotation>().Single();
            endpoint.AllocatedEndpoint = new AllocatedEndpoint(endpoint, "127.0.0.1", ((IPEndPoint)listener.LocalEndpoint).Port);
        }

        var health = new BigtableTcpHealthCheck(resource.GrpcEndpoint);

        // Act
        var result = await health.CheckHealthAsync(new(), TestContext.Current.CancellationToken);
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        var failure = await health.CheckHealthAsync(new(), cancelled.Token);

        // Assert
        result.Status.Should().Be(allocated ? HealthStatus.Healthy : HealthStatus.Unhealthy);
        failure.Status.Should().Be(HealthStatus.Unhealthy);
    }

    [Fact]
    public async Task Initialization_ShouldHonorSharedDeadlineDuringEndpointResolution()
    {
        // Arrange
        var resource = DistributedApplication.CreateBuilder([]).AddGcpBigtable("bigtable").WithConfigurationTimeout(7).Resource;
        TimerCallback? callback = null;
        object? state = null;
        var time = Substitute.For<TimeProvider>();
        time.CreateTimer(Arg.Any<TimerCallback>(), Arg.Any<object?>(), Arg.Any<TimeSpan>(), Arg.Any<TimeSpan>())
            .Returns(call => { callback = call.ArgAt<TimerCallback>(0); state = call.ArgAt<object?>(1); return Substitute.For<ITimer>(); });

        // Act
        var task = BigtableEmulatorInitializer.InitializeAsync(resource, CancellationToken.None, time);
        callback!(state);
        var act = () => task.WaitAsync(TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<TimeoutException>().WithMessage("*7 seconds*bigtable*");
    }

    [Fact]
    public async Task Initialization_ShouldRetainFailureAndIsolateConsumerCancellation()
    {
        // Arrange
        var resource = DistributedApplication.CreateBuilder([]).AddGcpBigtable("bigtable").Resource;
        var initialization = resource.Annotations.OfType<BigtableInitializationAnnotation>().Single();
        using var lifetime = new CancellationTokenSource();
        using var consumer = new CancellationTokenSource();
        var first = initialization.ExecuteAsync(resource, lifetime.Token);
        var second = initialization.ExecuteAsync(resource, lifetime.Token);

        // Act
        var wait = initialization.WaitAsync(resource, Task.CompletedTask, lifetime.Token, consumer.Token);
        await consumer.CancelAsync();
        var cancel = () => wait;

        // Assert
        await cancel.Should().ThrowAsync<OperationCanceledException>();
        first.Should().BeSameAs(second);
        first.IsCompleted.Should().BeFalse();

        // Act
        await lifetime.CancelAsync();
        var stopped = () => first;

        // Assert
        await stopped.Should().ThrowAsync<OperationCanceledException>();
        initialization.ExecuteAsync(resource, CancellationToken.None).Should().BeSameAs(first);
    }

    [Fact]
    public async Task BeforeStart_ShouldValidateConfigurationAddedAfterReference()
    {
        // Arrange
        var builder = DistributedApplication.CreateBuilder(new DistributedApplicationOptions
        {
            AssemblyName = "MVFC.Aspire.Helpers.Playground.AppHost",
            DisableDashboard = true,
        });
        var bigtable = builder.AddGcpBigtable("bigtable");
        builder.AddTestProject("api").WithReference(bigtable);
        bigtable.WithBigtableConfigs(new BigtableConfig("project", "instance", new BigtableTableConfig("invalid/table")));
        using var app = builder.Build();
        var eventing = app.Services.GetRequiredService<IDistributedApplicationEventing>();

        // Act
        var act = () => eventing.PublishAsync(new BeforeStartEvent(app.Services,
            app.Services.GetRequiredService<DistributedApplicationModel>()), TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<ArgumentException>();
    }
}
