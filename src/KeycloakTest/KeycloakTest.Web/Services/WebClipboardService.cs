using KeycloakTest.Shared.Services;
using Microsoft.JSInterop;

namespace KeycloakTest.Web.Services;

public sealed class WebClipboardService : IClipboardService
{
    private readonly IJSRuntime _jsRuntime;

    public WebClipboardService(IJSRuntime jsRuntime)
    {
        _jsRuntime = jsRuntime;
    }

    public Task SetTextAsync(string text)
    {
        return _jsRuntime.InvokeVoidAsync("navigator.clipboard.writeText", text ?? string.Empty).AsTask();
    }
}
