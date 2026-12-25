using System.Globalization;
using IBM.Data.Db2;

namespace MVFC.Aspire.Helpers.Playground.Api.Endpoints;

public static class Db2Endpoints
{
    public sealed record Db2OrderRequest(string Name);

    public sealed record Db2OrderResponse(string Id, string Name);

    public static void MapDb2Endpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/db2", async (IConfiguration configuration, CancellationToken cancellationToken) =>
        {
            var connectionString = configuration.GetConnectionString("db2")
                ?? throw new InvalidOperationException("Db2 connection string is not configured.");

            await using var connection = new DB2Connection(connectionString);
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT 1 FROM SYSIBM.SYSDUMMY1";
            var result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);

            return Results.Ok(new { ping = result, status = "Db2 OK" });
        });

        app.MapPost("/db2/orders", async (Db2OrderRequest request, IConfiguration configuration, CancellationToken cancellationToken) =>
        {
            var connectionString = configuration.GetConnectionString("db2")
                ?? throw new InvalidOperationException("Db2 connection string is not configured.");

            await using var connection = new DB2Connection(connectionString);
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            await EnsureOrdersTableAsync(connection, cancellationToken).ConfigureAwait(false);

            var id = Guid.NewGuid().ToString("D");
            await using var command = connection.CreateCommand();
            command.CommandText = "INSERT INTO ORDERS (ORDER_ID, NAME) VALUES (?, ?)";
            command.Parameters.Add(new DB2Parameter("@id", id));
            command.Parameters.Add(new DB2Parameter("@name", request.Name));
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

            return Results.Created($"/api/db2/orders/{id}", new Db2OrderResponse(id, request.Name));
        });

        app.MapGet("/db2/orders", async (IConfiguration configuration, CancellationToken cancellationToken) =>
        {
            var connectionString = configuration.GetConnectionString("db2")
                ?? throw new InvalidOperationException("Db2 connection string is not configured.");

            await using var connection = new DB2Connection(connectionString);
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            await EnsureOrdersTableAsync(connection, cancellationToken).ConfigureAwait(false);

            var orders = new List<Db2OrderResponse>();
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT ORDER_ID, NAME FROM ORDERS";
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);

            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                orders.Add(new Db2OrderResponse(reader.GetString(0), reader.GetString(1)));

            return Results.Ok(orders);
        });
    }

    private static async Task EnsureOrdersTableAsync(DB2Connection connection, CancellationToken cancellationToken)
    {
        await using var check = connection.CreateCommand();
        check.CommandText = "SELECT COUNT(*) FROM SYSCAT.TABLES WHERE TABNAME = 'ORDERS' AND TABSCHEMA = CURRENT SCHEMA";
        var count = Convert.ToInt32(await check.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), CultureInfo.InvariantCulture);

        if (count > 0)
            return;

        await using var create = connection.CreateCommand();
        create.CommandText = "CREATE TABLE ORDERS (ORDER_ID VARCHAR(36) NOT NULL PRIMARY KEY, NAME VARCHAR(256) NOT NULL)";
        await create.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}
