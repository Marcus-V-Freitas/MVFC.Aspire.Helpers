namespace MVFC.Aspire.Helpers.GcpBigtable;

/// <summary>
/// Fluently configures seed cells for a Bigtable row.
/// </summary>
public sealed class BigtableSeedRowBuilder
{
    private readonly ByteString _key;
    private readonly List<BigtableSeedCell> _cells = [];

    internal BigtableSeedRowBuilder(ByteString key)
    {
        _key = key;
    }

    /// <summary>
    /// Adds a seed cell with UTF-8 encoded qualifier and value.
    /// </summary>
    /// <param name="family">Declared column family.</param>
    /// <param name="qualifier">Column qualifier encoded as UTF-8 (empty string is supported).</param>
    /// <param name="value">Cell value encoded as UTF-8 (empty string is supported).</param>
    /// <param name="timestampMicros">Unix timestamp in microseconds. Default: zero.</param>
    public BigtableSeedRowBuilder WithCell(
        string family,
        string qualifier,
        string value,
        long timestampMicros = 0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(family);
        ArgumentNullException.ThrowIfNull(qualifier);
        ArgumentNullException.ThrowIfNull(value);

        return WithCell(family, ByteString.CopyFromUtf8(qualifier), ByteString.CopyFromUtf8(value), timestampMicros);
    }

    /// <summary>
    /// Adds a seed cell with binary qualifier and value.
    /// </summary>
    /// <param name="family">Declared column family.</param>
    /// <param name="qualifier">Binary column qualifier (empty is supported).</param>
    /// <param name="value">Binary cell value (empty is supported).</param>
    /// <param name="timestampMicros">Unix timestamp in microseconds. Default: zero.</param>
    public BigtableSeedRowBuilder WithCell(
        string family,
        ByteString qualifier,
        ByteString value,
        long timestampMicros = 0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(family);
        ArgumentNullException.ThrowIfNull(qualifier);
        ArgumentNullException.ThrowIfNull(value);

        _cells.Add(new BigtableSeedCell(family, qualifier, value, timestampMicros));
        return this;
    }

    internal BigtableSeedRow Build() => new(_key, _cells);
}
