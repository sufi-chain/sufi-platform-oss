using System.Net;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Http;
using SufiChain.SufiPlatform.SufiOSS.Edge;
using Xunit;

namespace SufiChain.SufiPlatform.SufiOSS.Tests;

public class EdgeTests
{
    [Fact]
    public void Routes_accept_loopback_destinations_and_ignore_unknown_hosts()
    {
        var table = new EdgeRouteTable();
        table.Replace(
        [
            new EdgeRoute { Host = "Clinic.Local", Destination = "http://127.0.0.1:18080" },
            new EdgeRoute { Host = "evil.local", Destination = "http://8.8.8.8:18080" }
        ]);

        Assert.True(table.TryGetDestination("clinic.local:8443", out var destination));
        Assert.Equal("http://127.0.0.1:18080/", destination.ToString());
        Assert.False(table.TryGetDestination("missing.local", out _));
        Assert.False(table.TryGetDestination("evil.local", out _));
    }

    [Fact]
    public void Proxy_headers_are_replaced_and_gateway_paths_are_blocked()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["X-SufiRun-Secret"] = "secret";
        context.Request.Headers["X-Forwarded-For"] = "8.8.8.8";
        context.Request.Headers["Forwarded"] = "for=8.8.8.8";
        context.Connection.RemoteIpAddress = IPAddress.Parse("192.168.0.20");
        context.Request.IsHttps = true;
        context.Request.Host = new HostString("clinic.local");

        EdgeRequestFilter.PrepareProxyHeaders(context.Request);

        Assert.False(context.Request.Headers.ContainsKey("X-SufiRun-Secret"));
        Assert.Equal("192.168.0.20", context.Request.Headers["X-Forwarded-For"].ToString());
        Assert.Equal("https", context.Request.Headers["X-Forwarded-Proto"].ToString());
        Assert.Equal("clinic.local", context.Request.Headers["X-Forwarded-Host"].ToString());
        Assert.True(EdgeRequestFilter.IsBlockedPath("/sufi-run-gateway/health"));
        Assert.True(EdgeRequestFilter.IsBlockedPath("/swagger/index.html"));
        Assert.False(EdgeRequestFilter.IsBlockedPath("/account/login"));
    }

    [Fact]
    public void Local_root_is_constrained_to_dot_local_and_leaf_renews_by_host()
    {
        var home = Path.Combine(Path.GetTempPath(), $"sufi-edge-{Guid.NewGuid():N}");
        try
        {
            var authority = new LocalCertificateAuthority(home);
            authority.EnsureRoot();
            var constraint = authority.Root.Extensions["2.5.29.30"];
            Assert.NotNull(constraint);
            Assert.True(LocalCertificateAuthority.HasLocalNameConstraint(authority.Root));
            Assert.Contains("local", System.Text.Encoding.ASCII.GetString(constraint!.RawData), StringComparison.Ordinal);
            using var chain = new X509Chain();
            chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
            chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
            chain.ChainPolicy.CustomTrustStore.Add(authority.Root);
            chain.ChainPolicy.ExtraStore.Add(authority.Root);
            var leaf = authority.GetServerCertificate("clinic.local");
            var built = chain.Build(leaf);
            Assert.True(built, string.Join(" | ", chain.ChainStatus.Select(status => status.Status + ":" + status.StatusInformation)));

            var issued = authority.GetServerCertificate("clinic.local");
            Assert.Contains("clinic.local", issued.GetNameInfo(X509NameType.DnsName, false), StringComparison.OrdinalIgnoreCase);
            Assert.True(leaf.NotAfter > DateTime.UtcNow.AddDays(20));
            Assert.True(leaf.NotAfter < DateTime.UtcNow.AddDays(32));
            Assert.True(LocalCertificateAuthority.IsLocalDnsName("clinic.local"));
            Assert.False(LocalCertificateAuthority.IsLocalDnsName("clinic.example.com"));
            Assert.False(File.Exists(Path.Combine(home, "root.key")) && File.ReadAllBytes(Path.Combine(home, "root.key")).Length == 0);
        }
        finally
        {
            if (Directory.Exists(home))
            {
                Directory.Delete(home, recursive: true);
            }
        }
    }

    [Fact]
    public void Mdns_answer_carries_the_lan_address()
    {
        var query = new byte[12 + MdnsPackets.EncodeName("clinic.local").Length + 4];
        query[5] = 1;
        MdnsPackets.EncodeName("clinic.local").CopyTo(query.AsSpan(12));
        var typeOffset = 12 + MdnsPackets.EncodeName("clinic.local").Length;
        query[typeOffset + 1] = 1;
        query[typeOffset + 3] = 1;

        Assert.True(MdnsPackets.TryReadQuestion(query, out var name, out var type, out var end));
        Assert.Equal("clinic.local", name);
        Assert.Equal(1, type);

        var response = MdnsPackets.CreateAResponse(query, name, IPAddress.Parse("192.168.0.102"), end);
        Assert.Equal(0x84, response[2]);
        Assert.Equal(192, response[^4]);
        Assert.Equal(168, response[^3]);
        Assert.Equal(0, response[^2]);
        Assert.Equal(102, response[^1]);
        Assert.True(MdnsPackets.TryReadAAnswer(response, out var answered, out var address));
        Assert.Equal("clinic.local", answered);
        Assert.Equal(IPAddress.Parse("192.168.0.102"), address);
        Assert.True(MdnsPackets.TryReadQuestion(MdnsPackets.CreateQuery("clinic.local"), out var queried, out var queryType, out _));
        Assert.Equal("clinic.local", queried);
        Assert.Equal(1, queryType);
    }

    [Fact]
    public void Setup_page_and_mobileconfig_carry_the_public_certificate()
    {
        var home = Path.Combine(Path.GetTempPath(), $"sufi-edge-{Guid.NewGuid():N}");
        try
        {
            var authority = new LocalCertificateAuthority(home);
            authority.EnsureRoot();
            var profile = EdgeSetup.MobileConfig(authority);
            Assert.Contains("com.apple.security.root", profile, StringComparison.Ordinal);
            Assert.Contains(Convert.ToBase64String(authority.ExportPublicRoot()), profile, StringComparison.Ordinal);
            Assert.DoesNotContain("PRIVATE KEY", profile, StringComparison.Ordinal);
            Assert.True(EdgeSetup.IsSetupPath("/setup"));
            Assert.True(EdgeSetup.IsSetupPath("/sufi-run-ca.mobileconfig"));
        }
        finally
        {
            if (Directory.Exists(home))
            {
                Directory.Delete(home, recursive: true);
            }
        }
    }
}
