using System.Diagnostics;

namespace MVFC.Aspire.Helpers.Tests.Integration.Fixture;

/// <summary>
/// Controls MongoDB containers used by failover tests.
/// </summary>
internal static class MongoContainer
{
    /// <summary>
    /// Finds consecutive ports below the ephemeral ranges of Windows, Linux, and macOS.
    /// </summary>
    internal static int FindFreePorts(int count)
    {
        while (true)
        {
            var first = Random.Shared.Next(20000, 32000);
            if (Enumerable.Range(first, count).All(IsFree))
                return first;
        }
    }

    /// <summary>
    /// Kills the member with the given address inside the container, simulating a crash.
    /// </summary>
    internal static async Task KillMemberAsync(DistributedApplication app, string resourceName, string address, CancellationToken cancellationToken)
    {
        var port = address.Split(':')[1];
        var resource = await app.ResourceNotifications.WaitForResourceHealthyAsync(resourceName, cancellationToken);
        var containerId = resource.Snapshot.Properties.Single(property => property.Name == "container.id").Value!.ToString()!;
        var script = $"for p in /proc/[0-9]*; do tr '\\0' ' ' < $p/cmdline | grep -q '^mongod .*--port {port} ' && kill -9 ${{p#/proc/}} && exit 0; done; exit 1";
        (await RunDockerAsync("exec", containerId, "bash", "-c", script)).Should().Be(0);
    }

    /// <summary>
    /// Removes a volume created by a test, retrying while its last container is being deleted.
    /// </summary>
    internal static async Task RemoveVolumeAsync(string volume)
    {
        for (var attempt = 0; attempt < 120 && await RunDockerAsync("volume", "rm", volume) != 0; attempt++)
            await Task.Delay(500);
    }

    private static bool IsFree(int port)
    {
        using var listener = new TcpListener(IPAddress.Loopback, port);
        try
        {
            listener.Start();
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
    }

    private static async Task<int> RunDockerAsync(params string[] arguments)
    {
        using var process = Process.Start(new ProcessStartInfo("docker", arguments)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        })!;
        await process.WaitForExitAsync();
        return process.ExitCode;
    }
}
