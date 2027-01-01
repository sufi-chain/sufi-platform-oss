using System.IO.Compression;
using System.Text;
using System.Text.Json;
using SufiChain.SufiPlatform.UI.Branding;

namespace SufiChain.SufiPlatform.SufiOSS.Hosting;

public static class SufiOssPwa
{
    public static bool IsPwaPath(PathString path) =>
        path.Equals("/manifest.webmanifest", StringComparison.OrdinalIgnoreCase)
        || path.Equals("/sufi-oss-sw.js", StringComparison.OrdinalIgnoreCase)
        || path.Equals("/sufi-oss-offline.html", StringComparison.OrdinalIgnoreCase)
        || path.Equals("/sufi-oss-icon-192.png", StringComparison.OrdinalIgnoreCase)
        || path.Equals("/sufi-oss-icon-512.png", StringComparison.OrdinalIgnoreCase)
        || path.Equals("/sufi-oss-icon-maskable.png", StringComparison.OrdinalIgnoreCase)
        || path.Equals("/apple-touch-icon.png", StringComparison.OrdinalIgnoreCase);

    public static async Task<bool> TryWriteAsync(HttpContext context, IBrandingProvider branding)
    {
        var path = context.Request.Path;
        if (!IsPwaPath(path))
        {
            return false;
        }

        if (path.Equals("/manifest.webmanifest", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.ContentType = "application/manifest+json";
            await context.Response.WriteAsync(Manifest(branding.AppName));
            return true;
        }

        if (path.Equals("/sufi-oss-sw.js", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.ContentType = "text/javascript; charset=utf-8";
            context.Response.Headers.CacheControl = "no-cache";
            await context.Response.WriteAsync(ServiceWorker());
            return true;
        }

        if (path.Equals("/sufi-oss-offline.html", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.ContentType = "text/html; charset=utf-8";
            await context.Response.WriteAsync(OfflinePage());
            return true;
        }

        var size = path.Equals("/sufi-oss-icon-512.png", StringComparison.OrdinalIgnoreCase) ? 512
            : path.Equals("/apple-touch-icon.png", StringComparison.OrdinalIgnoreCase) ? 180
            : 192;
        var maskable = path.Equals("/sufi-oss-icon-maskable.png", StringComparison.OrdinalIgnoreCase);
        context.Response.ContentType = "image/png";
        await context.Response.Body.WriteAsync(Icon(size, maskable));
        return true;
    }

    public static string Manifest(string appName)
    {
        var name = string.IsNullOrWhiteSpace(appName) ? "SufiOSS" : appName.Trim();
        return JsonSerializer.Serialize(new
        {
            name,
            short_name = name.Length > 12 ? name[..12] : name,
            start_url = "/",
            scope = "/",
            display = "standalone",
            background_color = "#f4f1ea",
            theme_color = "#1f4d3a",
            icons = new object[]
            {
                new { src = "/sufi-oss-icon-192.png", sizes = "192x192", type = "image/png" },
                new { src = "/sufi-oss-icon-512.png", sizes = "512x512", type = "image/png" },
                new { src = "/sufi-oss-icon-maskable.png", sizes = "192x192", type = "image/png", purpose = "maskable" },
            },
        });
    }

    public static string ServiceWorker() =>
        """
        const CACHE = "sufi-oss-offline-v1";
        self.addEventListener("install", (event) => {
          event.waitUntil(caches.open(CACHE).then((cache) => cache.add("/sufi-oss-offline.html")).then(() => self.skipWaiting()));
        });
        self.addEventListener("activate", (event) => {
          event.waitUntil(self.clients.claim());
        });
        self.addEventListener("fetch", (event) => {
          if (event.request.mode !== "navigate") return;
          event.respondWith(fetch(event.request).catch(() => caches.open(CACHE).then((cache) => cache.match("/sufi-oss-offline.html"))));
        });
        """;

    public static string OfflinePage() =>
        """
        <!DOCTYPE html>
        <html lang="en">
        <head>
          <meta charset="utf-8" />
          <meta name="viewport" content="width=device-width, initial-scale=1" />
          <title>Server not reachable</title>
        </head>
        <body style="font:16px/1.45 system-ui,sans-serif;padding:2rem;background:#f4f1ea;color:#1d1a16">
          <h1>Server not reachable</h1>
          <p>The server computer must be on and reachable. This app does not work offline.</p>
          <p><button type="button" onclick="location.reload()">Retry</button></p>
        </body>
        </html>
        """;

    public static byte[] Icon(int size, bool maskable)
    {
        var inset = maskable ? size / 10 : size / 16;
        var pixels = new byte[size * size * 4];
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var offset = (y * size + x) * 4;
                var inside = x >= inset && y >= inset && x < size - inset && y < size - inset;
                pixels[offset] = inside ? (byte)0x1f : (byte)0xf4;
                pixels[offset + 1] = inside ? (byte)0x4d : (byte)0xf1;
                pixels[offset + 2] = inside ? (byte)0x3a : (byte)0xea;
                pixels[offset + 3] = 255;
                var cx = size / 2;
                var cy = size / 2;
                var radius = size / 5;
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= radius * radius)
                {
                    pixels[offset] = 0xf4;
                    pixels[offset + 1] = 0xf1;
                    pixels[offset + 2] = 0xea;
                }
            }
        }

        return EncodePng(size, size, pixels);
    }

    private static byte[] EncodePng(int width, int height, byte[] rgba)
    {
        using var raw = new MemoryStream();
        for (var y = 0; y < height; y++)
        {
            raw.WriteByte(0);
            raw.Write(rgba, y * width * 4, width * 4);
        }

        using var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            raw.Position = 0;
            raw.CopyTo(zlib);
        }

        using var png = new MemoryStream();
        png.Write([137, 80, 78, 71, 13, 10, 26, 10]);
        WriteChunk(png, "IHDR", Header(width, height));
        WriteChunk(png, "IDAT", compressed.ToArray());
        WriteChunk(png, "IEND", []);
        return png.ToArray();
    }

    private static byte[] Header(int width, int height)
    {
        var header = new byte[13];
        WriteInt(header, 0, width);
        WriteInt(header, 4, height);
        header[8] = 8;
        header[9] = 6;
        return header;
    }

    private static void WriteChunk(Stream stream, string type, byte[] data)
    {
        var length = new byte[4];
        WriteInt(length, 0, data.Length);
        stream.Write(length);
        var typeBytes = Encoding.ASCII.GetBytes(type);
        stream.Write(typeBytes);
        stream.Write(data);
        var crc = Crc(typeBytes, data);
        var crcBytes = new byte[4];
        WriteInt(crcBytes, 0, (int)crc);
        stream.Write(crcBytes);
    }

    private static void WriteInt(byte[] buffer, int offset, int value)
    {
        buffer[offset] = (byte)(value >> 24);
        buffer[offset + 1] = (byte)(value >> 16);
        buffer[offset + 2] = (byte)(value >> 8);
        buffer[offset + 3] = (byte)value;
    }

    private static uint Crc(byte[] type, byte[] data)
    {
        var crc = 0xffffffff;
        foreach (var value in type.Concat(data))
        {
            crc ^= value;
            for (var bit = 0; bit < 8; bit++)
            {
                crc = (crc & 1) != 0 ? 0xedb88320 ^ (crc >> 1) : crc >> 1;
            }
        }

        return crc ^ 0xffffffff;
    }
}
