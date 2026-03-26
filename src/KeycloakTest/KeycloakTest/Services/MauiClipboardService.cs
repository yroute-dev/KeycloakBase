using KeycloakTest.Shared.Services;
using Microsoft.Maui.ApplicationModel.DataTransfer;

namespace KeycloakTest.Services;

public sealed class MauiClipboardService : IClipboardService
{
    public Task SetTextAsync(string text)
    {
        return Clipboard.Default.SetTextAsync(text ?? string.Empty);
    }
}
