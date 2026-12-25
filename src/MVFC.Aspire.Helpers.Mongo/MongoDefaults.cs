namespace MVFC.Aspire.Helpers.Mongo;

/// <summary>
/// Default configuration constants for MongoDB Replica Set.
/// </summary>
internal static class MongoDefaults
{
    /// <summary>Default MongoDB container port.</summary>
    public const int HOST_PORT = 27017;

    /// <summary>Default timeout in seconds for MongoDB connection and server selection.</summary>
    public const int DEFAULT_TIMEOUT_IN_SECONDS = 300;

    /// <summary>Default MongoDB Docker image.</summary>
    public const string DEFAULT_MONGO_IMAGE = "mongo";

    /// <summary>Default MongoDB Docker image tag.</summary>
    public const string DEFAULT_IMAGE_TAG = "latest";

    /// <summary>
    /// Digest of the default image validated by the integration suite.
    /// </summary>
    internal const string DEFAULT_IMAGE_SHA256 = "e0ce8c35124d4a9f9785532d1f268f39e9728ffa1cb38f46fa482436424c4bd3";

    /// <summary>Default MongoDB connection string section in application configuration.</summary>
    public const string DEFAULT_CONNECTION_STRING_SECTION = "ConnectionStrings:mongo";

    /// <summary>Replica Set name used by the MongoDB emulator.</summary>
    public const string REPLICA_SET_NAME = "rs0";

    /// <summary>MongoDB endpoint name exposed by the container.</summary>
    public const string ENDPOINT_NAME = "mongodb";

    /// <summary>MongoDB data volume path in the container.</summary>
    public const string DATA_VOLUME_PATH = "/data/db";

    /// <summary>MongoDB initialization scripts path in the container.</summary>
    public const string INIT_SCRIPTS_PATH = "/docker-entrypoint-initdb.d";

    /// <summary>Replica Set initialization script filename.</summary>
    public const string REPLICA_SET_INIT_SCRIPT_FILENAME = "init-replica-set.js";

    /// <summary>Argument to accept connections from any IP address.</summary>
    public const string BIND_IP_ALL_ARG = "--bind_ip_all";

    /// <summary>Maximum number of members, equal to MongoDB's limit of voting members.</summary>
    internal const int MAX_MEMBERS = 7;

    /// <summary>IPv4 loopback advertised by members, avoiding hosts that resolve localhost to IPv6 first.</summary>
    internal const string LOOPBACK_ADDRESS = "127.0.0.1";

    /// <summary>Path in the container for the scripts that manage several members.</summary>
    internal const string MEMBERS_SCRIPTS_PATH = "/mvfc-mongo";

    /// <summary>Filename of the script that starts and supervises members.</summary>
    internal const string MEMBERS_SCRIPT_FILENAME = "replica-set-members.sh";

    /// <summary>Filename of the script that creates or adjusts the Replica Set.</summary>
    internal const string RECONCILE_SCRIPT_FILENAME = "reconcile-members.js";

    /// <summary>Environment variable with the member count.</summary>
    internal const string MEMBERS_ENV_VAR = "MVFC_MONGO_MEMBERS";

    /// <summary>Environment variable with the container port of member 0.</summary>
    internal const string BASE_PORT_ENV_VAR = "MVFC_MONGO_BASE_PORT";

    /// <summary>Argument to configure the Replica Set name.</summary>
    public const string REPL_SET_ARG = "--replSet";
}
