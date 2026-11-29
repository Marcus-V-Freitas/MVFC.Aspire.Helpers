namespace MVFC.Aspire.Helpers.GcpBigtable;

/// <summary>Container, SDK environment and initialization defaults for Bigtable.</summary>
internal static class BigtableDefaults
{
    /// <summary>Official image containing the Bigtable emulator.</summary>
    internal const string IMAGE = "gcr.io/google.com/cloudsdktool/google-cloud-cli";

    /// <summary>Image flavor containing the preinstalled emulators.</summary>
    internal const string IMAGE_TAG = "emulators";

    /// <summary>Verified SHA256 image digest in the format accepted by Aspire.</summary>
    internal const string IMAGE_DIGEST = "17b4e7f940db19984c051a321c32f57bf679cb7148835fd16ddc7ce2908a70d8";

    /// <summary>The emulator transport port.</summary>
    internal const int PORT = 8086;

    /// <summary>SDK-recognized emulator endpoint variable, containing host:port.</summary>
    internal const string EMULATOR_HOST = "BIGTABLE_EMULATOR_HOST";

    /// <summary>Shared initialization deadline in seconds.</summary>
    internal const int CONFIGURATION_TIMEOUT_SECONDS = 60;

    /// <summary>Maximum number of rows submitted in one mutation request.</summary>
    internal const int SEED_BATCH_SIZE = 100;
}
