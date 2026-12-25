namespace MVFC.Aspire.Helpers.GcpBigtable;

/// <summary>
/// Fluently configures column families and seed rows for a Bigtable table.
/// </summary>
public sealed class BigtableTableConfigBuilder
{
    private readonly string _tableId;
    private readonly List<string> _columnFamilies = [];
    private readonly List<BigtableSeedRow> _rows = [];

    internal BigtableTableConfigBuilder(string tableId)
    {
        _tableId = tableId;
    }

    /// <summary>
    /// Adds a required column family to the table.
    /// </summary>
    /// <param name="name">Column family identifier.</param>
    public BigtableTableConfigBuilder WithColumnFamily(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        _columnFamilies.Add(name);
        return this;
    }

    /// <summary>
    /// Adds a seed row using a UTF-8 encoded string row key.
    /// </summary>
    /// <param name="key">Row key encoded as UTF-8.</param>
    /// <param name="configure">Optional callback to declare cells for this row.</param>
    public BigtableTableConfigBuilder WithSeedRow(
        string key,
        Action<BigtableSeedRowBuilder>? configure = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        return WithSeedRow(ByteString.CopyFromUtf8(key), configure);
    }

    /// <summary>
    /// Adds a seed row using a binary row key.
    /// </summary>
    /// <param name="key">Binary row key.</param>
    /// <param name="configure">Optional callback to declare cells for this row.</param>
    public BigtableTableConfigBuilder WithSeedRow(
        ByteString key,
        Action<BigtableSeedRowBuilder>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(key);

        var rowBuilder = new BigtableSeedRowBuilder(key);
        configure?.Invoke(rowBuilder);
        _rows.Add(rowBuilder.Build());

        return this;
    }

    internal (BigtableTableConfig Table, IReadOnlyList<BigtableSeedRow> Rows) Build() =>
        (new BigtableTableConfig(_tableId, _columnFamilies), _rows);
}
