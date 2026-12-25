using System.Text;
using SolaceSystems.Solclient.Messaging;

namespace MVFC.Aspire.Helpers.Playground.Api.Endpoints;

public static class SolaceEndpoints
{
    private static readonly Lock InitLock = new();
    private static bool _initialized;

    public sealed record SolaceMessageRequest(string Message);

    public static void MapSolaceEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/solace", (IConfiguration configuration) =>
        {
            EnsureInitialized();
            using var context = ContextFactory.Instance.CreateContext(new ContextProperties(), null);
            using var session = CreateSession(context, configuration);

            return Results.Ok(new
            {
                Status = "Connected",
                Host = configuration.GetConnectionString("solace"),
                IsConnected = session.Connect() == ReturnCode.SOLCLIENT_OK,
            });
        });

        app.MapPost("/solace/messages/{*topic}", (string topic, SolaceMessageRequest request, IConfiguration configuration) =>
        {
            EnsureInitialized();
            using var context = ContextFactory.Instance.CreateContext(new ContextProperties(), null);
            using var session = CreateSession(context, configuration);

            if (session.Connect() != ReturnCode.SOLCLIENT_OK)
                return Results.Problem("Solace connection failed.", statusCode: StatusCodes.Status503ServiceUnavailable);

            using var message = ContextFactory.Instance.CreateMessage();
            message.Destination = ContextFactory.Instance.CreateTopic(topic);
            message.DeliveryMode = MessageDeliveryMode.Persistent;
            message.BinaryAttachment = System.Text.Encoding.UTF8.GetBytes(request.Message);

            var result = session.Send(message);
            if (result != ReturnCode.SOLCLIENT_OK)
                return Results.Problem($"Solace send failed with {result}.", statusCode: StatusCodes.Status503ServiceUnavailable);

            return Results.Ok(new { Status = "Published", Topic = topic, request.Message });
        });

        app.MapGet("/solace/queues/{queueName}", async (string queueName, IConfiguration configuration, CancellationToken cancellationToken) =>
        {
            EnsureInitialized();
            using var context = ContextFactory.Instance.CreateContext(new ContextProperties(), null);
            using var session = CreateSession(context, configuration);

            if (session.Connect() != ReturnCode.SOLCLIENT_OK)
                return Results.Problem("Solace connection failed.", statusCode: StatusCodes.Status503ServiceUnavailable);

            var received = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            using var queue = ContextFactory.Instance.CreateQueue(queueName);
            using var flow = session.CreateFlow(
                new FlowProperties { AckMode = MessageAckMode.ClientAck },
                queue,
                null,
                (sender, args) =>
                {
                    using var msg = args.Message;
                    var text = msg.BinaryAttachment is null ? string.Empty : System.Text.Encoding.UTF8.GetString(msg.BinaryAttachment);
                    ((IFlow)sender!).Ack(msg.ADMessageId);
                    received.TrySetResult(text);
                },
                (_, _) => { });

            flow.Start();

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(3));
            await using var _ = timeoutCts.Token.Register(() => received.TrySetCanceled(timeoutCts.Token));

            try
            {
                var payload = await received.Task.ConfigureAwait(false);
                return Results.Ok(new { Queue = queueName, Message = payload });
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return Results.NoContent();
            }
        });
    }

    private static void EnsureInitialized()
    {
        lock (InitLock)
        {
            if (_initialized)
                return;

            ContextFactory.Instance.Init(new ContextFactoryProperties { SolClientLogLevel = SolLogLevel.Warning });
            _initialized = true;
        }
    }

    private static SolaceSystems.Solclient.Messaging.ISession CreateSession(IContext context, IConfiguration configuration)
    {
        var host = configuration.GetConnectionString("solace")
            ?? throw new InvalidOperationException("Solace connection string is not configured.");

        return context.CreateSession(
            new SessionProperties
            {
                Host = host,
                VPNName = "default",
                UserName = "default",
            },
            (_, args) => args.Message.Dispose(),
            (_, _) => { });
    }
}
