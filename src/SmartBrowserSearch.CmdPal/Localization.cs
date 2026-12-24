using System.Globalization;

namespace SmartBrowserSearch.CmdPal;

internal static class Localization
{
    private static readonly bool IsChinese =
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("zh", StringComparison.OrdinalIgnoreCase);

    public static string ExtensionName => IsChinese ? "浏览器搜索" : "Browser Search";
    public static string ExtensionSubtitle => IsChinese ? "搜索浏览器历史和书签" : "Search browser history and bookmarks";
    public static string SearchPlaceholder => IsChinese ? "搜索历史记录和书签..." : "Search history and bookmarks...";
    public static string OpenActionName => IsChinese ? "打开" : "Open";
    public static string OpenUrlActionName => IsChinese ? "打开链接" : "Open URL";
    public static string CopyUrl => IsChinese ? "复制链接" : "Copy URL";
    public static string CopyMarkdown => IsChinese ? "复制为 Markdown 链接" : "Copy as Markdown Link";
    public static string BookmarkTag => IsChinese ? "书签" : "Bookmark";
    public static string ReloadName => IsChinese ? "刷新浏览器数据" : "Reload browser data";
    public static string ReloadTitle => IsChinese ? "刷新历史与书签" : "Reload history & bookmarks";
    public static string ReloadSubtitleRescan => IsChinese ? "重新扫描已安装的浏览器" : "Rescan installed browsers";
    public static string ReloadSubtitleSource(string browserName) =>
        IsChinese ? $"来源：{browserName}" : $"Source: {browserName}";
}
