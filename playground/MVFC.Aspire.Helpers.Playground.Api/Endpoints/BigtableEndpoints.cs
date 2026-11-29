namespace MVFC.Aspire.Helpers.Playground.Api.Endpoints;

/// <summary>Exposes the playground's UTF-8 Bigtable examples.</summary>
public static class BigtableEndpoints
{
    /// <summary>Maps protocol readiness, bounded reads and row mutations.</summary>
    public static void MapBigtableEndpoints(this IEndpointRouteBuilder apiGroup)
    {
        apiGroup.MapGet("/bigtable", async (BigtableService service, CancellationToken ct) =>
        {
            await service.ReadAsync("health-probe", ct).ConfigureAwait(false);
            return Results.Ok(new { status = "Bigtable emulador OK" });
        });

        apiGroup.MapGet("/bigtable/rows", async (BigtableService service, CancellationToken ct, string? prefix = null, int limit = 50) =>
        {
            if (limit is < 1 or > 100)
                return Results.BadRequest("Limit must be between 1 and 100.");

            return Results.Ok(await service.ListAsync(prefix, limit, ct).ConfigureAwait(false));
        });

        apiGroup.MapGet("/bigtable/rows/{key}", async (string key, BigtableService service, CancellationToken ct) =>
        {
            var row = await service.ReadAsync(key, ct).ConfigureAwait(false);
            return row is null ? Results.NotFound() : Results.Ok(row);
        });

        apiGroup.MapPut("/bigtable/rows/{key}", async (string key, BigtableRowRequest request, BigtableService service, CancellationToken ct) =>
        {
            if (request.Value is null)
                return Results.BadRequest("Value is required.");

            await service.WriteAsync(key, request.Value, ct).ConfigureAwait(false);
            return Results.NoContent();
        });

        apiGroup.MapDelete("/bigtable/rows/{key}", async (string key, BigtableService service, CancellationToken ct) =>
        {
            await service.DeleteAsync(key, ct).ConfigureAwait(false);
            return Results.NoContent();
        });
    }
}
