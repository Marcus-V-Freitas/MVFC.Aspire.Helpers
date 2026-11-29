namespace MVFC.Aspire.Helpers.Playground.Api.Bigtable;

/// <summary>Represents a UTF-8 row in the demonstration table.</summary>
/// <param name="Key">Row identifier.</param>
/// <param name="Value">Latest profile:name value.</param>
public sealed record BigtableRowResponse(string Key, string Value);
