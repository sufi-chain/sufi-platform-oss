using System.Text.Json;

namespace SufiChain.SufiPlatform.SufiOSS.Gateway;

public sealed class IdentityLinkStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public Guid? FindLocalUserId(string identity)
    {
        var links = Load();
        return links.TryGetValue(identity.Trim(), out var userId) ? userId : null;
    }

    public void Link(string identity, Guid localUserId)
    {
        var links = Load();
        links[identity.Trim()] = localUserId;
        Save(links);
    }

    private static Dictionary<string, Guid> Load()
    {
        var path = GatewayPaths.IdentityPath();
        if (!File.Exists(path))
        {
            return new Dictionary<string, Guid>(StringComparer.Ordinal);
        }

        return JsonSerializer.Deserialize<Dictionary<string, Guid>>(File.ReadAllText(path))
            ?? new Dictionary<string, Guid>(StringComparer.Ordinal);
    }

    private static void Save(Dictionary<string, Guid> links)
    {
        var path = GatewayPaths.IdentityPath();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(links, JsonOptions));
    }
}
