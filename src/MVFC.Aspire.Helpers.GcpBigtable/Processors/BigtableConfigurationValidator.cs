namespace MVFC.Aspire.Helpers.GcpBigtable.Processors;

/// <summary>Validates the complete declaration before any remote mutation.</summary>
internal static class BigtableConfigurationValidator
{
    /// <summary>Coalesces additive table declarations and validates seed destinations and cell identities.</summary>
    internal static Dictionary<TableName, HashSet<string>> GetTables(
        IReadOnlyList<BigtableConfig> configs, IReadOnlyList<BigtableSeed> seeds)
    {
        var tables = new Dictionary<TableName, HashSet<string>>();
        foreach (var config in configs)
        {
            if (config is null)
                throw new ArgumentException("Table configurations cannot contain null entries.", nameof(configs));
            ValidateIdentifier(config.ProjectId);
            ValidateIdentifier(config.InstanceId);
            if (config.Tables is null)
                throw new ArgumentException("Required configuration value is null.", nameof(configs));
            foreach (var table in config.Tables)
                AddTable(tables, config, table);
        }

        var cells = new Dictionary<(TableName Table, ByteString Row, string Family, ByteString Qualifier, long Timestamp), ByteString>();

        foreach (var seed in seeds)
        {
            ValidateSeed(tables, cells, seed);
        }

        return tables;
    }

    /// <summary>Validates one table and merges its declared families.</summary>
    private static void AddTable(Dictionary<TableName, HashSet<string>> tables, BigtableConfig config, BigtableTableConfig table)
    {
        ArgumentNullException.ThrowIfNull(table);

        ValidateIdentifier(table.TableId, 50);
        if (table.ColumnFamilies is null)
            throw new ArgumentException("Required configuration value is null.", nameof(table));

        var name = TableName.FromProjectInstanceTable(config.ProjectId, config.InstanceId, table.TableId);

        if (!tables.TryGetValue(name, out var families))
        {
            families = [with(StringComparer.Ordinal)];
            tables.Add(name, families);
        }

        foreach (var family in table.ColumnFamilies)
        {
            ValidateIdentifier(family, 64);
            families.Add(family);
        }
    }

    /// <summary>Validates seed rows against the complete table plan.</summary>
    private static void ValidateSeed(Dictionary<TableName, HashSet<string>> tables,
        Dictionary<(TableName Table, ByteString Row, string Family, ByteString Qualifier, long Timestamp), ByteString> cells,
        BigtableSeed seed)
    {
        ArgumentNullException.ThrowIfNull(seed);

        var table = TableName.FromProjectInstanceTable(seed.ProjectId, seed.InstanceId, seed.TableId);

        if (!tables.TryGetValue(table, out var families))
            throw new ArgumentException($"Seed target '{table}' is not configured.", nameof(seed));

        if (seed.Rows is null)
        {
            throw new ArgumentException("Required configuration value is null.", nameof(seed));
        }

        foreach (var row in seed.Rows)
        {
            ValidateRow(row);
            foreach (var cell in row.Cells)
            {
                ValidateCell(families, cell);
                var identity = (table, row.Key, cell.Family, cell.Qualifier, cell.TimestampMicros);
                if (cells.TryGetValue(identity, out var value) && !value.Equals(cell.Value))
                    throw new ArgumentException("Conflicting seed values for the same cell version.", nameof(seed));

                cells[identity] = cell.Value;
            }
        }
    }

    /// <summary>Validates a binary row key and its required cells collection.</summary>
    private static void ValidateRow(BigtableSeedRow row)
    {
        ArgumentNullException.ThrowIfNull(row);

        if (row.Key is null || row.Key.Length is 0 or > 4096)
            throw new ArgumentException("Seed row keys must contain between 1 and 4096 bytes.", nameof(row));

        if (row.Cells is null)
            throw new ArgumentException("Required configuration value is null.", nameof(row));
    }

    /// <summary>Rejects undeclared families and invalid binary data or timestamps.</summary>
    private static void ValidateCell(HashSet<string> families, BigtableSeedCell cell)
    {
        ArgumentNullException.ThrowIfNull(cell);

        if (cell.Qualifier is null)
            throw new ArgumentException("Required configuration value is null.", nameof(cell));
        if (cell.Value is null)
            throw new ArgumentException("Required configuration value is null.", nameof(cell));
        if (!families.Contains(cell.Family))
            throw new ArgumentException("Seed column family is not configured.", nameof(cell));

        if (cell.TimestampMicros < 0 || cell.TimestampMicros % 1000 != 0)
            throw new ArgumentOutOfRangeException(nameof(cell), "Seed timestamps must be nonnegative and aligned to milliseconds.");
    }

    /// <summary>Checks identifiers used by the emulator resource paths.</summary>
    private static void ValidateIdentifier(string value, int maximumLength = int.MaxValue)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (value.Length > maximumLength || !char.IsAsciiLetterOrDigit(value[0]) ||
            value.Any(character => !char.IsAsciiLetterOrDigit(character) && character is not ('-' or '_' or '.')))
        {
            throw new ArgumentException("Bigtable identifiers must start with an alphanumeric character and contain only letters, digits, -, _ or . within the supported length.", nameof(value));
        }
    }
}
