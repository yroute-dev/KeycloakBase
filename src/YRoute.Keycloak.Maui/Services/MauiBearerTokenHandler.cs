using Microsoft.Maui.Storage;
using System.Net.Http.Headers;

namespace YRoute.Keycloak.Maui.Services;

public sealed class MauiBearerTokenHandler : DelegatingHandler
{
    private const string AccessTokenKey = "maui_access_token";

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var accessToken = await SecureStorage.Default.GetAsync(AccessTokenKey);
        if (!string.IsNullOrWhiteSpace(accessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return await base.SendAsync(request, cancellationToken);
    }
}
