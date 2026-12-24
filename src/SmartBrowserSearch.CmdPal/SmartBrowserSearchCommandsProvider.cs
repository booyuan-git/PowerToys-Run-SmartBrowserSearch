using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace SmartBrowserSearch.CmdPal;

public sealed partial class SmartBrowserSearchCommandsProvider : CommandProvider
{
    private readonly ICommandItem[] _topLevelCommands;
    private readonly IFallbackCommandItem[] _fallbackCommands;

    public SmartBrowserSearchCommandsProvider()
    {
        DisplayName = "Smart Browser Search";
        Icon = IconHelpers.FromRelativePath("Assets\\StoreLogo.png");

        _topLevelCommands =
        [
            new CommandItem(new SmartBrowserSearchPage())
            {
                Title = "Smart Browser Search",
                Subtitle = "Search browser history and bookmarks with Omnibox ranking"
            }
        ];

        _fallbackCommands =
        [
            new SmartBrowserSearchFallbackItem()
        ];
    }

    public override ICommandItem[] TopLevelCommands() => _topLevelCommands;

    public override IFallbackCommandItem[] FallbackCommands() => _fallbackCommands;
}
