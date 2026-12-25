namespace MVFC.Aspire.Helpers.GcpBigtable.Models;

/// <summary>A binary row key and its seed cells.</summary>
/// <param name="Key">Nonempty binary row key, at most 4096 bytes.</param>
/// <param name="Cells">Cells to set in this row.</param>
internal sealed record BigtableSeedRow(ByteString Key, params IReadOnlyList<BigtableSeedCell> Cells);
