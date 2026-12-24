using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using SmartBrowserSearch.Core.Models;
using Windows.System;

namespace SmartBrowserSearch.CmdPal;

internal sealed partial class SmartBrowserSearchPage : DynamicListPage
{
    private static readonly IconInfo DefaultAppIcon = IconHelpers.FromRelativePath("Assets\\SmartBrowserSearch.png");
    private static readonly IconInfo RefreshIcon = new("\uE72C");

    private string _currentQuery = string.Empty;

    public SmartBrowserSearchPage()
    {
        Icon = DefaultAppIcon;
        Title = Localization.ExtensionName;
        Name = Localization.OpenActionName;
        PlaceholderText = Localization.SearchPlaceholder;
        ShowDetails = false;
    }

    public override void UpdateSearchText(string oldSearch, string newSearch)
    {
        _currentQuery = newSearch ?? string.Empty;
        RaiseItemsChanged();
    }

    public override IListItem[] GetItems()
    {
        List<ScoredEntry> matches = BrowserSearchService.Instance.Search(_currentQuery);
        List<IListItem> items = new(matches.Count + 1);

        foreach (ScoredEntry match in matches)
        {
            items.Add(CreateListItem(match.Entry));
        }

        if (string.IsNullOrWhiteSpace(_currentQuery))
        {
            items.Add(new ListItem(new AnonymousCommand(() =>
            {
                BrowserSearchService.Instance.Reload();
                RaiseItemsChanged();
            })
            {
                Name = Localization.ReloadName,
                Result = CommandResult.KeepOpen()
            })
            {
                Title = Localization.ReloadTitle,
                Subtitle = BrowserSearchService.Instance.ActiveBrowserName is { Length: > 0 } name
                    ? Localization.ReloadSubtitleSource(name)
                    : Localization.ReloadSubtitleRescan,
                Icon = RefreshIcon
            });
        }

        return items.ToArray();
    }

    internal static ListItem CreateListItem(BrowserEntry entry)
    {
        string title = string.IsNullOrWhiteSpace(entry.Title) ? entry.Url : entry.Title;
        string? favicon = BrowserSearchService.Instance.ResolveFavicon(entry.Url);

        List<Tag> tags = [];
        if (entry.IsBookmark)
        {
            tags.Add(new Tag(string.IsNullOrWhiteSpace(entry.BookmarkFolder) ? Localization.BookmarkTag : entry.BookmarkFolder));
        }

        if (entry.VisitCount > 0)
        {
            tags.Add(new Tag($"{entry.VisitCount}x"));
        }

        return new ListItem(new OpenUrlCommand(entry.Url) { Name = Localization.OpenUrlActionName })
        {
            Title = title,
            Subtitle = entry.Url,
            Icon = favicon is not null ? new IconInfo(favicon) : DefaultAppIcon,
            Tags = tags.ToArray(),
            MoreCommands =
            [
                new CommandContextItem(new CopyTextCommand(entry.Url))
                {
                    Title = Localization.CopyUrl,
                    RequestedShortcut = KeyChordHelpers.FromModifiers(ctrl: true, vkey: VirtualKey.C)
                },
                new CommandContextItem(new CopyTextCommand($"[{title}]({entry.Url})"))
                {
                    Title = Localization.CopyMarkdown,
                    RequestedShortcut = KeyChordHelpers.FromModifiers(ctrl: true, vkey: VirtualKey.M)
                }
            ]
        };
    }
}
