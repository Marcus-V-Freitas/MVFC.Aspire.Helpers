namespace MVFC.Aspire.Helpers.Mongo.Resources;

/// <summary>
/// Resolves the connection string of a multi-member Replica Set after endpoint allocation.
/// Clients that can reach every advertised address receive all members; others connect directly to member 0.
/// </summary>
internal sealed class MongoReplicaSetConnectionString(MongoReplicaSetResource resource) : IValueProvider, IManifestExpressionProvider
{
    /// <summary>
    /// Manifest representation based on the direct connection to member 0.
    /// </summary>
    public string ValueExpression => resource.DirectConnectionExpression.ValueExpression;

    /// <summary>
    /// Resolves the connection string for a client running on the host.
    /// </summary>
    public ValueTask<string?> GetValueAsync(CancellationToken cancellationToken = default) =>
        GetValueAsync(new ValueProviderContext(), cancellationToken);

    /// <summary>
    /// Resolves the connection string for the network of the requesting resource.
    /// </summary>
    public async ValueTask<string?> GetValueAsync(ValueProviderContext context, CancellationToken cancellationToken = default)
    {
        var addresses = new List<string>();

        foreach (var endpoint in resource.MemberEndpoints)
        {
            var host = await endpoint.Property(EndpointProperty.Host).GetValueAsync(context, cancellationToken).ConfigureAwait(false);
            var port = await endpoint.Property(EndpointProperty.Port).GetValueAsync(context, cancellationToken).ConfigureAwait(false);

            // Members advertise loopback and the container port, so remapped ports and container networks cannot follow them.
            if (host is not ("localhost" or MongoDefaults.LOOPBACK_ADDRESS) ||
                port != endpoint.TargetPort?.ToString(CultureInfo.InvariantCulture))
            {
                return await resource.DirectConnectionExpression.GetValueAsync(context, cancellationToken).ConfigureAwait(false);
            }

            addresses.Add($"{MongoDefaults.LOOPBACK_ADDRESS}:{port}");
        }

        return $"mongodb://{string.Join(',', addresses)}/?replicaSet={MongoDefaults.REPLICA_SET_NAME}";
    }
}
