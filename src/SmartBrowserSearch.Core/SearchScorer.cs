using SmartBrowserSearch.Core.Models;

namespace SmartBrowserSearch.Core;

public sealed class SearchScorer
{
    private static readonly char[] TokenSeparators = [' ', '\t'];
    private static readonly char[] WordBoundaryChars = ['/', '-', '_', '.', ':', '?', '&', '=', ' ', '(', ')', '[', ']', '|'];

    private readonly SearchOptions _options;
    private readonly Dictionary<string, List<PredictionEntry>> _predictionsByText;
    private readonly DateTimeOffset _now;

    public SearchScorer(
        SearchOptions options,
        IEnumerable<PredictionEntry>? predictions = null,
        DateTimeOffset? now = null)
    {
        _options = options;
        _now = now ?? DateTimeOffset.UtcNow;
        _predictionsByText = new Dictionary<string, List<PredictionEntry>>(StringComparer.OrdinalIgnoreCase);

        if (predictions is not null)
        {
            foreach (PredictionEntry pred in predictions)
            {
                if (string.IsNullOrWhiteSpace(pred.UserText) || string.IsNullOrWhiteSpace(pred.Url))
                {
                    continue;
                }

                string key = pred.UserText.Trim();
                if (!_predictionsByText.TryGetValue(key, out List<PredictionEntry>? list))
                {
                    list = [];
                    _predictionsByText[key] = list;
                }

                list.Add(pred);
            }
        }
    }

    public int CalculateScore(string rawQuery, BrowserEntry entry)
    {
        string trimmedQuery = rawQuery.Trim();
        if (trimmedQuery.Length == 0)
        {
            return 0;
        }

        string[] tokens = trimmedQuery.Split(TokenSeparators, StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length == 0)
        {
            return 0;
        }

        string title = entry.Title ?? string.Empty;
        string url = entry.Url ?? string.Empty;
        string host = UrlNormalizer.GetHost(url);
        string hostAndPath = UrlNormalizer.GetHostAndPath(url);

        // Multi-token AND matching: every token must match title or URL.
        double matchScore = 0.0;
        foreach (string token in tokens)
        {
            double tokenScore = ScoreToken(token, title, url, host, hostAndPath);
            if (tokenScore <= 0.0)
            {
                return 0;
            }

            matchScore += tokenScore;
        }

        matchScore /= tokens.Length;

        // Bonus for full query phrase appearing contiguously (when multi-token)
        if (tokens.Length > 1)
        {
            if (title.Contains(trimmedQuery, StringComparison.OrdinalIgnoreCase))
            {
                matchScore += 20.0;
            }
            else if (hostAndPath.Contains(trimmedQuery, StringComparison.OrdinalIgnoreCase))
            {
                matchScore += 18.0;
            }
        }

        // Frequency signal: log(1 + visit_count) — avoids runaway huge counts dominating everything
        double frequencyBonus = entry.VisitCount > 0
            ? _options.VisitCountWeight * Math.Log(1.0 + entry.VisitCount)
            : 0.0;

        // Typed signal: Chrome Omnibox heavily rewards URLs the user actually typed before
        double typedBonus = entry.TypedCount > 0
            ? _options.TypedWeight * Math.Log(1.0 + entry.TypedCount)
            : 0.0;

        // Recency signal: exponential decay with configurable half-life
        double recencyBonus = 0.0;
        if (entry.LastVisitTime.HasValue && _options.RecencyMaxBonus > 0 && _options.RecencyHalfLifeDays > 0)
        {
            double ageDays = Math.Max(0.0, (_now - entry.LastVisitTime.Value).TotalDays);
            recencyBonus = _options.RecencyMaxBonus * Math.Pow(0.5, ageDays / _options.RecencyHalfLifeDays);
        }

        // Bookmark bonus
        double bookmarkBonus = entry.IsBookmark ? _options.BookmarkBonus : 0.0;

        // Chrome Network Action Predictor bonus (exact match or query is a prefix of recorded user_text)
        double predictorBonus = CalculatePredictorBonus(trimmedQuery, url, hostAndPath);

        // Gentle penalty for extremely long, query-heavy URLs vs canonical clean repo/home URLs
        int queryLength = url.IndexOf('?') is int qIdx && qIdx >= 0 ? url.Length - qIdx : 0;
        double noisePenalty = queryLength > 60 ? Math.Min(12.0, (queryLength - 60) / 15.0) : 0.0;

        double total = matchScore + frequencyBonus + typedBonus + recencyBonus + bookmarkBonus + predictorBonus - noisePenalty + _options.GlobalScoreBoost;
        return Math.Max(1, (int)Math.Round(total));
    }

