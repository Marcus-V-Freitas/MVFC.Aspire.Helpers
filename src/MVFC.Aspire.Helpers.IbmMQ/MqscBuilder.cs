namespace MVFC.Aspire.Helpers.IbmMQ;

/// <summary>Renders queue declarations as an MQSC script.</summary>
internal static class MqscBuilder
{
    /// <summary>Builds definitions and the permissions required by the app user.</summary>
    internal static string Build(IReadOnlyList<IbmMQQueueConfig> queues)
    {
        var script = new StringBuilder();
        var names = queues.Select(queue => queue.Name)
            .Concat(queues.Select(queue => queue.BackoutQueue).OfType<string>())
            .Distinct(StringComparer.Ordinal);

        foreach (var name in names)
        {
            Validate(name);
            script.Append("DEFINE QLOCAL('").Append(name).Append("') REPLACE\n");
            script.Append("SET AUTHREC PROFILE('").Append(name)
                .Append("') OBJTYPE(QUEUE) GROUP('mqclient') AUTHADD(PUT,GET,INQ,BROWSE)\n");
            script.Append("SET AUTHREC PROFILE('").Append(name)
                .Append("') OBJTYPE(QUEUE) PRINCIPAL('").Append(IbmMQResource.APP_USER)
                .Append("') AUTHADD(PUT,GET,INQ,BROWSE)\n");
        }

        foreach (var queue in queues.Where(queue => queue.BackoutQueue is not null))
        {
            if (queue.BackoutThreshold < 1)
                throw new ArgumentException($"Queue '{queue.Name}' needs a backout threshold of at least 1.", nameof(queues));

            script.Append("ALTER QLOCAL('").Append(queue.Name).Append("') BOQNAME('")
                .Append(queue.BackoutQueue).Append("') BOTHRESH(").Append(queue.BackoutThreshold).Append(")\n");
        }

        return script.ToString();
    }

    /// <summary>Rejects names MQ would refuse, which also prevents MQSC injection.</summary>
    private static void Validate(string name)
    {
        if (name.Length is 0 or > 48 || name.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not ('.' or '_' or '/' or '%')))
            throw new ArgumentException($"'{name}' is not a valid IBM MQ object name.", nameof(name));
    }
}
