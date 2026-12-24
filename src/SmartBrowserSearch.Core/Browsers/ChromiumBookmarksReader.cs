using System.Text.Json;
using SmartBrowserSearch.Core.Models;

namespace SmartBrowserSearch.Core.Browsers;

public static class ChromiumBookmarksReader
{
    public static List<BrowserEntry> ReadFromFile(
        string bookmarksFilePath,
        string? profileName = null,
        string? browserName = null)
    {
        List<BrowserEntry> results = [];
        if (!File.Exists(bookmarksFilePath))
        {
            return results;
        }

        using FileStream fs = new(bookmarksFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using JsonDocument doc = JsonDocument.Parse(fs);

        if (!doc.RootElement.TryGetProperty("roots", out JsonElement roots) ||
            roots.ValueKind != JsonValueKind.Object)
        {
            return results;
        }

        foreach (JsonProperty rootProp in roots.EnumerateObject())
        {
            if (rootProp.Value.ValueKind == JsonValueKind.Object)
            {
                string? folderName = rootProp.Value.TryGetProperty("name", out JsonElement nameEl)
                    ? nameEl.GetString()
                    : rootProp.Name;
                TraverseNode(rootProp.Value, folderName, profileName, browserName, results);
            }
        }

        return results;
    }

    private static void TraverseNode(
        JsonElement node,
        string? currentFolder,
        string? profileName,
        string? browserName,
        List<BrowserEntry> results)
    {
        string? type = node.TryGetProperty("type", out JsonElement typeEl) ? typeEl.GetString() : null;

        if (string.Equals(type, "url", StringComparison.OrdinalIgnoreCase))
        {
            string? url = node.TryGetProperty("url", out JsonElement urlEl) ? urlEl.GetString() : null;
            if (string.IsNullOrWhiteSpace(url))
            {
                return;
            }

            string title = node.TryGetProperty("name", out JsonElement titleEl)
                ? titleEl.GetString() ?? string.Empty
                : string.Empty;

            DateTimeOffset? dateAdded = null;
            if (node.TryGetProperty("date_last_used", out JsonElement lastUsedEl) &&
                TryParseChromeTime(lastUsedEl.GetString(), out DateTimeOffset lastUsed))
            {
                dateAdded = lastUsed;
            }
            else if (node.TryGetProperty("date_added", out JsonElement addedEl) &&
                     TryParseChromeTime(addedEl.GetString(), out DateTimeOffset added))
            {
                dateAdded = added;
            }

            results.Add(new BrowserEntry
            {
                Url = url,
                Title = title,
                IsBookmark = true,
                BookmarkFolder = currentFolder,
                LastVisitTime = dateAdded,
                ProfileName = profileName,
                BrowserName = browserName
            });
            return;
        }

        if (node.TryGetProperty("children", out JsonElement children) &&
            children.ValueKind == JsonValueKind.Array)
        {
            string? nodeName = node.TryGetProperty("name", out JsonElement nameEl) ? nameEl.GetString() : null;
            string? nextFolder = string.IsNullOrWhiteSpace(nodeName) ? currentFolder : nodeName;

            foreach (JsonElement child in children.EnumerateArray())
            {
                if (child.ValueKind == JsonValueKind.Object)
                {
                    TraverseNode(child, nextFolder, profileName, browserName, results);
                }
            }
        }
    }

    internal static bool TryParseChromeTime(string? value, out DateTimeOffset result)
    {
        if (long.TryParse(value, out long micros) && micros > 0)
        {
            result = ChromiumTime.FromMicroseconds(micros);
            return true;
        }

        result = default;
        return false;
    }
}

public static class ChromiumTime
{
    private static readonly DateTimeOffset WebKitEpoch = new(1601, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public static DateTimeOffset FromMicroseconds(long webkitMicroseconds)
    {
        if (webkitMicroseconds <= 0)
        {
            return WebKitEpoch;
        }

        // Convert microseconds to ticks (1 tick = 100 ns => 10 ticks per microsecond)
        long ticks = webkitMicroseconds * 10L;
        if (ticks > DateTimeOffset.MaxValue.Ticks - WebKitEpoch.Ticks)
        {
            return DateTimeOffset.MaxValue;
        }

        return WebKitEpoch.AddTicks(ticks);
    }

    public static long ToMicroseconds(DateTimeOffset timestamp)
    {
        long ticks = (timestamp.ToUniversalTime() - WebKitEpoch).Ticks;
        return ticks <= 0 ? 0 : ticks / 10L;
    }
}
