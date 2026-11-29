namespace MVFC.Aspire.Helpers.Playground.Api.Bigtable;

/// <summary>Demonstrates cancellable data operations against the referenced emulator.</summary>
public sealed class BigtableService(BigtableClient client, Microsoft.Extensions.Options.IOptions<BigtableOptions> options)
{
    /// <summary>Column family declared by the AppHost.</summary>
    private const string FAMILY = "profile";

    /// <summary>UTF-8 column qualifier used by the examples.</summary>
    private const string QUALIFIER = "name";

    /// <summary>Configured destination table for all demonstration operations.</summary>
    private readonly BigtableTableName _table = BigtableTableName.FromProjectInstanceTable(
        options.Value.ProjectId, options.Value.InstanceId, options.Value.TableId);

    /// <summary>Reads a row using a single version of each column.</summary>
    public async Task<BigtableRowResponse?> ReadAsync(string key, CancellationToken cancellationToken)
    {
        var row = await client.ReadRowAsync(_table, key, RowFilters.CellsPerColumnLimit(1),
            CallSettings.FromCancellationToken(cancellationToken)).ConfigureAwait(false);
        return row is null ? null : Map(row);
    }

    /// <summary>Reads a bounded set of rows with an optional UTF-8 prefix.</summary>
    public async Task<IReadOnlyList<BigtableRowResponse>> ListAsync(string? prefix, int limit, CancellationToken cancellationToken)
    {
        var rows = string.IsNullOrEmpty(prefix) ? null : RowSet.FromRowRanges(PrefixRange(prefix));
        var stream = client.ReadRows(_table, rows, RowFilters.CellsPerColumnLimit(1), limit,
            CallSettings.FromCancellationToken(cancellationToken));
        var result = new List<BigtableRowResponse>();
        await foreach (var row in stream.WithCancellation(cancellationToken).ConfigureAwait(false))
            result.Add(Map(row));

        return result;
    }

    /// <summary>Writes a deterministic cell version, replacing previous demo values.</summary>
    public async Task WriteAsync(string key, string value, CancellationToken cancellationToken)
    {
        await client.MutateRowAsync(_table, key, [Mutations.SetCell(FAMILY, QUALIFIER, value, new BigtableVersion(0))],
            CallSettings.FromCancellationToken(cancellationToken)).ConfigureAwait(false);
    }

    /// <summary>Deletes only the requested demonstration row.</summary>
    public async Task DeleteAsync(string key, CancellationToken cancellationToken)
    {
        await client.MutateRowAsync(_table, key, [Mutations.DeleteFromRow()],
            CallSettings.FromCancellationToken(cancellationToken)).ConfigureAwait(false);
    }

    /// <summary>Builds an exclusive binary upper bound for a UTF-8 prefix.</summary>
    private static RowRange PrefixRange(string prefix)
    {
        var end = System.Text.Encoding.UTF8.GetBytes(prefix);
        end[^1]++;
        return RowRange.ClosedOpen(ByteString.CopyFromUtf8(prefix), ByteString.CopyFrom(end));
    }

    /// <summary>Converts the demonstration UTF-8 cell without assuming all columns exist.</summary>
    private static BigtableRowResponse Map(Row row)
    {
        var column = row.Families.FirstOrDefault(family => string.Equals(family.Name, FAMILY, StringComparison.Ordinal))?
            .Columns.FirstOrDefault(candidate => candidate.Qualifier.Equals(ByteString.CopyFromUtf8(QUALIFIER)));
        return new(row.Key.ToStringUtf8(), column?.Cells.FirstOrDefault()?.Value.ToStringUtf8() ?? string.Empty);
    }
}
