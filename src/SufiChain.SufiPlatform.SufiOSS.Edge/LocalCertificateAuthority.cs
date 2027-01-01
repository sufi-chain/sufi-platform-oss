using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace SufiChain.SufiPlatform.SufiOSS.Edge;

public sealed class LocalCertificateAuthority
{
    private readonly string _home;
    private readonly object _gate = new();
    private X509Certificate2? _root;

    public LocalCertificateAuthority(string home)
    {
        _home = home;
    }

    public X509Certificate2 Root
    {
        get
        {
            EnsureRoot();
            return _root!;
        }
    }

    public string Sha256Fingerprint => Convert.ToHexString(SHA256.HashData(Root.RawData));

    public string Sha1Thumbprint => Root.Thumbprint;

    public void EnsureRoot()
    {
        lock (_gate)
        {
            if (_root is not null)
            {
                return;
            }

            Directory.CreateDirectory(_home);
            var certPath = Path.Combine(_home, "root.cer");
            var keyPath = Path.Combine(_home, "root.key");
            if (File.Exists(certPath) && File.Exists(keyPath))
            {
                var keyBytes = Unprotect(File.ReadAllBytes(keyPath));
                using var ecdsa = ECDsa.Create();
                ecdsa.ImportPkcs8PrivateKey(keyBytes, out _);
                var publicCert = X509CertificateLoader.LoadCertificateFromFile(certPath);
                var loaded = publicCert.CopyWithPrivateKey(ecdsa);
                CryptographicOperations.ZeroMemory(keyBytes);
                if (HasLocalNameConstraint(loaded))
                {
                    _root = loaded;
                    return;
                }

                loaded.Dispose();
                publicCert.Dispose();
                foreach (var leaf in Directory.GetFiles(_home, "leaf-*.pfx"))
                {
                    File.Delete(leaf);
                }
            }

            using var created = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var request = new CertificateRequest(
                "CN=Sufi Run Local CA",
                created,
                HashAlgorithmName.SHA256);
            request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, true, 0, true));
            request.CertificateExtensions.Add(new X509KeyUsageExtension(
                X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign,
                true));
            request.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(request.PublicKey, false));
            request.CertificateExtensions.Add(CreateLocalNameConstraint());
            var notBefore = DateTimeOffset.UtcNow.AddDays(-1);
            using var root = request.CreateSelfSigned(notBefore, notBefore.AddYears(10));
            File.WriteAllBytes(certPath, root.Export(X509ContentType.Cert));
            WriteProtected(keyPath, created.ExportPkcs8PrivateKey());
            _root = X509CertificateLoader.LoadPkcs12(
                root.Export(X509ContentType.Pfx),
                (string?)null,
                X509KeyStorageFlags.Exportable | PersistFlags());
        }
    }

    public X509Certificate2 GetServerCertificate(string host)
    {
        EnsureRoot();
        var safe = Sanitize(host);
        var path = Path.Combine(_home, $"leaf-{safe}.pfx");
        if (File.Exists(path))
        {
            var existing = X509CertificateLoader.LoadPkcs12FromFile(
                path,
                (string?)null,
                X509KeyStorageFlags.Exportable | PersistFlags());
            if (existing.NotAfter > DateTime.UtcNow.AddDays(7)
                && existing.GetNameInfo(X509NameType.DnsName, false)
                    .Equals(host, StringComparison.OrdinalIgnoreCase))
            {
                return existing;
            }

            existing.Dispose();
        }

        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest($"CN={host}", key, HashAlgorithmName.SHA256);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(
            X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment,
            true));
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(
            [new Oid("1.3.6.1.5.5.7.3.1")],
            true));
        var san = new SubjectAlternativeNameBuilder();
        san.AddDnsName(host);
        request.CertificateExtensions.Add(san.Build());
        request.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(request.PublicKey, false));
        var serial = RandomNumberGenerator.GetBytes(16);
        var notBefore = DateTimeOffset.UtcNow.AddDays(-1);
        using var issued = request.Create(_root!, notBefore, notBefore.AddDays(30), serial);
        using var withKey = issued.CopyWithPrivateKey(key);
        var pfx = withKey.Export(X509ContentType.Pfx);
        File.WriteAllBytes(path, pfx);
        RestrictFile(path);
        return X509CertificateLoader.LoadPkcs12(pfx, (string?)null, X509KeyStorageFlags.Exportable | PersistFlags());
    }

    public byte[] ExportPublicRoot()
    {
        EnsureRoot();
        return _root!.Export(X509ContentType.Cert);
    }

    public static bool IsLocalDnsName(string host) =>
        host.EndsWith(".local", StringComparison.OrdinalIgnoreCase)
        && host.Count(ch => ch == '.') == 1
        && host.Length > ".local".Length;

    public static bool HasLocalNameConstraint(X509Certificate2 certificate)
    {
        var constraint = certificate.Extensions["2.5.29.30"];
        if (constraint is null)
        {
            return false;
        }

        var expected = CreateLocalNameConstraint().RawData;
        return constraint.RawData.AsSpan().SequenceEqual(expected);
    }

    internal static X509Extension CreateLocalNameConstraint()
    {
        // RFC 5280 DNS constraints match by adding labels to the left of "local".
        var dns = Encoding.ASCII.GetBytes("local");
        var generalName = new byte[2 + dns.Length];
        generalName[0] = 0x82;
        generalName[1] = (byte)dns.Length;
        dns.CopyTo(generalName.AsSpan(2));
        var subtree = Wrap(0x30, generalName);
        var permitted = Wrap(0xA0, subtree);
        var sequence = Wrap(0x30, permitted);
        return new X509Extension("2.5.29.30", sequence, true);
    }

    private static byte[] Wrap(byte tag, byte[] content)
    {
        if (content.Length >= 128)
        {
            throw new InvalidOperationException("The name constraint is too long.");
        }

        var result = new byte[2 + content.Length];
        result[0] = tag;
        result[1] = (byte)content.Length;
        content.CopyTo(result.AsSpan(2));
        return result;
    }

    private static string Sanitize(string host)
    {
        var builder = new StringBuilder(host.Length);
        foreach (var ch in host.ToLowerInvariant())
        {
            builder.Append(char.IsLetterOrDigit(ch) || ch is '.' or '-' ? ch : '_');
        }

        return builder.ToString();
    }

    private static X509KeyStorageFlags PersistFlags() =>
        OperatingSystem.IsWindows()
            ? X509KeyStorageFlags.UserKeySet
            : X509KeyStorageFlags.EphemeralKeySet;

    private static void WriteProtected(string path, byte[] key)
    {
        File.WriteAllBytes(path, Protect(key));
        RestrictFile(path);
        CryptographicOperations.ZeroMemory(key);
    }

    private static byte[] Protect(byte[] key) =>
        OperatingSystem.IsWindows()
            ? ProtectedData.Protect(key, optionalEntropy: null, DataProtectionScope.CurrentUser)
            : key;

    private static byte[] Unprotect(byte[] stored) =>
        OperatingSystem.IsWindows()
            ? ProtectedData.Unprotect(stored, optionalEntropy: null, DataProtectionScope.CurrentUser)
            : stored;

    private static void RestrictFile(string path)
    {
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
    }
}
