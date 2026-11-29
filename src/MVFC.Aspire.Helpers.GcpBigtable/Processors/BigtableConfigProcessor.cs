namespace MVFC.Aspire.Helpers.GcpBigtable.Processors;

/// <summary>Reconciles declared tables and families without deleting existing data.</summary>
internal static class BigtableConfigProcessor
{
    /// <summary>Creates missing tables, tolerates creation races and adds missing families.</summary>
    internal static async Task ConfigureAsync(Dictionary<TableName, HashSet<string>> tables,
        BigtableTableAdminClient client, CancellationToken cancellationToken)
    {
        foreach (var (name, families) in tables)
        {
            var table = await GetOrCreateTableAsync(name, families, client, cancellationToken).ConfigureAwait(false);
            var request = new ModifyColumnFamiliesRequest { TableName = name };
            foreach (var family in families.Where(family => !table.ColumnFamilies.ContainsKey(family)))
            {
                request.Modifications.Add(new ModifyColumnFamiliesRequest.Types.Modification
                {
                    Id = family,
                    Create = new ColumnFamily(),
                });
            }

            if (request.Modifications.Count > 0)
                await client.ModifyColumnFamiliesAsync(request, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Reuses an existing table or creates it with its initial families.</summary>
    private static async Task<Table> GetOrCreateTableAsync(TableName name, HashSet<string> families,
        BigtableTableAdminClient client, CancellationToken cancellationToken)
    {
        try
        {
            return await client.GetTableAsync(name, cancellationToken).ConfigureAwait(false);
        }
        catch (RpcException exception) when (exception.StatusCode == StatusCode.NotFound)
        {
            var table = new Table();
            foreach (var family in families)
                table.ColumnFamilies.Add(family, new ColumnFamily());

            try
            {
                return await client.CreateTableAsync(new CreateTableRequest
                {
                    ParentAsInstanceName = InstanceName.FromProjectInstance(name.ProjectId, name.InstanceId),
                    TableId = name.TableId,
                    Table = table,
                }, cancellationToken).ConfigureAwait(false);
            }
            catch (RpcException race) when (race.StatusCode == StatusCode.AlreadyExists)
            {
                return await client.GetTableAsync(name, cancellationToken).ConfigureAwait(false);
            }
        }
    }
}
