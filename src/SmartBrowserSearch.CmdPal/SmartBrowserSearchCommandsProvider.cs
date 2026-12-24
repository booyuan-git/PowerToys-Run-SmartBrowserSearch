using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace SmartBrowserSearch.CmdPal;

public sealed partial class SmartBrowserSearchCommandsProvider : CommandProvider
{
    private readonly ICommandItem[] _topLevelCommands;
    private readonly IFallbackCommandItem[] _fallbackCommands;

    public SmartBrowserSearchCommandsProvider()
    {
        DisplayName = Localization.ExtensionName;
        Icon = IconHelpers.FromRelativePath("Assets\\SmartBrowserSearch.png");

        _topLevelCommands =
        [
            new CommandItem(new SmartBrowserSearchPage())
            {
                Title = Localization.ExtensionName,
                Subtitle = Localization.ExtensionSubtitle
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
