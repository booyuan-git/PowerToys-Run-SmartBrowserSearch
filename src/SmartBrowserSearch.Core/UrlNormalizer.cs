using System.Text;

namespace SmartBrowserSearch.Core;

public static class UrlNormalizer
{
    private static readonly HashSet<string> DefaultIgnoredParams = new(StringComparer.OrdinalIgnoreCase)
    {
        // Generic analytics / tracking
        "utm_source", "utm_medium", "utm_campaign", "utm_term", "utm_content", "utm_id",
        "fbclid", "gclid", "msclkid", "dclid", "yclid",
        "spm", "scm", "ref", "referrer", "from", "share_source",
        "timestamp", "ts", "_",

        // WeCom / QQ Docs tracking params (common in Chinese enterprise workflows)
        "clickstart", "qt_source", "qt_report_identifier", "scode", "version", "platform",
        "clientversion", "lang"
    };

    private static readonly string[] IgnoredPrefixes =
    [
        "utm_",
        "ga_"
    ];

    public static string Normalize(string rawUrl, IReadOnlyCollection<string>? extraIgnoredParams = null)
    {
        if (string.IsNullOrWhiteSpace(rawUrl))
        {
            return string.Empty;
        }

        string trimmed = rawUrl.Trim();
        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out Uri? uri))
        {
            return trimmed.TrimEnd('/').ToLowerInvariant();
        }

        // Only normalize http/https URLs aggressively
        if (uri.Scheme is not ("http" or "https"))
        {
            return trimmed.TrimEnd('/').ToLowerInvariant();
        }

        string host = uri.Host.ToLowerInvariant();
        if (host.StartsWith("www.", StringComparison.Ordinal))
        {
            host = host[4..];
        }

        string portPart = uri.IsDefaultPort ? string.Empty : $":{uri.Port}";
        string path = uri.AbsolutePath.TrimEnd('/');
        if (path.Length == 0)
        {
            path = "/";
        }

        string queryPart = NormalizeQuery(uri.Query, extraIgnoredParams);

        var sb = new StringBuilder(host.Length + portPart.Length + path.Length + queryPart.Length + 1);
        sb.Append(host);
        sb.Append(portPart);
        sb.Append(path.ToLowerInvariant());
        if (queryPart.Length > 0)
        {
            sb.Append('?');
            sb.Append(queryPart);
        }

        return sb.ToString();
    }

    public static string GetHostAndPath(string rawUrl)
    {
        if (string.IsNullOrWhiteSpace(rawUrl))
        {
            return string.Empty;
        }

        if (!Uri.TryCreate(rawUrl.Trim(), UriKind.Absolute, out Uri? uri))
        {
            return rawUrl.Trim().TrimEnd('/').ToLowerInvariant();
        }

        string host = uri.Host.ToLowerInvariant();
        if (host.StartsWith("www.", StringComparison.Ordinal))
        {
            host = host[4..];
        }

        string portPart = uri.IsDefaultPort ? string.Empty : $":{uri.Port}";
        string path = uri.AbsolutePath.TrimEnd('/');
        if (path.Length == 0)
        {
            path = "/";
        }

        return $"{host}{portPart}{path.ToLowerInvariant()}";
    }

    public static string GetHost(string rawUrl)
    {
        if (Uri.TryCreate(rawUrl.Trim(), UriKind.Absolute, out Uri? uri))
        {
            string host = uri.Host.ToLowerInvariant();
            return host.StartsWith("www.", StringComparison.Ordinal) ? host[4..] : host;
        }

        return string.Empty;
    }

    private static string NormalizeQuery(string query, IReadOnlyCollection<string>? extraIgnoredParams)
    {
        if (string.IsNullOrEmpty(query) || query == "?")
        {
            return string.Empty;
        }

        HashSet<string>? extraSet = extraIgnoredParams is { Count: > 0 }
            ? new HashSet<string>(extraIgnoredParams.Select(p => p.Trim()).Where(p => p.Length > 0), StringComparer.OrdinalIgnoreCase)
            : null;

        string stripped = query[0] == '?' ? query[1..] : query;
        string[] pairs = stripped.Split('&', StringSplitOptions.RemoveEmptyEntries);
        List<string> kept = new(pairs.Length);

        foreach (string pair in pairs)
        {
            int eqIndex = pair.IndexOf('=');
            string key = eqIndex >= 0 ? pair[..eqIndex] : pair;
            string decodedKey = Uri.UnescapeDataString(key);

            if (ShouldIgnoreParam(decodedKey, extraSet))
            {
                continue;
            }

            kept.Add(pair);
        }

        if (kept.Count == 0)
        {
            return string.Empty;
        }

        kept.Sort(StringComparer.OrdinalIgnoreCase);
        return string.Join('&', kept);
    }

    private static bool ShouldIgnoreParam(string key, HashSet<string>? extraSet)
    {
        if (DefaultIgnoredParams.Contains(key))
        {
            return true;
        }

        if (extraSet is not null && extraSet.Contains(key))
        {
            return true;
        }

        foreach (string prefix in IgnoredPrefixes)
        {
            if (key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
