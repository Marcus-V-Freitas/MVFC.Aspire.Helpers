namespace MVFC.Aspire.Helpers.Db2;

/// <summary>IBM Db2 Community Edition database.</summary>
public sealed class Db2Resource(string name, string database) : ContainerResource(name), IResourceWithConnectionString
{
    internal const string TCP_ENDPOINT_NAME = "tcp";
    internal const string INSTANCE_USER = "db2inst1";

    private ParameterResource? _passwordParameter;

    /// <summary>Database created at first startup.</summary>
    public string Database { get; } = database;

    /// <summary>Database endpoint.</summary>
    public EndpointReference TcpEndpoint => new(this, TCP_ENDPOINT_NAME);

    /// <summary>Connection string for the IBM .NET driver.</summary>
    public ReferenceExpression ConnectionStringExpression => ReferenceExpression.Create(
        $"Server={TcpEndpoint.Property(EndpointProperty.Host)}:{TcpEndpoint.Property(EndpointProperty.Port)};Database={Database};UID={INSTANCE_USER};PWD={PasswordParameter};");

    internal ParameterResource PasswordParameter => _passwordParameter ??= new($"{Name}-password", _ => Password, secret: true);

    internal string Password { get; set; } = "db2inst1-pwd";

    internal bool LicenseAccepted { get; set; }
}
