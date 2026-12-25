namespace MVFC.Aspire.Helpers.Tests.Unit.IbmMQ;

public sealed class IbmMQTests
{
    [Fact]
    public void MqscBuilder_GeneratesDefinitionsAuthrecAndBackout()
    {
        var queues = new[]
        {
            new IbmMQQueueConfig("ORDERS.IN", BackoutQueue: "ORDERS.BACKOUT", BackoutThreshold: 3),
            new IbmMQQueueConfig("ORDERS.OUT"),
        };

        var script = MqscBuilder.Build(queues);

        script.Should().Contain("DEFINE QLOCAL('ORDERS.IN') REPLACE");
        script.Should().Contain("SET AUTHREC PROFILE('ORDERS.IN') OBJTYPE(QUEUE) GROUP('mqclient') AUTHADD(PUT,GET,INQ,BROWSE)");
        script.Should().Contain("SET AUTHREC PROFILE('ORDERS.IN') OBJTYPE(QUEUE) PRINCIPAL('app') AUTHADD(PUT,GET,INQ,BROWSE)");
        script.Should().Contain("DEFINE QLOCAL('ORDERS.OUT') REPLACE");
        script.Should().Contain("DEFINE QLOCAL('ORDERS.BACKOUT') REPLACE");
        script.Should().Contain("ALTER QLOCAL('ORDERS.IN') BOQNAME('ORDERS.BACKOUT') BOTHRESH(3)");
    }

    [Theory]
    [InlineData("")]
    [InlineData("BAD;NAME")]
    [InlineData("QUEUE'INJECTION")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    public void MqscBuilder_WithInvalidQueueName_ThrowsArgumentException(string name)
    {
        var act = () => MqscBuilder.Build([new IbmMQQueueConfig(name)]);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void MqscBuilder_WithZeroBackoutThreshold_ThrowsArgumentException()
    {
        var act = () => MqscBuilder.Build([new IbmMQQueueConfig("ORDERS.IN", BackoutQueue: "ORDERS.BACKOUT", BackoutThreshold: 0)]);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public async Task AddIbmMQ_WithoutAcceptLicense_ThrowsOnBeforeStart()
    {
        var builder = DistributedApplication.CreateBuilder(["--publisher=manifest"]);
        builder.AddIbmMQ("mq");

        using var app = builder.Build();
        var model = app.Services.GetRequiredService<DistributedApplicationModel>();
        var act = () => app.Services.GetRequiredService<IDistributedApplicationEventing>()
            .PublishAsync(new BeforeStartEvent(app.Services, model), TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*AcceptLicense()*");
    }

    [Fact]
    public async Task AddIbmMQ_WithAcceptLicenseAndCredentials_PassesBeforeStart()
    {
        var builder = DistributedApplication.CreateBuilder(["--publisher=manifest"]);
        var mq = builder.AddIbmMQ("mq")
            .AcceptLicense()
            .WithCredentials("custom-pwd")
            .WithQueues(new IbmMQQueueConfig("ORDERS.IN"));

        mq.Resource.LicenseAccepted.Should().BeTrue();
        mq.Resource.Password.Should().Be("custom-pwd");

        using var app = builder.Build();
        var model = app.Services.GetRequiredService<DistributedApplicationModel>();
        await app.Services.GetRequiredService<IDistributedApplicationEventing>()
            .PublishAsync(new BeforeStartEvent(app.Services, model), TestContext.Current.CancellationToken);

        mq.Resource.Annotations.OfType<ContainerFileSystemCallbackAnnotation>().Should().NotBeEmpty();
    }

    [Fact]
    public void WithDataVolume_WithReference_AndResourceProperties_WorkCorrectly()
    {
        var builder = DistributedApplication.CreateBuilder([]);
        var project = builder.AddTestProject("api");
        var mq = builder.AddIbmMQ("mq", queueManager: "QM1")
            .WithDataVolume("mq-data");

        mq.Resource.MqEndpoint.EndpointName.Should().Be("mq");
        mq.Resource.ConnectionStringExpression.ValueExpression.Should().Contain("QueueManager=QM1");
        mq.Resource.Annotations.OfType<ContainerMountAnnotation>()
            .Should().ContainSingle(m => m.Source == "mq-data" && m.Target == "/mnt/mqm");

        var act = () => project.WithReference(mq);
        act.Should().NotThrow();
    }
}
