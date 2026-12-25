namespace MVFC.Aspire.Helpers.Playground.Api.Endpoints;

public static class DefaultEndpoints
{
    public static void MapAllEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapApigeeEndpoints();

        var apiGroup = app.MapGroup("/api");

        apiGroup.MapFirestoreEndpoints();
        apiGroup.MapCloudStorageEndpoints();
        apiGroup.MapMongoEndpoints();
        apiGroup.MapPubSubEndpoints();
        apiGroup.MapMailpitEndpoints();
        apiGroup.MapWireMockEndpoints();
        apiGroup.MapRedisEndpoints();
        apiGroup.MapRabbitMQEndpoints();
        apiGroup.MapGotenbergEndpoints();
        apiGroup.MapKeycloakEndpoints();
        apiGroup.MapSpannerEndpoints();
        apiGroup.MapBigQueryEndpoints();
        apiGroup.MapBigtableEndpoints();
        apiGroup.MapVaultEndpoints();
        apiGroup.MapIbmMQEndpoints();
        apiGroup.MapSolaceEndpoints();
        apiGroup.MapDb2Endpoints();
    }
}
