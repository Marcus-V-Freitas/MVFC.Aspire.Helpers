namespace MVFC.Aspire.Helpers.IbmMQ;

/// <summary>Local queue to create, with an optional backout queue.</summary>
/// <param name="Name">Queue name, up to 48 characters.</param>
/// <param name="BackoutQueue">Queue suggested to clients for poison messages.</param>
/// <param name="BackoutThreshold">Rollbacks tolerated before a client should use the backout queue.</param>
public sealed record IbmMQQueueConfig(string Name, string? BackoutQueue = null, int BackoutThreshold = 3);
