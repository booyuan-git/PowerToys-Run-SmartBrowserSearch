using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.PowerToys.Settings.UI.Library;
using SmartBrowserSearch.Core;
using SmartBrowserSearch.Core.Browsers;
using SmartBrowserSearch.Core.Models;
using Wox.Infrastructure;
using Wox.Plugin;
using Wox.Plugin.Logger;
using BrowserInfo = Wox.Plugin.Common.DefaultBrowserInfo;

namespace Community.PowerToys.Run.Plugin.SmartBrowserSearch;

public sealed class Main : IPlugin, IPluginI18n, ISettingProvider, IContextMenu, IReloadable
{
    public static string PluginID => "4F8A9C2E7B1D4E3FA0C68D2E5B7A193C";
    public string Name => PluginLocalization.PluginName;
    public string Description => PluginLocalization.PluginDescription;

    public string GetTranslatedPluginTitle() => PluginLocalization.PluginName;
    public string GetTranslatedPluginDescription() => PluginLocalization.PluginDescription;

    private const string MaxResultsKey = "MaxResults";
    private const string BrowserProfileKey = "BrowserProfile";
    private const string IncludeBookmarksKey = "IncludeBookmarks";
    private const string IncludeHistoryKey = "IncludeHistory";
    private const string DeduplicateUrlsKey = "DeduplicateUrls";
    private const string ExtraIgnoredQueryParamsKey = "ExtraIgnoredQueryParams";
    private const string BookmarkBonusKey = "BookmarkBonus";
    private const string GlobalScoreBoostKey = "GlobalScoreBoost";
    private const string ShowFaviconsKey = "ShowFavicons";

    private PluginInitContext? _context;
    private SearchEngine? _searchEngine;
    private FaviconCache? _favicons;
    private string? _selectedProfileName;
    private SearchOptions _options = new();
    private bool _showFavicons = true;
    private long _lastReloadTickCount = -300L;
    private string _iconPath = "Images\\SmartBrowserSearch.dark.png";

    public IEnumerable<PluginAdditionalOption> AdditionalOptions =>
    [
        new()
        {
            Key = MaxResultsKey,
            DisplayLabel = PluginLocalization.MaxResultsLabel,
            DisplayDescription = PluginLocalization.MaxResultsDesc,
            PluginOptionType = PluginAdditionalOption.AdditionalOptionType.Numberbox,
            NumberValue = 15
        },
        new()
        {
            Key = BrowserProfileKey,
            DisplayLabel = PluginLocalization.BrowserProfileLabel,
            DisplayDescription = PluginLocalization.BrowserProfileDesc,
            PluginOptionType = PluginAdditionalOption.AdditionalOptionType.Textbox,
            TextValue = string.Empty
        },
        new()
        {
            Key = IncludeBookmarksKey,
            DisplayLabel = PluginLocalization.IncludeBookmarksLabel,
            DisplayDescription = PluginLocalization.IncludeBookmarksDesc,
            PluginOptionType = PluginAdditionalOption.AdditionalOptionType.Checkbox,
            Value = true
        },
        new()
        {
            Key = IncludeHistoryKey,
            DisplayLabel = PluginLocalization.IncludeHistoryLabel,
            DisplayDescription = PluginLocalization.IncludeHistoryDesc,
            PluginOptionType = PluginAdditionalOption.AdditionalOptionType.Checkbox,
            Value = true
        },
        new()
        {
            Key = DeduplicateUrlsKey,
            DisplayLabel = PluginLocalization.DeduplicateUrlsLabel,
            DisplayDescription = PluginLocalization.DeduplicateUrlsDesc,
            PluginOptionType = PluginAdditionalOption.AdditionalOptionType.Checkbox,
            Value = true
        },
        new()
        {
            Key = ExtraIgnoredQueryParamsKey,
            DisplayLabel = PluginLocalization.ExtraIgnoredParamsLabel,
            DisplayDescription = PluginLocalization.ExtraIgnoredParamsDesc,
            PluginOptionType = PluginAdditionalOption.AdditionalOptionType.Textbox,
            TextValue = string.Empty
        },
        new()
        {
            Key = BookmarkBonusKey,
            DisplayLabel = PluginLocalization.BookmarkBonusLabel,
            DisplayDescription = PluginLocalization.BookmarkBonusDesc,
            PluginOptionType = PluginAdditionalOption.AdditionalOptionType.Numberbox,
            NumberValue = 25
        },
        new()
        {
            Key = GlobalScoreBoostKey,
            DisplayLabel = PluginLocalization.GlobalScoreBoostLabel,
            DisplayDescription = PluginLocalization.GlobalScoreBoostDesc,
            PluginOptionType = PluginAdditionalOption.AdditionalOptionType.Numberbox,
            NumberValue = 0
        },
        new()
        {
            Key = ShowFaviconsKey,
            DisplayLabel = PluginLocalization.ShowFaviconsLabel,
            DisplayDescription = PluginLocalization.ShowFaviconsDesc,
            PluginOptionType = PluginAdditionalOption.AdditionalOptionType.Checkbox,
            Value = true
        }
    ];

