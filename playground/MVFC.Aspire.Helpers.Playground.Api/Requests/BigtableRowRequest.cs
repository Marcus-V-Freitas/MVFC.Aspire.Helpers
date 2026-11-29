namespace MVFC.Aspire.Helpers.Playground.Api.Requests;

/// <summary>Contains the UTF-8 value written to the playground profile column.</summary>
/// <param name="Value">Value of the profile:name cell.</param>
public sealed record BigtableRowRequest(string Value);
