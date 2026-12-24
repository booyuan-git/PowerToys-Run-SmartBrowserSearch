using Microsoft.CommandPalette.Extensions.Toolkit;
using SmartBrowserSearch.Core.Models;

namespace SmartBrowserSearch.CmdPal;

internal sealed partial class SmartBrowserSearchFallbackItem : FallbackCommandItem
{
    private static readonly IconInfo DefaultGlobeIcon = new("\uE774");

    public SmartBrowserSearchFallbackItem()
        : base("Smart Browser Search", "com.booyuangit.smartbrowsersearch.fallback")
    {
        Title = string.Empty;
        Subtitle = string.Empty;
        Icon = DefaultGlobeIcon;
    }

    public override void UpdateQuery(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            Command = new NoOpCommand();
            Title = string.Empty;
            Subtitle = string.Empty;
            Icon = DefaultGlobeIcon;
            MoreCommands = [];
            return;
        }

        List<ScoredEntry> matches = BrowserSearchService.Instance.Search(query);
        if (matches.Count == 0)
        {
            Command = new NoOpCommand();
            Title = string.Empty;
            Subtitle = string.Empty;
            Icon = DefaultGlobeIcon;
            MoreCommands = [];
            return;
        }

        BrowserEntry top = matches[0].Entry;
        string title = string.IsNullOrWhiteSpace(top.Title) ? top.Url : top.Title;
        string? favicon = BrowserSearchService.Instance.ResolveFavicon(top.Url);

        Command = new OpenUrlCommand(top.Url) { Name = "Open URL" };
        Title = title;
        Subtitle = top.VisitCount > 0 ? $"[{top.VisitCount}x] {top.Url}" : top.Url;
        Icon = favicon is not null ? new IconInfo(favicon) : DefaultGlobeIcon;
        MoreCommands =
        [
            new CommandContextItem(new CopyTextCommand(top.Url)) { Title = "Copy URL" },
            new CommandContextItem(new CopyTextCommand($"[{title}]({top.Url})")) { Title = "Copy as Markdown Link" }
        ];
    }
}
