namespace MVFC.Aspire.Helpers.GcpBigtable.Models;

/// <summary>A table and its required column families; unrelated families are preserved.</summary>
/// <param name="TableId">Table identifier.</param>
/// <param name="ColumnFamilies">Column family identifiers.</param>
internal sealed record BigtableTableConfig(string TableId, params IReadOnlyList<string> ColumnFamilies);
