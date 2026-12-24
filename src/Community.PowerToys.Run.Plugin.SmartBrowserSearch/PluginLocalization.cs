using System.Globalization;

namespace Community.PowerToys.Run.Plugin.SmartBrowserSearch;

internal static class PluginLocalization
{
    private static bool IsChinese =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("zh", StringComparison.OrdinalIgnoreCase);

    public static string PluginName => "Smart Browser Search";
    public static string PluginDescription => IsChinese ? "搜索浏览器历史和书签" : "Search browser history and bookmarks";

    public static string MaxResultsLabel => IsChinese ? "最大结果数" : "Maximum number of results";
    public static string MaxResultsDesc => IsChinese
        ? "最多显示的结果数量。设为 0 或 -1 表示不限制。"
        : "Maximum number of results to show. Set to 0 or -1 to show all.";

    public static string BrowserProfileLabel => IsChinese ? "浏览器配置 (Profile)" : "Browser profile";
    public static string BrowserProfileDesc => IsChinese
        ? "可选，指定 Profile 名称或文件夹（如 Default、Profile 1）；留空则加载全部。"
        : "Optional profile name or folder (e.g. Default, Profile 1). Leave empty to load all profiles.";

    public static string IncludeBookmarksLabel => IsChinese ? "包含书签" : "Include bookmarks";
    public static string IncludeBookmarksDesc => IsChinese ? "同时搜索浏览器书签。" : "Search browser bookmarks alongside history.";

    public static string IncludeHistoryLabel => IsChinese ? "包含历史记录" : "Include history";
    public static string IncludeHistoryDesc => IsChinese ? "搜索浏览器历史记录。" : "Search browser browsing history.";

    public static string DeduplicateUrlsLabel => IsChinese ? "URL 去重" : "Deduplicate URLs";
    public static string DeduplicateUrlsDesc => IsChinese
        ? "自动移除跟踪参数（如 clickStart、utm_*、qt_source 等）并合并重复项。"
        : "Strip tracking query params (clickStart, utm_*, qt_source, etc.) and merge duplicate entries.";

    public static string ExtraIgnoredParamsLabel => IsChinese ? "额外忽略的查询参数" : "Extra ignored query params";
    public static string ExtraIgnoredParamsDesc => IsChinese
        ? "去重时额外忽略的参数名，使用英文逗号分隔。"
        : "Comma-separated query parameter names to ignore when deduplicating URLs.";

    public static string BookmarkBonusLabel => IsChinese ? "书签加分权重" : "Bookmark score bonus";
    public static string BookmarkBonusDesc => IsChinese
        ? "为书签命中的结果额外增加的排序分值（默认：25）。"
        : "Extra ranking bonus added to bookmarked URLs (default: 25).";

    public static string GlobalScoreBoostLabel => IsChinese ? "全局搜索分数偏移" : "Global score boost";
    public static string GlobalScoreBoostDesc => IsChinese
        ? "在 PowerToys Run 全局搜索中调整浏览器结果的排序权重。"
        : "Optional score offset to rank browser results higher or lower in global PowerToys Run queries.";

    public static string ShowFaviconsLabel => IsChinese ? "显示网站图标" : "Show website favicons";
    public static string ShowFaviconsDesc => IsChinese
        ? "显示浏览器本地缓存的网站图标，而非默认浏览器图标。"
        : "Display each website's cached favicon from the browser instead of the generic browser icon.";

    public static string CopyUrl => IsChinese ? "复制链接 (Ctrl+C)" : "Copy URL (Ctrl+C)";
    public static string CopyMarkdown => IsChinese ? "复制为 Markdown 链接 (Ctrl+M)" : "Copy as Markdown Link (Ctrl+M)";
    public static string BookmarkTag => IsChinese ? "书签" : "Bookmark";
}
