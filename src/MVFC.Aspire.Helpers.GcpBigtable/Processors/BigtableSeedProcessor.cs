namespace MVFC.Aspire.Helpers.GcpBigtable.Processors;

/// <summary>Writes bounded seed batches using stable cell timestamps.</summary>
internal static class BigtableSeedProcessor
{
    /// <summary>Applies all seeds and propagates per-entry failures from the SDK.</summary>
    internal static async Task SeedAsync(IReadOnlyList<BigtableSeed> seeds, BigtableClient client, CancellationToken cancellationToken)
    {
        foreach (var seed in seeds)
        {
            var table = TableName.FromProjectInstanceTable(seed.ProjectId, seed.InstanceId, seed.TableId);
            foreach (var batch in seed.Rows.Where(row => row.Cells.Count > 0).Chunk(BigtableDefaults.SEED_BATCH_SIZE))
            {
                var mutations = batch.Select(row => Mutations.CreateEntry(row.Key,
                    row.Cells.Select(cell => Mutations.SetCell(cell.Family, cell.Qualifier, cell.Value,
                        new BigtableVersion(cell.TimestampMicros / 1000))).ToArray())).ToArray();

                var response = await client.MutateRowsAsync(table, mutations, CallSettings.FromCancellationToken(cancellationToken)).ConfigureAwait(false);
                var failure = response.Entries.Select(entry => entry.Status).FirstOrDefault(status => status.Code != 0);
                if (failure is not null)
                    throw new RpcException(new Status((StatusCode)failure.Code, failure.Message));
            }
        }
    }
}
