namespace MVFC.Aspire.Helpers.GcpBigtable.Models;

/// <summary>Repeatable cell mutations targeting a configured table.</summary>
/// <param name="ProjectId">Target project.</param>
/// <param name="InstanceId">Target logical instance.</param>
/// <param name="TableId">Target table.</param>
/// <param name="Rows">Rows to write without deleting other data.</param>
internal sealed record BigtableSeed(string ProjectId, string InstanceId, string TableId, params IReadOnlyList<BigtableSeedRow> Rows);
