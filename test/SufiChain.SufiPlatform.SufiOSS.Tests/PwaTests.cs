using SufiChain.SufiPlatform.SufiOSS.Hosting;
using Xunit;

namespace SufiChain.SufiPlatform.SufiOSS.Tests;

public class PwaTests
{
    [Fact]
    public void Manifest_uses_the_server_name_and_standalone_display()
    {
        var json = SufiOssPwa.Manifest("Clinic Desk");
        Assert.Contains("\"name\":\"Clinic Desk\"", json, StringComparison.Ordinal);
        Assert.Contains("\"start_url\":\"/\"", json, StringComparison.Ordinal);
        Assert.Contains("\"display\":\"standalone\"", json, StringComparison.Ordinal);
        Assert.Contains("/sufi-oss-icon-192.png", json, StringComparison.Ordinal);
        Assert.Contains("maskable", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Service_worker_does_not_cache_signed_in_pages()
    {
        var worker = SufiOssPwa.ServiceWorker();
        Assert.Contains("sufi-oss-offline.html", worker, StringComparison.Ordinal);
        Assert.Contains("event.request.mode !== \"navigate\"", worker, StringComparison.Ordinal);
        Assert.DoesNotContain("cache.put", worker, StringComparison.Ordinal);
        Assert.Contains("Retry", SufiOssPwa.OfflinePage(), StringComparison.Ordinal);
        Assert.True(SufiOssPwa.IsPwaPath("/manifest.webmanifest"));
        Assert.False(SufiOssPwa.IsPwaPath("/account/login"));
    }

    [Fact]
    public void Icons_are_png_files()
    {
        var icon = SufiOssPwa.Icon(192, maskable: false);
        Assert.Equal(137, icon[0]);
        Assert.Equal(80, icon[1]);
        Assert.Equal(78, icon[2]);
        Assert.Equal(71, icon[3]);
        Assert.True(SufiOssPwa.Icon(512, maskable: true).Length > 100);
    }
}
