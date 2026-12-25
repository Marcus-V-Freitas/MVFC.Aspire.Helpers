namespace MVFC.Aspire.Helpers.Playground.Api.Endpoints;

public static class PubSubEndpoints
{
    public static void MapPubSubEndpoints(this IEndpointRouteBuilder apiGroup) 
    {
        apiGroup.MapGet("/pub-sub-enter", async (IMessagePublisher messagePublisher, string? type = null) => 
        {
            Dictionary<string, string>? attributes = string.IsNullOrWhiteSpace(type)
                ? null
                : new Dictionary<string, string> { ["type"] = type };

            await messagePublisher.PublishAsync("test-topic", "ola mundo", attributes).ConfigureAwait(false);

            return Results.Ok();
        });

        apiGroup.MapPost("/pub-sub-exit", async (HttpRequest request) =>
        {
            using var reader = new StreamReader(request.Body);
            var body = await reader.ReadToEndAsync().ConfigureAwait(false);

            return Results.Ok(body);
        });
    }
}
