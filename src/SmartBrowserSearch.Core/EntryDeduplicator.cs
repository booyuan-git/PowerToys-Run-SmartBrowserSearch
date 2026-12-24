using SmartBrowserSearch.Core.Models;

namespace SmartBrowserSearch.Core;

public static class EntryDeduplicator
{
    public static List<BrowserEntry> Deduplicate(
        IEnumerable<BrowserEntry> entries,
        IReadOnlyCollection<string>? extraIgnoredParams = null)
    {
        Dictionary<string, BrowserEntry> byNormalizedUrl = new(StringComparer.Ordinal);

        foreach (BrowserEntry entry in entries)
        {
            if (string.IsNullOrWhiteSpace(entry.Url))
            {
                continue;
            }

            string key = UrlNormalizer.Normalize(entry.Url, extraIgnoredParams);
            if (!byNormalizedUrl.TryGetValue(key, out BrowserEntry? existing))
            {
                byNormalizedUrl[key] = entry;
            }
            else
            {
                byNormalizedUrl[key] = Merge(existing, entry);
            }
        }

        return byNormalizedUrl.Values.ToList();
    }

    private static BrowserEntry Merge(BrowserEntry a, BrowserEntry b)
    {
        bool isBookmark = a.IsBookmark || b.IsBookmark;
        long totalVisits = a.VisitCount + b.VisitCount;
        long totalTyped = a.TypedCount + b.TypedCount;

        DateTimeOffset? latestVisit = (a.LastVisitTime, b.LastVisitTime) switch
        {
            (null, var y) => y,
            (var x, null) => x,
            (var x, var y) => x >= y ? x : y
        };

        // Prefer bookmark URL (usually cleaner), otherwise the shorter/canonical URL.
        string url = (a.IsBookmark, b.IsBookmark) switch
        {
            (true, false) => a.Url,
            (false, true) => b.Url,
            _ => a.Url.Length <= b.Url.Length ? a.Url : b.Url
        };

        // Prefer non-empty bookmark title, otherwise whichever entry has a non-empty title (latest first).
        string title = PickBestTitle(a, b);

        string? folder = a.IsBookmark && !string.IsNullOrEmpty(a.BookmarkFolder)
            ? a.BookmarkFolder
            : b.BookmarkFolder;

        return new BrowserEntry
        {
            Url = url,
            Title = title,
            VisitCount = totalVisits,
            TypedCount = totalTyped,
            LastVisitTime = latestVisit,
            IsBookmark = isBookmark,
            BookmarkFolder = folder,
            ProfileName = a.ProfileName ?? b.ProfileName,
            BrowserName = a.BrowserName ?? b.BrowserName
        };
    }

    private static string PickBestTitle(BrowserEntry a, BrowserEntry b)
    {
        bool aHas = !string.IsNullOrWhiteSpace(a.Title);
        bool bHas = !string.IsNullOrWhiteSpace(b.Title);

        if (aHas && !bHas) return a.Title;
        if (bHas && !aHas) return b.Title;
        if (!aHas && !bHas) return string.Empty;

        if (a.IsBookmark && !b.IsBookmark) return a.Title;
        if (b.IsBookmark && !a.IsBookmark) return b.Title;

        if (a.LastVisitTime.HasValue && b.LastVisitTime.HasValue)
        {
            return a.LastVisitTime >= b.LastVisitTime ? a.Title : b.Title;
        }

        return a.Title;
    }
}
