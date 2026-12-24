using Microsoft.Win32;
using SmartBrowserSearch.Core;
using SmartBrowserSearch.Core.Browsers;
using SmartBrowserSearch.Core.Models;

namespace SmartBrowserSearch.CmdPal;

internal sealed class BrowserSearchService
{
    private static readonly Lazy<BrowserSearchService> _instance = new(() => new BrowserSearchService());
    public static BrowserSearchService Instance => _instance.Value;

    private readonly object _lock = new();
    private SearchEngine? _engine;
    private FaviconCache? _favicons;
    private bool _loaded;

    public string? ActiveBrowserName { get; private set; }

    public SearchOptions Options { get; } = new()
    {
        MaxResults = 25,
        IncludeHistory = true,
        IncludeBookmarks = true,
        DeduplicateUrls = true,
        BookmarkBonus = 25
    };

    private BrowserSearchService()
    {
    }

    public List<ScoredEntry> Search(string? query)
    {
        EnsureLoaded();
        lock (_lock)
        {
            return _engine?.Search(query) ?? [];
        }
    }

    public string? ResolveFavicon(string url)
    {
        lock (_lock)
        {
            return _favicons?.Resolve(url);
        }
    }

    public void Reload()
    {
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string roamingAppData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        string faviconCacheDir = Path.Combine(localAppData, "SmartBrowserSearch", "Favicons");

        (string browserName, string? userDataDir) = DetectBrowser(localAppData, roamingAppData);
        if (userDataDir is null)
        {
            lock (_lock)
            {
                _engine = new SearchEngine([], options: Options);
                _favicons = null;
                ActiveBrowserName = null;
                _loaded = true;
            }
            return;
        }

        LoadedBrowserData data = ChromiumDataLoader.Load(
            userDataDir,
            browserName: browserName,
            selectedProfileName: null,
            includeHistory: Options.IncludeHistory,
            includeBookmarks: Options.IncludeBookmarks,
            loadFavicons: true,
            faviconCacheDir: faviconCacheDir);

        SearchEngine engine = new(data.Entries, data.Predictions, Options);

        lock (_lock)
        {
            _engine = engine;
            _favicons = data.Favicons;
            ActiveBrowserName = browserName;
            _loaded = true;
        }
    }

    private void EnsureLoaded()
    {
        if (_loaded)
        {
            return;
        }

        lock (_lock)
        {
            if (_loaded)
            {
                return;
            }
        }

        Reload();
    }

    private static (string BrowserName, string? UserDataDir) DetectBrowser(string localAppData, string roamingAppData)
    {
        string? defaultName = GetDefaultBrowserNameFromRegistry();
        if (!string.IsNullOrWhiteSpace(defaultName))
        {
            string? dir = ChromiumPaths.FindExistingUserDataDir(defaultName, localAppData, roamingAppData);
            if (dir is not null)
            {
                return (defaultName, dir);
            }
        }

        string[] fallbacks =
        [
            "Google Chrome",
            "Microsoft Edge",
            "Brave",
            "Vivaldi",
            "Arc",
            "Chromium",
            "Opera",
            "Opera GX"
        ];

        foreach (string candidate in fallbacks)
        {
            string? dir = ChromiumPaths.FindExistingUserDataDir(candidate, localAppData, roamingAppData);
            if (dir is not null)
            {
                return (candidate, dir);
            }
        }

        return (string.Empty, null);
    }

    private static string? GetDefaultBrowserNameFromRegistry()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\https\UserChoice");
            string? progId = key?.GetValue("ProgId") as string;
            if (string.IsNullOrWhiteSpace(progId))
            {
                return null;
            }

            if (progId.StartsWith("ChromeHTML", StringComparison.OrdinalIgnoreCase)) return "Google Chrome";
            if (progId.StartsWith("MSEdgeHTM", StringComparison.OrdinalIgnoreCase)) return "Microsoft Edge";
            if (progId.StartsWith("BraveHTML", StringComparison.OrdinalIgnoreCase)) return "Brave";
            if (progId.StartsWith("VivaldiHTM", StringComparison.OrdinalIgnoreCase)) return "Vivaldi";
            if (progId.StartsWith("OperaStable", StringComparison.OrdinalIgnoreCase)) return "Opera";
            if (progId.StartsWith("OperaGXStable", StringComparison.OrdinalIgnoreCase)) return "Opera GX";
            if (progId.StartsWith("ChromiumHTM", StringComparison.OrdinalIgnoreCase)) return "Chromium";
            if (progId.Contains("Arc", StringComparison.OrdinalIgnoreCase)) return "Arc";
        }
        catch
        {
            // Ignore registry access failures and use fallback browser scan
        }

        return null;
    }
}
