using System.Net.Http;

namespace MVFC.Aspire.Helpers.Tests.Unit.Solace;

public sealed class SolaceTests
{
    [Fact]
    public void AddSolace_ConfiguresSystemRequirementsAndCredentials()
    {
        var builder = DistributedApplication.CreateBuilder();
        var solace = builder.AddSolace("solace")
            .WithCredentials("secret-admin")
            .WithQueues(new SolaceQueueConfig("orders-in", "orders/>"));

        solace.Resource.Password.Should().Be("secret-admin");
        solace.Resource.Queues.Should().ContainSingle(q => q.Name == "orders-in");

        var args = solace.Resource.Annotations.OfType<ContainerRuntimeArgsCallbackAnnotation>().ToList();
        args.Should().NotBeEmpty();
    }

    [Fact]
    public async Task InitializeAsync_CreatesQueuesAndSubscriptionsWithBasicAuth()
    {
        var builder = DistributedApplication.CreateBuilder();
        var solace = builder.AddSolace("solace")
            .WithCredentials("admin-pwd")
            .WithQueues(new SolaceQueueConfig("orders-in", "orders/>"));

        var calls = new List<(string? AuthScheme, string Path)>();
        using var handler = new FakeHandler(request =>
        {
            calls.Add((request.Headers.Authorization?.Scheme, request.RequestUri!.PathAndQuery));
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        });
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:8080/") };

        await SolaceInitializer.InitializeAsync(solace.Resource, client, CancellationToken.None);

        calls.Should().HaveCount(2);
        calls[0].AuthScheme.Should().Be("Basic");
        calls[0].Path.Should().Be("/SEMP/v2/config/msgVpns/default/queues");
        calls[1].Path.Should().Be("/SEMP/v2/config/msgVpns/default/queues/orders-in/subscriptions");
    }

    [Fact]
    public async Task InitializeAsync_WhenAlreadyExists_SucceedsIdempotently()
    {
        var builder = DistributedApplication.CreateBuilder();
        var solace = builder.AddSolace("solace")
            .WithQueues(new SolaceQueueConfig("orders-in"));

        using var handler = new FakeHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = new StringContent("""{"meta":{"error":{"status":"ALREADY_EXISTS"}}}"""),
        }));
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:8080/") };

        var act = () => SolaceInitializer.InitializeAsync(solace.Resource, client, CancellationToken.None);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task InitializeAsync_WhenRealBadRequest_ThrowsHttpRequestException()
    {
        var builder = DistributedApplication.CreateBuilder();
        var solace = builder.AddSolace("solace")
            .WithQueues(new SolaceQueueConfig("orders-in"));

        using var handler = new FakeHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = new StringContent("""{"meta":{"error":{"status":"INVALID_PARAMETER"}}}"""),
        }));
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:8080/") };

        var act = () => SolaceInitializer.InitializeAsync(solace.Resource, client, CancellationToken.None);

        await act.Should().ThrowAsync<HttpRequestException>()
            .WithMessage("*INVALID_PARAMETER*");
    }

    [Fact]
    public void WithDataVolume_WithReference_AndResourceProperties_WorkCorrectly()
    {
        var builder = DistributedApplication.CreateBuilder([]);
        var project = builder.AddTestProject("api");
        var solace = builder.AddSolace("solace")
            .WithDataVolume("solace-data");

        solace.Resource.SmfEndpoint.EndpointName.Should().Be("smf");
        solace.Resource.SempEndpoint.EndpointName.Should().Be("semp");
        solace.Resource.ConnectionStringExpression.ValueExpression.Should().Contain("tcp://");
        solace.Resource.Annotations.OfType<ContainerMountAnnotation>()
            .Should().ContainSingle(m => m.Source == "solace-data" && m.Target == "/var/lib/solace");

        var act = () => project.WithReference(solace);
        act.Should().NotThrow();
    }

    [Fact]
    public async Task AddSolace_OnResourceReady_InitializesAgainstSempEndpoint()
    {
        using var listener = new HttpListener();
        var port = GetFreePort();
        listener.Prefixes.Add($"http://127.0.0.1:{port}/");
        listener.Start();

        var receivedPaths = new List<string>();
        var serverTask = Task.Run(async () =>
        {
            var context = await listener.GetContextAsync();
            receivedPaths.Add(context.Request.Url!.AbsolutePath);
            context.Response.StatusCode = 200;
            context.Response.Close();
        }, TestContext.Current.CancellationToken);

        var builder = DistributedApplication.CreateBuilder(["--publisher=manifest"]);
        var solace = builder.AddSolace("solace", sempPort: port)
            .WithQueues(new SolaceQueueConfig("orders-in"));

        var sempAnnotation = solace.Resource.Annotations.OfType<EndpointAnnotation>()
            .Single(e => e.Name == SolaceResource.SEMP_ENDPOINT_NAME);
        sempAnnotation.AllocatedEndpoint = new AllocatedEndpoint(sempAnnotation, "127.0.0.1", port);

        using var app = builder.Build();
        await app.Services.GetRequiredService<IDistributedApplicationEventing>()
            .PublishAsync(new ResourceReadyEvent(solace.Resource, app.Services), TestContext.Current.CancellationToken);

        await serverTask;
        receivedPaths.Should().ContainSingle().Which.Should().Be("/SEMP/v2/config/msgVpns/default/queues");
    }

    private static int GetFreePort()
    {
        using var socket = new TcpListener(IPAddress.Loopback, 0);
        socket.Start();
        return ((IPEndPoint)socket.LocalEndpoint).Port;
    }

    private sealed class FakeHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => respond(request);
    }
}