    private static double ScoreToken(string token, string title, string url, string host, string hostAndPath)
    {
        double best = 0.0;

        // 1. Host match (e.g. "git.woa.com" or "github")
        if (host.Length > 0)
        {
            if (host.Equals(token, StringComparison.OrdinalIgnoreCase))
            {
                best = Math.Max(best, 95.0);
            }
            else if (host.StartsWith(token, StringComparison.OrdinalIgnoreCase))
            {
                best = Math.Max(best, 80.0);
            }
            else if (ContainsAtWordBoundary(host, token))
            {
                best = Math.Max(best, 70.0);
            }
            else if (host.Contains(token, StringComparison.OrdinalIgnoreCase))
            {
                best = Math.Max(best, 52.0);
            }
        }

        // 2. Path match (very strong for git repos like git.woa.com/.../androws_project/androws)
        if (hostAndPath.Length > host.Length)
        {
            string path = hostAndPath[host.Length..];
            if (ContainsExactPathSegment(path, token))
            {
                best = Math.Max(best, 88.0);
            }
            else if (ContainsAtWordBoundary(path, token))
            {
                best = Math.Max(best, 68.0);
            }
            else if (path.Contains(token, StringComparison.OrdinalIgnoreCase))
            {
                best = Math.Max(best, 50.0);
            }
        }

        // 3. Title match (does NOT unfairly divide by title length!)
        if (title.Length > 0)
        {
            if (title.Equals(token, StringComparison.OrdinalIgnoreCase))
            {
                best = Math.Max(best, 90.0);
            }
            else if (title.StartsWith(token, StringComparison.OrdinalIgnoreCase))
            {
                best = Math.Max(best, 76.0);
            }
            else if (ContainsAtWordBoundary(title, token))
            {
                best = Math.Max(best, 64.0);
            }
            else if (title.Contains(token, StringComparison.OrdinalIgnoreCase))
            {
                best = Math.Max(best, 48.0);
            }
        }

        // 4. Fallback: query string match (weakest)
        if (best <= 0.0 && url.Contains(token, StringComparison.OrdinalIgnoreCase))
        {
            best = 20.0;
        }

        // Small extra bonus when the token appears in both title AND host/path
        bool inTitle = title.Contains(token, StringComparison.OrdinalIgnoreCase);
        bool inHostOrPath = hostAndPath.Contains(token, StringComparison.OrdinalIgnoreCase);
        if (inTitle && inHostOrPath)
        {
            best += 10.0;
        }

        return best;
    }

    private double CalculatePredictorBonus(string query, string url, string hostAndPath)
    {
        if (_predictionsByText.Count == 0)
        {
            return 0.0;
        }

        double bestBonus = 0.0;

        if (_predictionsByText.TryGetValue(query, out List<PredictionEntry>? exactList))
        {
            foreach (PredictionEntry p in exactList)
            {
                if (UrlMatches(p.Url, url, hostAndPath))
                {
                    bestBonus = Math.Max(bestBonus, _options.PredictorExactBonus + Math.Min(30.0, Math.Log(1.0 + p.Hits) * 8.0));
                }
            }
        }

        if (bestBonus > 0.0 || query.Length < 2)
        {
            return bestBonus;
        }

        // Prefix match on predictor user_text (e.g. typed "androws" and predictor has "androw" or "androws git")
        foreach ((string userText, List<PredictionEntry> list) in _predictionsByText)
        {
            if (userText.StartsWith(query, StringComparison.OrdinalIgnoreCase) ||
                query.StartsWith(userText, StringComparison.OrdinalIgnoreCase))
            {
                foreach (PredictionEntry p in list)
                {
                    if (UrlMatches(p.Url, url, hostAndPath))
                    {
                        bestBonus = Math.Max(bestBonus, _options.PredictorPrefixBonus + Math.Min(15.0, Math.Log(1.0 + p.Hits) * 5.0));
                    }
                }
            }
        }

        return bestBonus;
    }

    private static bool UrlMatches(string predictedUrl, string entryUrl, string entryHostAndPath)
    {
        if (string.Equals(predictedUrl, entryUrl, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return string.Equals(UrlNormalizer.GetHostAndPath(predictedUrl), entryHostAndPath, StringComparison.OrdinalIgnoreCase);
    }

    private static bool ContainsExactPathSegment(string path, string token)
    {
        ReadOnlySpan<char> span = path.AsSpan();
        int start = 0;

        while (start < span.Length)
        {
            int slash = span[start..].IndexOf('/');
            ReadOnlySpan<char> segment = slash >= 0 ? span.Slice(start, slash) : span[start..];

            if (segment.Equals(token.AsSpan(), StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (slash < 0)
            {
                break;
            }

            start += slash + 1;
        }

        return false;
    }

    private static bool ContainsAtWordBoundary(string text, string token)
    {
        int idx = 0;
        while (idx <= text.Length - token.Length)
        {
            int found = text.IndexOf(token, idx, StringComparison.OrdinalIgnoreCase);
            if (found < 0)
            {
                return false;
            }

            if (found == 0 || Array.IndexOf(WordBoundaryChars, text[found - 1]) >= 0)
            {
                return true;
            }

            idx = found + 1;
        }

        return false;
    }
}
