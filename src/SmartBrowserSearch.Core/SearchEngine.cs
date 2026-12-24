using SmartBrowserSearch.Core.Models;

namespace SmartBrowserSearch.Core;

public sealed class SearchEngine
{
    private readonly List<BrowserEntry> _entries;
    private readonly SearchOptions _options;
    private readonly SearchScorer _scorer;

    public int EntryCount => _entries.Count;

    public SearchEngine(
        IEnumerable<BrowserEntry> entries,
        IEnumerable<PredictionEntry>? predictions = null,
        SearchOptions? options = null,
        DateTimeOffset? now = null)
    {
        _options = options ?? new SearchOptions();

        IEnumerable<BrowserEntry> filtered = entries.Where(e =>
            (e.IsBookmark && _options.IncludeBookmarks) ||
            (!e.IsBookmark && _options.IncludeHistory));

        _entries = _options.DeduplicateUrls
            ? EntryDeduplicator.Deduplicate(filtered, _options.ExtraIgnoredQueryParams)
            : filtered.ToList();

        _scorer = new SearchScorer(_options, predictions, now);
    }

    public List<ScoredEntry> Search(string? query)
    {
        int limit = _options.MaxResults <= 0 ? int.MaxValue : _options.MaxResults;

        if (string.IsNullOrWhiteSpace(query))
        {
            return _entries
                .OrderByDescending(e => e.IsBookmark)
                .ThenByDescending(e => e.TypedCount)
                .ThenByDescending(e => e.LastVisitTime ?? DateTimeOffset.MinValue)
                .ThenByDescending(e => e.VisitCount)
                .Take(limit)
                .Select((e, i) => new ScoredEntry(e, Math.Max(1, 50 - i)))
                .ToList();
        }

        List<ScoredEntry> scored = new(Math.Min(_entries.Count, 128));
        foreach (BrowserEntry entry in _entries)
        {
            int score = _scorer.CalculateScore(query, entry);
            if (score <= 0 || score < _options.MinScore)
            {
                continue;
            }

            scored.Add(new ScoredEntry(entry, score));
        }

        scored.Sort(static (a, b) =>
        {
            int cmp = b.Score.CompareTo(a.Score);
            if (cmp != 0) return cmp;
            cmp = b.Entry.TypedCount.CompareTo(a.Entry.TypedCount);
            if (cmp != 0) return cmp;
            return b.Entry.VisitCount.CompareTo(a.Entry.VisitCount);
        });

        if (scored.Count > limit)
        {
            scored.RemoveRange(limit, scored.Count - limit);
        }

        return scored;
    }
}
