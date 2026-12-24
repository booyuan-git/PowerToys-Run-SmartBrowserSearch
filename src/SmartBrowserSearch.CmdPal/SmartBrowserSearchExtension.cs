using System.Runtime.InteropServices;
using Microsoft.CommandPalette.Extensions;

namespace SmartBrowserSearch.CmdPal;

[ComVisible(true)]
[Guid("7E2B8D41-3C5A-4F92-8B1E-6A4D9C0F2E18")]
[ComDefaultInterface(typeof(IExtension))]
public sealed partial class SmartBrowserSearchExtension : IExtension, IDisposable
{
    private readonly ManualResetEvent _extensionDisposedEvent;
    private readonly SmartBrowserSearchCommandsProvider _provider = new();

    public SmartBrowserSearchExtension(ManualResetEvent extensionDisposedEvent)
    {
        _extensionDisposedEvent = extensionDisposedEvent;
    }

    public object? GetProvider(ProviderType providerType)
    {
        return providerType switch
        {
            ProviderType.Commands => _provider,
            _ => null
        };
    }

    public void Dispose()
    {
        _provider.Dispose();
        _extensionDisposedEvent.Set();
    }
}
