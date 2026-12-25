namespace MVFC.Aspire.Helpers.Mongo.Helpers;

/// <summary>
/// Provider for the Replica Set scripts that run inside the container.
/// </summary>
internal static class ReplicaSetScriptProvider
{
    /// <summary>
    /// Loads the single-member initialization script from the assembly's embedded resources.
    /// </summary>
    public static string GetInitScript() => Load("init-replica-set.js");

    /// <summary>
    /// Loads the script that starts and supervises the configured members.
    /// </summary>
    public static string GetMembersScript() => Load(MongoDefaults.MEMBERS_SCRIPT_FILENAME);

    /// <summary>
    /// Loads the script that creates or adjusts the Replica Set configuration.
    /// </summary>
    public static string GetReconcileScript() => Load(MongoDefaults.RECONCILE_SCRIPT_FILENAME);

    /// <summary>
    /// Reads a script using LF line endings, because Bash rejects CRLF from Windows checkouts.
    /// </summary>
    private static string Load(string fileName)
    {
        using var stream = Assembly.GetExecutingAssembly()
            .GetManifestResourceStream($"MVFC.Aspire.Helpers.Mongo.Resources.{fileName}");
        using var reader = new StreamReader(stream!);
        return reader.ReadToEnd().ReplaceLineEndings("\n");
    }
}
