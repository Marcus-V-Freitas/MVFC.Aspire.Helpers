namespace MVFC.Aspire.Helpers.GcpBigtable;

/// <summary>
/// Fluently configures tables and seed data for a Bigtable project and logical instance.
/// </summary>
public sealed class BigtableInstanceConfigBuilder
{
    private readonly string _projectId;
    private readonly string _instanceId;
    private readonly List<BigtableTableConfig> _tables = [];
    private readonly List<BigtableSeed> _seeds = [];

    internal BigtableInstanceConfigBuilder(string projectId, string instanceId)
    {
        _projectId = projectId;
        _instanceId = instanceId;
    }

    /// <summary>
    /// Declares a table under this project and instance, optionally configuring column families and seed rows.
    /// </summary>
    /// <param name="tableId">Table identifier.</param>
    /// <param name="configure">Optional callback to declare column families and seed rows.</param>
    public BigtableInstanceConfigBuilder WithTable(
        string tableId,
        Action<BigtableTableConfigBuilder>? configure = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tableId);

        var tableBuilder = new BigtableTableConfigBuilder(tableId);
        configure?.Invoke(tableBuilder);
        var (table, rows) = tableBuilder.Build();

        _tables.Add(table);
        if (rows.Count > 0)
            _seeds.Add(new BigtableSeed(_projectId, _instanceId, tableId, rows));

        return this;
    }

    internal (BigtableConfig Config, IReadOnlyList<BigtableSeed> Seeds) Build() =>
        (new BigtableConfig(_projectId, _instanceId, _tables), _seeds);
}
