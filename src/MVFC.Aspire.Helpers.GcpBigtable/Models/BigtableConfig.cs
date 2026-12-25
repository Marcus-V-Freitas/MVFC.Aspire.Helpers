namespace MVFC.Aspire.Helpers.GcpBigtable.Models;

/// <summary>Tables to provision under a logical project and instance.</summary>
/// <param name="ProjectId">Project identifier used in table resource names.</param>
/// <param name="InstanceId">Logical instance identifier; the emulator does not provision instances.</param>
/// <param name="Tables">Tables and families to create or reconcile.</param>
internal sealed record BigtableConfig(string ProjectId, string InstanceId, params IReadOnlyList<BigtableTableConfig> Tables);
