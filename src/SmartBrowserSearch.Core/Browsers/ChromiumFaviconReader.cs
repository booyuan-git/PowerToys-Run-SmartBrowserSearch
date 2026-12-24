using System.Security.Cryptography;
using Microsoft.Data.Sqlite;

namespace SmartBrowserSearch.Core.Browsers;

public sealed class FaviconCache
{
    private readonly Dictionary<string, string> _byNormalizedUrl = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _byHostAndPath = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _byHost = new(StringComparer.OrdinalIgnoreCase);

    public int Count => _byNormalizedUrl.Count;

    public bool Register(string pageUrl, string iconFilePath)
    {
        if (string.IsNullOrWhiteSpace(pageUrl) || string.IsNullOrWhiteSpace(iconFilePath))
        {
            return false;
        }

        bool registered = false;

        string normalized = UrlNormalizer.Normalize(pageUrl);
        if (normalized.Length > 0 && _byNormalizedUrl.TryAdd(normalized, iconFilePath))
        {
            registered = true;
        }

        string hostAndPath = UrlNormalizer.GetHostAndPath(pageUrl);
        if (hostAndPath.Length > 0 && _byHostAndPath.TryAdd(hostAndPath, iconFilePath))
        {
            registered = true;
        }

        string host = UrlNormalizer.GetHost(pageUrl);
        if (host.Length > 0 && _byHost.TryAdd(host, iconFilePath))
        {
            registered = true;
        }

        return registered;
    }

    public string? Resolve(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        string normalized = UrlNormalizer.Normalize(url);
        if (normalized.Length > 0 && _byNormalizedUrl.TryGetValue(normalized, out string? exactPath))
        {
            return exactPath;
        }

        string hostAndPath = UrlNormalizer.GetHostAndPath(url);
        if (hostAndPath.Length > 0 && _byHostAndPath.TryGetValue(hostAndPath, out string? pathMatch))
        {
            return pathMatch;
        }

        string host = UrlNormalizer.GetHost(url);
        if (host.Length > 0 && _byHost.TryGetValue(host, out string? hostPath))
        {
            return hostPath;
        }

        return null;
    }

    internal string? ResolveExact(string normalizedUrl) =>
        _byNormalizedUrl.TryGetValue(normalizedUrl, out string? path) ? path : null;

    internal bool HasHostAndPath(string hostAndPath) => _byHostAndPath.ContainsKey(hostAndPath);

    internal bool HasHost(string host) => _byHost.ContainsKey(host);

    public void MergeFrom(FaviconCache other)
    {
        foreach ((string k, string v) in other._byNormalizedUrl)
        {
            _byNormalizedUrl.TryAdd(k, v);
        }

        foreach ((string k, string v) in other._byHostAndPath)
        {
            _byHostAndPath.TryAdd(k, v);
        }

        foreach ((string k, string v) in other._byHost)
        {
            _byHost.TryAdd(k, v);
        }
    }
}

public static class ChromiumFaviconReader
{
    public static FaviconCache LoadFavicons(string faviconsDbPath, string cacheDirectory)
    {
        FaviconCache cache = new();
        if (!File.Exists(faviconsDbPath))
        {
            return cache;
        }

        Directory.CreateDirectory(cacheDirectory);

        string tempCopy = CopyToTemp(faviconsDbPath);
        try
        {
            using SqliteConnection connection = new($"Data Source={tempCopy};Mode=ReadOnly;Pooling=False");
            connection.Open();

            // Prefer higher resolution bitmaps (e.g. 32x32 / 64x64) first so Register() keeps the best icon per URL/host.
            using SqliteCommand cmd = connection.CreateCommand();
            cmd.CommandText = """
                SELECT im.page_url, fb.image_data, fb.width
                FROM icon_mapping im
                JOIN favicon_bitmaps fb ON im.icon_id = fb.icon_id
                WHERE fb.image_data IS NOT NULL AND length(fb.image_data) > 0
                ORDER BY fb.width DESC, length(fb.image_data) DESC
                """;

            using SqliteDataReader reader = cmd.ExecuteReader();
            Dictionary<string, string> iconIdToPath = new(StringComparer.Ordinal);

            while (reader.Read())
            {
                if (reader.IsDBNull(0) || reader.IsDBNull(1))
                {
                    continue;
                }

                string pageUrl = reader.GetString(0);
                if (string.IsNullOrWhiteSpace(pageUrl))
                {
                    continue;
                }

                byte[] imageData = (byte[])reader.GetValue(1);
                if (imageData.Length == 0)
                {
                    continue;
                }

                string? ext = DetectImageExtension(imageData);
                if (ext is null)
                {
                    continue;
                }

                string normalized = UrlNormalizer.Normalize(pageUrl);
                string hostAndPath = UrlNormalizer.GetHostAndPath(pageUrl);
                string host = UrlNormalizer.GetHost(pageUrl);
                string? existingForExact = normalized.Length > 0 ? cache.ResolveExact(normalized) : null;
                if (existingForExact is not null &&
                    (hostAndPath.Length == 0 || cache.HasHostAndPath(hostAndPath)) &&
                    (host.Length == 0 || cache.HasHost(host)))
                {
                    continue;
                }

                string hash = Convert.ToHexString(SHA256.HashData(imageData))[..16].ToLowerInvariant();
                if (!iconIdToPath.TryGetValue(hash, out string? filePath))
                {
                    filePath = Path.Combine(cacheDirectory, $"{hash}{ext}");
                    if (!File.Exists(filePath))
                    {
                        File.WriteAllBytes(filePath, imageData);
                    }

                    iconIdToPath[hash] = filePath;
                }

                cache.Register(pageUrl, filePath);
            }
        }
        catch
        {
            // Ignore unreadable or schema-changed Favicons DBs gracefully
        }
        finally
        {
            TryDelete(tempCopy);
        }

        return cache;
    }

    private static string? DetectImageExtension(byte[] data)
    {
        // PNG signature: 89 50 4E 47
        if (data.Length >= 8 &&
            data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47)
        {
            return ".png";
        }

        // ICO signature: 00 00 01 00
        if (data.Length >= 4 &&
            data[0] == 0x00 && data[1] == 0x00 && data[2] == 0x01 && data[3] == 0x00)
        {
            return ".ico";
        }

        // JPEG signature: FF D8 FF
        if (data.Length >= 3 &&
            data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF)
        {
            return ".jpg";
        }

        // GIF signature: 47 49 46
        if (data.Length >= 3 &&
            data[0] == 0x47 && data[1] == 0x49 && data[2] == 0x46)
        {
            return ".gif";
        }

        return null;
    }

    private static string CopyToTemp(string sourcePath)
    {
        string tempFile = Path.Combine(Path.GetTempPath(), $"SmartBrowserSearch_favicons_{Guid.NewGuid():N}.db");
        using FileStream source = new(sourcePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using FileStream dest = new(tempFile, FileMode.Create, FileAccess.Write, FileShare.None);
        source.CopyTo(dest);
        return tempFile;
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Ignore cleanup errors on temp snapshot files
        }
    }
}
