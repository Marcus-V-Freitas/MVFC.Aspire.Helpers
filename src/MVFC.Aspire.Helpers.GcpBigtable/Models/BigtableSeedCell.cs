namespace MVFC.Aspire.Helpers.GcpBigtable.Models;

/// <summary>A seed cell with an explicit version, so replay does not create additional versions.</summary>
/// <param name="Family">Declared column family.</param>
/// <param name="Qualifier">Binary column qualifier; empty qualifiers are supported.</param>
/// <param name="Value">Binary cell value; empty values are supported.</param>
/// <param name="TimestampMicros">Nonnegative Unix timestamp in microseconds, aligned to milliseconds. Default: zero.</param>
internal sealed record BigtableSeedCell(string Family, ByteString Qualifier, ByteString Value, long TimestampMicros = 0);
