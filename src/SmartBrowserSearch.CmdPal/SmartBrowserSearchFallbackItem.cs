using Microsoft.CommandPalette.Extensions.Toolkit;
using SmartBrowserSearch.Core.Models;

namespace SmartBrowserSearch.CmdPal;

internal sealed partial class SmartBrowserSearchFallbackItem : FallbackCommandItem
{
    private static readonly IconInfo DefaultAppIcon = IconHelpers.FromRelativePath("Assets\\SmartBrowserSearch.png");

    public SmartBrowserSearchFallbackItem()
        : base(Localization.ExtensionName, "com.booyuangit.smartbrowsersearch.fallback")
    {
        Title = string.Empty;
        Subtitle = string.Empty;
        Icon = DefaultAppIcon;
    }

    public override void UpdateQuery(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            Command = new NoOpCommand();
            Title = string.Empty;
            Subtitle = string.Empty;
            Icon = DefaultAppIcon;
            MoreCommands = [];
            return;
        }

        List<ScoredEntry> matches = BrowserSearchService.Instance.Search(query);
        if (matches.Count == 0)
        {
            Command = new NoOpCommand();
            Title = string.Empty;
            Subtitle = string.Empty;
            Icon = DefaultAppIcon;
            MoreCommands = [];
            return;
        }

        BrowserEntry top = matches[0].Entry;
        string title = string.IsNullOrWhiteSpace(top.Title) ? top.Url : top.Title;
        string? favicon = BrowserSearchService.Instance.ResolveFavicon(top.Url);

        Command = new OpenUrlCommand(top.Url) { Name = Localization.OpenUrlActionName };
        Title = title;
        Subtitle = top.VisitCount > 0 ? $"[{top.VisitCount}x] {top.Url}" : top.Url;
        Icon = favicon is not null ? new IconInfo(favicon) : DefaultAppIcon;
        MoreCommands =
        [
            new CommandContextItem(new CopyTextCommand(top.Url)) { Title = Localization.CopyUrl },
            new CommandContextItem(new CopyTextCommand($"[{title}]({top.Url})")) { Title = Localization.CopyMarkdown }
        ];
    }
}