    public void Init(PluginInitContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _context.API.ThemeChanged += (_, theme) => UpdateIconPath(theme);
        UpdateIconPath(_context.API.GetCurrentTheme());
        LoadBrowserData();
    }

    public void ReloadData()
    {
        if (_context is null)
        {
            return;
        }

        if (Environment.TickCount64 - _lastReloadTickCount >= 300)
        {
            LoadBrowserData();
            _lastReloadTickCount = Environment.TickCount64;
        }
    }

    public Control CreateSettingPanel()
    {
        throw new NotImplementedException();
    }

    public void UpdateSettings(PowerLauncherPluginSettings settings)
    {
        List<PluginAdditionalOption> opts = settings?.AdditionalOptions?.ToList() ?? [];

        _options = new SearchOptions
        {
            MaxResults = (int)(opts.FirstOrDefault(x => x.Key == MaxResultsKey)?.NumberValue ?? 15),
            IncludeBookmarks = opts.FirstOrDefault(x => x.Key == IncludeBookmarksKey)?.Value ?? true,
            IncludeHistory = opts.FirstOrDefault(x => x.Key == IncludeHistoryKey)?.Value ?? true,
            DeduplicateUrls = opts.FirstOrDefault(x => x.Key == DeduplicateUrlsKey)?.Value ?? true,
            BookmarkBonus = opts.FirstOrDefault(x => x.Key == BookmarkBonusKey)?.NumberValue ?? 25,
            GlobalScoreBoost = (int)(opts.FirstOrDefault(x => x.Key == GlobalScoreBoostKey)?.NumberValue ?? 0),
            ExtraIgnoredQueryParams = ParseCsv(opts.FirstOrDefault(x => x.Key == ExtraIgnoredQueryParamsKey)?.TextValue)
        };

        _showFavicons = opts.FirstOrDefault(x => x.Key == ShowFaviconsKey)?.Value ?? true;

        string? profileText = opts.FirstOrDefault(x => x.Key == BrowserProfileKey)?.TextValue;
        _selectedProfileName = string.IsNullOrWhiteSpace(profileText) ? null : profileText.Trim();
    }

    public List<Result> Query(Query query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (_searchEngine is null)
        {
            return [];
        }

        List<ScoredEntry> matches = _searchEngine.Search(query.Search);
        List<Result> results = new(matches.Count);

        string defaultIcon = !string.IsNullOrWhiteSpace(BrowserInfo.IconPath) ? BrowserInfo.IconPath : _iconPath;

        foreach (ScoredEntry match in matches)
        {
            BrowserEntry entry = match.Entry;
            string title = string.IsNullOrWhiteSpace(entry.Title) ? entry.Url : entry.Title;
            string subtitle = FormatSubtitle(entry);
            string icoPath = (_showFavicons ? _favicons?.Resolve(entry.Url) : null) ?? defaultIcon;

            results.Add(new Result
            {
                Title = title,
                SubTitle = subtitle,
                QueryTextDisplay = entry.Url,
                IcoPath = icoPath,
                Score = match.Score,
                ContextData = entry,
                Action = _ => OpenUrl(entry.Url)
            });
        }

        return results;
    }

