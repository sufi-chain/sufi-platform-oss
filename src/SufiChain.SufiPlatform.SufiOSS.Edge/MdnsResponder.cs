using System.Net;
using System.Net.Sockets;

namespace SufiChain.SufiPlatform.SufiOSS.Edge;

public sealed class MdnsResponder : IAsyncDisposable
{
    private readonly EdgeRouteTable _routes;
    private readonly ILogger<MdnsResponder> _logger;
    private UdpClient? _udp;
    private CancellationTokenSource? _cts;
    private Task? _loop;
    private IPAddress? _address;
    private readonly HashSet<string> _conflicts = new(StringComparer.OrdinalIgnoreCase);

    public MdnsResponder(EdgeRouteTable routes, ILogger<MdnsResponder> logger)
    {
        _routes = routes;
        _logger = logger;
    }

    public IPAddress? AdvertisedAddress => _address;

    public void Start()
    {
        _address = LanAddress.FindIPv4();
        if (_address is null)
        {
            _logger.LogWarning("No LAN IPv4 address is available for .local names.");
            return;
        }

        _udp = new UdpClient(AddressFamily.InterNetwork);
        _udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
        _udp.ExclusiveAddressUse = false;
        _udp.Client.Bind(new IPEndPoint(IPAddress.Any, 5353));
        _udp.JoinMulticastGroup(IPAddress.Parse("224.0.0.251"), _address);
        try
        {
            _udp.Client.SetSocketOption(
                SocketOptionLevel.IP,
                SocketOptionName.MulticastInterface,
                _address.GetAddressBytes());
        }
        catch (SocketException ex)
        {
            _logger.LogWarning(ex, "Could not pin mDNS multicast to {Address}.", _address);
        }

        _cts = new CancellationTokenSource();
        _loop = Task.Run(() => ReceiveLoopAsync(_cts.Token));
        _ = ProbeConflictsAsync(_cts.Token);
        _logger.LogInformation("mDNS is answering .local names with {Address}.", _address);
    }

    public IReadOnlyCollection<string> Conflicts
    {
        get
        {
            lock (_conflicts)
            {
                return _conflicts.ToArray();
            }
        }
    }

    public void RefreshAddress()
    {
        var next = LanAddress.FindIPv4();
        if (next is null || Equals(next, _address) || _udp is null)
        {
            _address = next ?? _address;
            return;
        }

        try
        {
            if (_address is not null)
            {
                _udp.DropMulticastGroup(IPAddress.Parse("224.0.0.251"));
            }

            _udp.JoinMulticastGroup(IPAddress.Parse("224.0.0.251"), next);
            _udp.Client.SetSocketOption(
                SocketOptionLevel.IP,
                SocketOptionName.MulticastInterface,
                next.GetAddressBytes());
            _address = next;
            _logger.LogInformation("mDNS now answers with {Address}.", next);
        }
        catch (SocketException ex)
        {
            _logger.LogWarning(ex, "Could not follow the LAN address change.");
        }
    }

    private async Task ReceiveLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested && _udp is not null)
        {
            UdpReceiveResult received;
            try
            {
                received = await _udp.ReceiveAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "mDNS receive failed.");
                continue;
            }

            if (!LanAddress.IsPrivateClient(received.RemoteEndPoint.Address) || _address is null)
            {
                continue;
            }

            if (MdnsPackets.TryReadAAnswer(received.Buffer, out var answered, out var claimed)
                && _address is not null
                && !claimed.Equals(_address)
                && _routes.TryGetDestination(answered, out _))
            {
                lock (_conflicts)
                {
                    if (_conflicts.Add(answered))
                    {
                        _logger.LogWarning("{Name} is already answered by {Address}.", answered, claimed);
                    }
                }

                continue;
            }

            if (!MdnsPackets.TryReadQuestion(received.Buffer, out var name, out var type, out var questionEnd))
            {
                continue;
            }

            if (type is not 1 and not 255)
            {
                continue;
            }

            if (!_routes.TryGetDestination(name, out _) || HasConflict(name))
            {
                continue;
            }

            if (_address is null)
            {
                continue;
            }

            var response = MdnsPackets.CreateAResponse(received.Buffer, name, _address, questionEnd);
            try
            {
                await _udp.SendAsync(response, new IPEndPoint(IPAddress.Parse("224.0.0.251"), 5353), cancellationToken);
                await _udp.SendAsync(response, received.RemoteEndPoint, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "mDNS reply failed.");
            }
        }
    }

    public async Task ProbeConflictsAsync(CancellationToken cancellationToken)
    {
        if (_udp is null)
        {
            return;
        }

        foreach (var host in _routes.Snapshot.Keys.Where(name => name.EndsWith(".local", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                var query = MdnsPackets.CreateQuery(host);
                await _udp.SendAsync(query, new IPEndPoint(IPAddress.Parse("224.0.0.251"), 5353), cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "mDNS conflict probe failed for {Host}.", host);
            }
        }
    }

    private bool HasConflict(string name)
    {
        lock (_conflicts)
        {
            return _conflicts.Contains(name);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_cts is not null)
        {
            await _cts.CancelAsync();
        }

        _udp?.Dispose();
        if (_loop is not null)
        {
            try
            {
                await _loop;
            }
            catch (OperationCanceledException)
            {
            }
        }

        _cts?.Dispose();
    }
}
