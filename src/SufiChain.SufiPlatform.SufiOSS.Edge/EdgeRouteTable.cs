using System.Text.Json;

namespace SufiChain.SufiPlatform.SufiOSS.Edge;

public sealed class EdgeRoute
{
    public string Host { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
}

public sealed class EdgeRouteDocument
{
    public List<EdgeRoute> Routes { get; set; } = [];
}

public sealed class EdgeRouteTable
{
    private readonly object _gate = new();
    private Dictionary<string, Uri> _routes = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyDictionary<string, Uri> Snapshot
    {
        get
        {
            lock (_gate)
            {
                return new Dictionary<string, Uri>(_routes, StringComparer.OrdinalIgnoreCase);
            }
        }
    }

    public bool TryGetDestination(string? host, out Uri destination)
    {
        destination = null!;
        var name = NormalizeHost(host);
        if (name is null)
        {
            return false;
        }

        lock (_gate)
        {
            return _routes.TryGetValue(name, out destination!);
        }
    }

    public void Replace(IEnumerable<EdgeRoute> routes)
    {
        var next = new Dictionary<string, Uri>(StringComparer.OrdinalIgnoreCase);
        foreach (var route in routes)
        {
            var host = NormalizeHost(route.Host);
            if (host is null || !Uri.TryCreate(route.Destination, UriKind.Absolute, out var destination))
            {
                continue;
            }

            if (!destination.IsLoopback)
            {
                continue;
            }

            next[host] = destination;
        }

        lock (_gate)
        {
            _routes = next;
        }
    }

    public static EdgeRouteDocument Load(string path)
    {
        if (!File.Exists(path))
        {
            return new EdgeRouteDocument();
        }

        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<EdgeRouteDocument>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        }) ?? new EdgeRouteDocument();
    }

    public static string? NormalizeHost(string? host)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            return null;
        }

        var name = host.Trim().TrimEnd('.').ToLowerInvariant();
        var colon = name.LastIndexOf(':');
        if (colon > 0 && name.IndexOf(']') < 0)
        {
            name = name[..colon];
        }

        return name.Length == 0 ? null : name;
    }
}