    public List<ContextMenuResult> LoadContextMenus(Result selectedResult)
    {
        if (selectedResult?.ContextData is not BrowserEntry entry)
        {
            return [];
        }

        string title = string.IsNullOrWhiteSpace(entry.Title) ? entry.Url : entry.Title;
        string markdown = $"[{title}]({entry.Url})";

        return
        [
            new ContextMenuResult
            {
                PluginName = Name,
                Title = PluginLocalization.CopyUrl,
                Glyph = "\xE8C8",
                FontFamily = "Segoe MDL2 Assets",
                AcceleratorKey = Key.C,
                AcceleratorModifiers = ModifierKeys.Control,
                Action = _ => CopyToClipboard(entry.Url)
            },
            new ContextMenuResult
            {
                PluginName = Name,
                Title = PluginLocalization.CopyMarkdown,
                Glyph = "\xE71B",
                FontFamily = "Segoe MDL2 Assets",
                AcceleratorKey = Key.M,
                AcceleratorModifiers = ModifierKeys.Control,
                Action = _ => CopyToClipboard(markdown)
            }
        ];
    }

    private void LoadBrowserData()
    {
        try
        {
            BrowserInfo.UpdateIfTimePassed();

            int waited = 0;
            while (BrowserInfo.Name is null && waited < 500)
            {
                Thread.Sleep(50);
                waited += 50;
            }

            if (BrowserInfo.Name is null)
            {
                Log.Error("Couldn't retrieve default browser name: timeout.", typeof(Main));
                return;
            }

            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string roamingAppData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

            string? userDataDir = ChromiumPaths.FindExistingUserDataDir(BrowserInfo.Name, localAppData, roamingAppData);
            if (userDataDir is null)
            {
                Log.Warn($"Unsupported or missing User Data directory for browser '{BrowserInfo.Name}'.", typeof(Main));
                return;
            }

            string faviconCacheDir = Path.Combine(localAppData, "SmartBrowserSearch", "Favicons");

            LoadedBrowserData data = ChromiumDataLoader.Load(
                userDataDir,
                browserName: BrowserInfo.Name,
                selectedProfileName: _selectedProfileName,
                includeHistory: _options.IncludeHistory,
                includeBookmarks: _options.IncludeBookmarks,
                loadFavicons: _showFavicons,
                faviconCacheDir: faviconCacheDir);

            _favicons = data.Favicons;
            _searchEngine = new SearchEngine(data.Entries, data.Predictions, _options);
            Log.Info($"Loaded {_searchEngine.EntryCount} deduplicated entries and {_favicons?.Count ?? 0} favicons from '{BrowserInfo.Name}'.", typeof(Main));
        }
        catch (Exception ex)
        {
            Log.Exception("Failed to initialize Smart Browser Search.", ex, typeof(Main));
        }
    }

    private void UpdateIconPath(ManagedCommon.Theme theme)
    {
        _iconPath = theme is ManagedCommon.Theme.Light or ManagedCommon.Theme.HighContrastWhite
            ? "Images\\SmartBrowserSearch.light.png"
            : "Images\\SmartBrowserSearch.dark.png";
    }

    private static string FormatSubtitle(BrowserEntry entry)
    {
        List<string> badges = [];
        if (entry.IsBookmark)
        {
            badges.Add(string.IsNullOrWhiteSpace(entry.BookmarkFolder) ? $"★ {PluginLocalization.BookmarkTag}" : $"★ {entry.BookmarkFolder}");
        }

        if (entry.VisitCount > 0)
        {
            badges.Add($"{entry.VisitCount}x");
        }

        return badges.Count > 0
            ? $"[{string.Join(" · ", badges)}] {entry.Url}"
            : entry.Url;
    }

    private static bool OpenUrl(string url)
    {
        if (!Helper.OpenInShell(url))
        {
            Log.Error($"Couldn't open URL '{url}'.", typeof(Main));
            return false;
        }

        return true;
    }

    private static bool CopyToClipboard(string text)
    {
        try
        {
            Clipboard.SetText(text);
            return true;
        }
        catch (Exception ex)
        {
            Log.Exception("Failed to copy text to clipboard.", ex, typeof(Main));
            return false;
        }
    }

    private static string[] ParseCsv(string? csv)
    {
        if (string.IsNullOrWhiteSpace(csv))
        {
            return [];
        }

        return csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}
