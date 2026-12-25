namespace MVFC.Aspire.Helpers.Tests.Unit.Db2;

public sealed class Db2Tests
{
    private static readonly Action<ILogger, string, Exception?> LogMessage =
        LoggerMessage.Define<string>(LogLevel.Information, new EventId(1), "{Message}");

    [Fact]
    public void AddDb2_WithDatabaseNameLongerThan8Chars_ThrowsArgumentException()
    {
        var builder = DistributedApplication.CreateBuilder();

        var act = () => builder.AddDb2("db2", database: "ORDERS123");

        act.Should().Throw<ArgumentException>()
            .WithMessage("*8 characters*");
    }

    [Fact]
    public async Task AddDb2_WithoutAcceptLicense_ThrowsOnBeforeStart()
    {
        var builder = DistributedApplication.CreateBuilder(["--publisher=manifest"]);
        builder.AddDb2("db2", database: "ORDERS");

        using var app = builder.Build();
        var model = app.Services.GetRequiredService<DistributedApplicationModel>();
        var act = () => app.Services.GetRequiredService<IDistributedApplicationEventing>()
            .PublishAsync(new BeforeStartEvent(app.Services, model));

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*AcceptLicense()*");
    }

    [Fact]
    public async Task AddDb2_WithAcceptLicenseAndCredentials_PassesBeforeStart()
    {
        var builder = DistributedApplication.CreateBuilder(["--publisher=manifest"]);
        var db2 = builder.AddDb2("db2", database: "ORDERS")
            .AcceptLicense()
            .WithCredentials("secret-pwd");

        db2.Resource.LicenseAccepted.Should().BeTrue();
        db2.Resource.Password.Should().Be("secret-pwd");
        db2.Resource.Database.Should().Be("ORDERS");

        using var app = builder.Build();
        var model = app.Services.GetRequiredService<DistributedApplicationModel>();
        var act = () => app.Services.GetRequiredService<IDistributedApplicationEventing>()
            .PublishAsync(new BeforeStartEvent(app.Services, model));

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Db2SetupHealthCheck_ReportsUnhealthyUntilReadyMessage()
    {
        var builder = DistributedApplication.CreateBuilder(["--publisher=manifest"]);
        var db2 = builder.AddDb2("db2", database: "ORDERS").AcceptLicense();

        using var app = builder.Build();
        var logs = app.Services.GetRequiredService<ResourceLoggerService>();
        var healthCheck = new Db2SetupHealthCheck(logs, db2.Resource);

        var first = await healthCheck.CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);
        first.Status.Should().Be(HealthStatus.Unhealthy);

        // Call again while setup is still running (_setup != null && !_setup.IsFaulted).
        var second = await healthCheck.CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);
        second.Status.Should().Be(HealthStatus.Unhealthy);

        // Non-matching log line followed by ready message.
        var logger = logs.GetLogger(db2.Resource);
        LogMessage(logger, "Starting Db2 instance...", null);
        LogMessage(logger, Db2SetupHealthCheck.READY_MESSAGE, null);

        var result = await WaitForStatusAsync(healthCheck, HealthStatus.Healthy, TestContext.Current.CancellationToken);
        result.Status.Should().Be(HealthStatus.Healthy);
    }

    [Fact]
    public async Task Db2SetupHealthCheck_WhenLogsEndEarly_RestartsWatcherOnNextCheck()
    {
        var builder = DistributedApplication.CreateBuilder();
        var db2 = builder.AddDb2("db2", database: "ORDERS").AcceptLicense();

        using var app = builder.Build();
        var logs = app.Services.GetRequiredService<ResourceLoggerService>();
        var healthCheck = new Db2SetupHealthCheck(logs, db2.Resource);

        var first = await healthCheck.CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);
        first.Status.Should().Be(HealthStatus.Unhealthy);

        logs.Complete(db2.Resource);

        // Give the background log watcher a moment to observe stream completion and fault.
        await Task.Delay(50, TestContext.Current.CancellationToken);

        var afterFault = await healthCheck.CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);
        afterFault.Status.Should().Be(HealthStatus.Unhealthy);
    }

    [Fact]
    public void WithDataVolume_WithReference_ResourceProperties_AndHealthCheckFactory_WorkCorrectly()
    {
        var builder = DistributedApplication.CreateBuilder([]);
        var project = builder.AddTestProject("api");
        var db2 = builder.AddDb2("db2", database: "ORDERS")
            .AcceptLicense()
            .WithDataVolume("db2-data");

        db2.Resource.TcpEndpoint.EndpointName.Should().Be("tcp");
        db2.Resource.ConnectionStringExpression.ValueExpression.Should().Contain("Database=ORDERS");
        db2.Resource.Annotations.OfType<ContainerMountAnnotation>()
            .Should().ContainSingle(m => m.Source == "db2-data" && m.Target == "/database");

        var act = () => project.WithReference(db2);
        act.Should().NotThrow();

        using var app = builder.Build();
        var options = app.Services.GetRequiredService<IOptions<HealthCheckServiceOptions>>();
        var registration = options.Value.Registrations.Single(r => r.Name == "db2_db2");

        var instance1 = registration.Factory(app.Services);
        var instance2 = registration.Factory(app.Services);
        instance1.Should().BeSameAs(instance2);
    }

    private static async Task<HealthCheckResult> WaitForStatusAsync(
        Db2SetupHealthCheck check, HealthStatus expected, CancellationToken cancellationToken)
    {
        var deadline = DateTime.UtcNow.AddSeconds(2);
        while (DateTime.UtcNow < deadline)
        {
            var status = await check.CheckHealthAsync(new HealthCheckContext(), cancellationToken);
            if (status.Status == expected)
                return status;

            await Task.Delay(20, cancellationToken);
        }

        return await check.CheckHealthAsync(new HealthCheckContext(), cancellationToken);
    }
}
