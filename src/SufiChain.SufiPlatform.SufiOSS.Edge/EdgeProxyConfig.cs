using Microsoft.Extensions.Primitives;
using Yarp.ReverseProxy.Configuration;

namespace SufiChain.SufiPlatform.SufiOSS.Edge;

public sealed class EdgeProxyConfig : IProxyConfig
{
    private readonly CancellationTokenSource _changed = new();

    public EdgeProxyConfig(IReadOnlyDictionary<string, Uri> routes)
    {
        var routeConfigs = new List<RouteConfig>();
        var clusters = new List<ClusterConfig>();
        var index = 0;
        foreach (var pair in routes)
        {
            var id = $"oss-{index++}";
            routeConfigs.Add(new RouteConfig
            {
                RouteId = id,
                ClusterId = id,
                Match = new RouteMatch
                {
                    Hosts = [pair.Key],
                    Path = "{**catch-all}"
                }
            });
            clusters.Add(new ClusterConfig
            {
                ClusterId = id,
                Destinations = new Dictionary<string, DestinationConfig>
                {
                    ["host"] = new() { Address = pair.Value.ToString() }
                }
            });
        }

        Routes = routeConfigs;
        Clusters = clusters;
        ChangeToken = new CancellationChangeToken(_changed.Token);
    }

    public IReadOnlyList<RouteConfig> Routes { get; }
    public IReadOnlyList<ClusterConfig> Clusters { get; }
    public IChangeToken ChangeToken { get; }

    public void SignalChange() => _changed.Cancel();
}

public sealed class EdgeProxyConfigProvider : IProxyConfigProvider
{
    private readonly EdgeRouteTable _table;
    private EdgeProxyConfig _current;

    public EdgeProxyConfigProvider(EdgeRouteTable table)
    {
        _table = table;
        _current = new EdgeProxyConfig(table.Snapshot);
    }

    public IProxyConfig GetConfig() => _current;

    public void Reload()
    {
        var previous = _current;
        _current = new EdgeProxyConfig(_table.Snapshot);
        previous.SignalChange();
    }
}
