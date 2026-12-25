namespace MVFC.Aspire.Helpers.Mongo.Resources;

/// <summary>
/// Represents a MongoDB resource configured as a Replica Set for use in distributed applications,
/// providing access to the MongoDB endpoint and connection expression for integration.
/// </summary>
public sealed class MongoReplicaSetResource(string name) : ContainerResource(name), IResourceWithConnectionString
{
    /// <summary>
    /// Default name of the MongoDB endpoint exposed by the resource.
    /// </summary>
    internal const string MONGO_ENDPOINT_NAME = "mongodb";

    private EndpointReference? _mongoReference;

    /// <summary>
    /// Gets the reference to the MongoDB endpoint of the resource.
    /// </summary>
    public EndpointReference MongoEndpoint =>
        _mongoReference ??= new(this, MONGO_ENDPOINT_NAME);

    /// <summary>
    /// Expression that builds the connection string for the MongoDB Replica Set.
    /// With one member it uses directConnection=true to avoid redirection to the internal hostname.
    /// With more members it lists all of them when the client can reach their advertised addresses.
    /// </summary>
    public ReferenceExpression ConnectionStringExpression => Members == 1
        ? DirectConnectionExpression
        : ReferenceExpression.Create($"{new MongoReplicaSetConnectionString(this)}");

    /// <summary>
    /// Connection string that reaches only member 0, regardless of the addresses advertised by the Replica Set.
    /// </summary>
    internal ReferenceExpression DirectConnectionExpression =>
        ReferenceExpression.Create(
            $"mongodb://{MongoEndpoint.Property(EndpointProperty.Host)}:{MongoEndpoint.Property(EndpointProperty.Port)}/?directConnection=true"
        );

    /// <summary>
    /// Total number of Replica Set members, including the primary.
    /// </summary>
    internal int Members { get; set; } = 1;

    /// <summary>
    /// Indicates that the container runs the member management script instead of the image's default entrypoint.
    /// </summary>
    internal bool UsesMembersScript { get; set; }

    /// <summary>
    /// Endpoints of all members, starting with member 0.
    /// </summary>
    internal IEnumerable<EndpointReference> MemberEndpoints =>
        Enumerable.Range(0, Members).Select(index => index == 0 ? MongoEndpoint : new EndpointReference(this, GetMemberEndpointName(index)));

    /// <summary>
    /// Gets the endpoint name of an additional member.
    /// </summary>
    internal static string GetMemberEndpointName(int index) =>
        string.Create(CultureInfo.InvariantCulture, $"{MONGO_ENDPOINT_NAME}-{index}");

    /// <summary>
    /// Data dumps to be executed when the resource is referenced by projects.
    /// </summary>
    internal IReadOnlyCollection<IMongoClassDump>? Dumps { get; set; }
}
