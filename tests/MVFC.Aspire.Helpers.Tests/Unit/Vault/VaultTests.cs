using System.Net.Http;
using System.Text.Json;

namespace MVFC.Aspire.Helpers.Tests.Unit.Vault;

public sealed class VaultTests
{
    [Fact]
    public void AddVault_RegistersResourceAndRootTokenParameter()
    {
        var builder = DistributedApplication.CreateBuilder();

        var vault = builder.AddVault("vault")
            .WithSecret("orders/api", new { ApiKey = "dev-key" })
            .WithPolicy("orders-read", """path "secret/data/orders/*" { capabilities = ["read"] }""")
            .WithAppRole("orders-api", "orders-read");

        vault.Resource.Secrets.Should().ContainKey("orders/api");
        vault.Resource.Policies.Should().ContainKey("orders-read");
        vault.Resource.AppRoles.Should().ContainKey("orders-api");
        vault.Resource.RootToken.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void WithVaultAppRole_WhenRoleNotDeclared_ThrowsArgumentException()
    {
        var builder = DistributedApplication.CreateBuilder();
        var vault = builder.AddVault("vault");
        var consumer = builder.AddContainer("api", "nginx");

        var act = () => consumer.WithVaultAppRole(vault, "missing-role");

        act.Should().Throw<ArgumentException>()
            .WithMessage("*missing-role*");
    }

    [Fact]
    public async Task WithVaultAppRole_InjectsAppRoleCredentialsWithoutRootToken()
    {
        var builder = DistributedApplication.CreateBuilder();
        var vault = builder.AddVault("vault")
            .WithAppRole("orders-api", "orders-read");
        var consumer = builder.AddContainer("api", "nginx")
            .WithVaultAppRole(vault, "orders-api");

        var role = vault.Resource.AppRoles["orders-api"];
        var env = consumer.Resource.Annotations.OfType<EnvironmentCallbackAnnotation>().ToList();
        var vars = new Dictionary<string, object>();
        var context = new EnvironmentCallbackContext(new DistributedApplicationExecutionContext(DistributedApplicationOperation.Run), vars);
        foreach (var annotation in env)
            await annotation.Callback(context);

        vars.Should().ContainKey("VAULT_ADDR");
        vars["VAULT_ROLE_ID"].Should().Be(role.RoleId);
        vars["VAULT_SECRET_ID"].Should().Be(role.SecretId);
        vars.Values.Should().NotContain(vault.Resource.RootToken);
    }

    [Fact]
    public async Task InitializeAsync_PostsInOrderAndPreservesSecretKeyCasing()
    {
        var builder = DistributedApplication.CreateBuilder();
        var vault = builder.AddVault("vault")
            .WithPolicy("orders-read", "path \"secret/data/orders/*\" { capabilities = [\"read\"] }")
            .WithAppRole("orders-api", "orders-read")
            .WithSecret("/orders/api/", new { ApiKey = "dev-key" });

        var calls = new List<(HttpMethod Method, string Path, string? Body)>();
        using var handler = new FakeHandler(async request =>
        {
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync();
            calls.Add((request.Method, request.RequestUri!.PathAndQuery, body));

            if (request.RequestUri.PathAndQuery == "/v1/sys/auth")
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{}") };

            return new HttpResponseMessage(HttpStatusCode.NoContent);
        });
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:8200/") };

        await VaultInitializer.InitializeAsync(vault.Resource, client, CancellationToken.None);

        calls.Select(c => c.Path).Should().ContainInOrder(
            "/v1/sys/policies/acl/orders-read",
            "/v1/sys/auth",
            "/v1/sys/auth/approle",
            "/v1/auth/approle/role/orders-api",
            "/v1/auth/approle/role/orders-api/role-id",
            "/v1/auth/approle/role/orders-api/custom-secret-id",
            "/v1/secret/data/orders/api");

        var secretBody = calls.Last().Body!;
        using var doc = JsonDocument.Parse(secretBody);
        doc.RootElement.GetProperty("data").TryGetProperty("ApiKey", out var apiKey).Should().BeTrue();
        apiKey.GetString().Should().Be("dev-key");
    }

    [Fact]
    public async Task InitializeAsync_WhenAppRoleAlreadyMounted_SkipsMount()
    {
        var builder = DistributedApplication.CreateBuilder();
        var vault = builder.AddVault("vault")
            .WithAppRole("orders-api", "orders-read");

        var paths = new List<string>();
        using var handler = new FakeHandler(request =>
        {
            paths.Add(request.RequestUri!.PathAndQuery);
            if (request.RequestUri.PathAndQuery == "/v1/sys/auth")
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"approle/\":{}}") });

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent));
        });
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:8200/") };

        await VaultInitializer.InitializeAsync(vault.Resource, client, CancellationToken.None);

        paths.Should().NotContain("/v1/sys/auth/approle");
    }

    [Fact]
    public async Task InitializeAsync_WhenVaultReturnsError_ThrowsWithoutLeakingPayload()
    {
        var builder = DistributedApplication.CreateBuilder();
        var vault = builder.AddVault("vault")
            .WithSecret("orders/api", new { ApiKey = "super-secret-value" });

        using var handler = new FakeHandler(_ =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)));
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:8200/") };

        var act = () => VaultInitializer.InitializeAsync(vault.Resource, client, CancellationToken.None);

        (await act.Should().ThrowAsync<HttpRequestException>())
            .WithMessage("*v1/secret/data/orders/api*500*")
            .And.Message.Should().NotContain("super-secret-value");
    }

    [Fact]
    public void WithReference_AddsConnectionReferenceToProject()
    {
        var builder = DistributedApplication.CreateBuilder([]);
        var project = builder.AddTestProject("api");
        var vault = builder.AddVault("vault");

        var act = () => project.WithReference(vault);

        act.Should().NotThrow();
    }

    [Fact]
    public async Task AddVault_OnResourceReady_InitializesAgainstEndpoint()
    {
        using var listener = new HttpListener();
        var port = GetFreePort();
        var prefix = $"http://127.0.0.1:{port}/";
        listener.Prefixes.Add(prefix);
        listener.Start();

        var receivedPaths = new List<string>();
        var serverTask = Task.Run(async () =>
        {
            var context = await listener.GetContextAsync();
            receivedPaths.Add(context.Request.Url!.AbsolutePath);
            context.Response.StatusCode = 204;
            context.Response.Close();
        }, TestContext.Current.CancellationToken);

        var builder = DistributedApplication.CreateBuilder(["--publisher=manifest"]);
        var vault = builder.AddVault("vault", port: port)
            .WithSecret("orders/api", new { ApiKey = "dev-key" });

        vault.Resource.Annotations.OfType<EndpointAnnotation>()
            .Single(e => e.Name == VaultResource.HTTP_ENDPOINT_NAME)
            .AllocatedEndpoint = new AllocatedEndpoint(
                vault.Resource.Annotations.OfType<EndpointAnnotation>().Single(e => e.Name == VaultResource.HTTP_ENDPOINT_NAME),
                "127.0.0.1",
                port);

        using var app = builder.Build();
        var model = app.Services.GetRequiredService<DistributedApplicationModel>();
        await app.Services.GetRequiredService<IDistributedApplicationEventing>()
            .PublishAsync(new ResourceReadyEvent(vault.Resource, app.Services), TestContext.Current.CancellationToken);

        await serverTask;
        receivedPaths.Should().ContainSingle().Which.Should().Be("/v1/secret/data/orders/api");
        model.Resources.Should().Contain(vault.Resource);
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
