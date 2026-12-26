using System.Security.Cryptography;

namespace SufiChain.SufiPlatform.SufiOSS.Gateway;

public sealed class BrowserSignInTicket
{
    public Guid UserId { get; init; }
    public string ReturnUrl { get; init; } = BrowserSignInTicketStore.DefaultReturnUrl;
}

public sealed class BrowserSignInTicketStore
{
    public const string DefaultReturnUrl = "/panel/dashboard";
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(1);

    private readonly TimeProvider _time;
    private readonly object _gate = new();
    private readonly Dictionary<string, Entry> _tickets = new(StringComparer.Ordinal);

    public BrowserSignInTicketStore()
        : this(TimeProvider.System)
    {
    }

    public BrowserSignInTicketStore(TimeProvider time)
    {
        _time = time;
    }

    public string Issue(Guid userId, string? returnUrl)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("A local OSS user is required.", nameof(userId));
        }

        var ticket = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        var entry = new Entry(userId, SafeReturnUrl(returnUrl), _time.GetUtcNow().Add(Lifetime));
        lock (_gate)
        {
            RemoveExpired_NoLock();
            _tickets[ticket] = entry;
        }

        return ticket;
    }

    public BrowserSignInTicket? Consume(string? ticket)
    {
        if (string.IsNullOrWhiteSpace(ticket))
        {
            return null;
        }

        Entry? entry;
        lock (_gate)
        {
            if (!_tickets.Remove(ticket.Trim(), out entry))
            {
                return null;
            }
        }

        if (entry.ExpiresAt <= _time.GetUtcNow())
        {
            return null;
        }

        return new BrowserSignInTicket
        {
            UserId = entry.UserId,
            ReturnUrl = entry.ReturnUrl
        };
    }

    public static string SafeReturnUrl(string? returnUrl)
    {
        var value = (returnUrl ?? string.Empty).Trim();
        if (value.Length == 0
            || value[0] != '/'
            || value.StartsWith("//", StringComparison.Ordinal)
            || value.Contains('\\', StringComparison.Ordinal)
            || value.Contains("://", StringComparison.Ordinal))
        {
            return DefaultReturnUrl;
        }

        return value;
    }

    private void RemoveExpired_NoLock()
    {
        var now = _time.GetUtcNow();
        foreach (var key in _tickets.Where(pair => pair.Value.ExpiresAt <= now).Select(pair => pair.Key).ToList())
        {
            _tickets.Remove(key);
        }
    }

    private sealed record Entry(Guid UserId, string ReturnUrl, DateTimeOffset ExpiresAt);
}
