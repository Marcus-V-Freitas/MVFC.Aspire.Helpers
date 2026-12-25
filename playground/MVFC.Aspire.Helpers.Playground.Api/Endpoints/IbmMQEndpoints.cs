using System.Collections;
using System.Data.Common;
using System.Globalization;
using IBM.WMQ;

namespace MVFC.Aspire.Helpers.Playground.Api.Endpoints;

public static class IbmMQEndpoints
{
    public sealed record IbmMQMessageRequest(string Message);

    public static void MapIbmMQEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/ibm-mq", (IConfiguration configuration) =>
        {
            var (queueManagerName, properties) = BuildConnectionParameters(configuration);
            using var queueManager = new MQQueueManager(queueManagerName, properties);

            return Results.Ok(new
            {
                Status = "Connected",
                QueueManager = queueManagerName,
                IsConnected = queueManager.IsConnected,
            });
        });

        app.MapPost("/ibm-mq/messages/{queueName}", (string queueName, IbmMQMessageRequest request, IConfiguration configuration) =>
        {
            var (queueManagerName, properties) = BuildConnectionParameters(configuration);
            using var queueManager = new MQQueueManager(queueManagerName, properties);
            using var queue = queueManager.AccessQueue(queueName, MQC.MQOO_OUTPUT | MQC.MQOO_FAIL_IF_QUIESCING);

            var message = new MQMessage
            {
                CharacterSet = MQC.CODESET_UTF,
                Format = MQC.MQFMT_STRING,
            };
            message.WriteString(request.Message);

            queue.Put(message);

            return Results.Ok(new
            {
                Status = "Published",
                Queue = queueName,
                request.Message,
            });
        });

        app.MapGet("/ibm-mq/messages/{queueName}", (string queueName, IConfiguration configuration) =>
        {
            var (queueManagerName, properties) = BuildConnectionParameters(configuration);
            using var queueManager = new MQQueueManager(queueManagerName, properties);
            using var queue = queueManager.AccessQueue(queueName, MQC.MQOO_INPUT_AS_Q_DEF | MQC.MQOO_FAIL_IF_QUIESCING);

            var message = new MQMessage();
            var options = new MQGetMessageOptions
            {
                Options = MQC.MQGMO_WAIT | MQC.MQGMO_FAIL_IF_QUIESCING,
                WaitInterval = 3000,
            };

            try
            {
                queue.Get(message, options);
                var payload = message.ReadString(message.MessageLength);
                return Results.Ok(new { Queue = queueName, Message = payload });
            }
            catch (MQException ex) when (ex.ReasonCode == MQC.MQRC_NO_MSG_AVAILABLE)
            {
                return Results.NoContent();
            }
        });
    }

    private static (string QueueManagerName, Hashtable Properties) BuildConnectionParameters(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("ibm-mq")
            ?? throw new InvalidOperationException("IBM MQ connection string is not configured.");

        var parts = new DbConnectionStringBuilder { ConnectionString = connectionString };
        var properties = new Hashtable
        {
            [MQC.TRANSPORT_PROPERTY] = MQC.TRANSPORT_MQSERIES_MANAGED,
            [MQC.HOST_NAME_PROPERTY] = (string)parts["Host"],
            [MQC.PORT_PROPERTY] = int.Parse((string)parts["Port"], CultureInfo.InvariantCulture),
            [MQC.CHANNEL_PROPERTY] = (string)parts["Channel"],
            [MQC.USER_ID_PROPERTY] = (string)parts["Username"],
            [MQC.PASSWORD_PROPERTY] = (string)parts["Password"],
        };

        return ((string)parts["QueueManager"], properties);
    }
}
