using System.Text.Json;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Authentication;
using YRoute.Keycloak.Base.Services;

namespace YRoute.Keycloak.Maui.Services;

public sealed class MauiAuthNavigationService : IAuthNavigationService
{
    private readonly IConfiguration _configuration;
    private readonly MauiAuthenticationStateProvider _authStateProvider;
    private readonly MauiOidcState _oidcState;

    public MauiAuthNavigationService(
        IConfiguration configuration,
        AuthenticationStateProvider authenticationStateProvider,
        MauiOidcState oidcState)
    {
        _configuration = configuration;
        _authStateProvider = (MauiAuthenticationStateProvider)authenticationStateProvider;
        _oidcState = oidcState;
    }

    public async Task LoginAsync(string returnUrl)
    {
        var authority = _configuration["Keycloak:Authority"] ?? "http://localhost:8080";
        if (DeviceInfo.Platform == DevicePlatform.Android && authority.Contains("localhost", StringComparison.OrdinalIgnoreCase))
        {
            authority = authority.Replace("localhost", "10.0.2.2", StringComparison.OrdinalIgnoreCase);
        }
        var realm = _configuration["Keycloak:Realm"] ?? "master";
        if (!authority.Contains("/realms/"))
        {
            authority = $"{authority.TrimEnd('/')}/realms/{realm}";
        }

        var clientId = _configuration["Keycloak:ClientId"] ?? "maui-client";
        var redirectUri = _configuration["Keycloak:RedirectUri"] ?? "keycloaktest://callback";
        var scope = _configuration["Keycloak:Scope"] ?? "openid profile email offline_access";

        var codeVerifier = PkceHelper.CreateCodeVerifier();
        var codeChallenge = PkceHelper.CreateCodeChallenge(codeVerifier);
        var state = Guid.NewGuid().ToString("N");
        _oidcState.SetPending(codeVerifier, state, authority, clientId, redirectUri);

        var authorizeUrl = $"{authority}/protocol/openid-connect/auth" +
            $"?client_id={Uri.EscapeDataString(clientId)}" +
            $"&redirect_uri={Uri.EscapeDataString(redirectUri)}" +
            "&response_type=code" +
            $"&scope={Uri.EscapeDataString(scope)}" +
            $"&code_challenge={codeChallenge}" +
            "&code_challenge_method=S256" +
            $"&state={state}";

        System.Diagnostics.Debug.WriteLine($"OIDC authorize URL: {authorizeUrl}");

        if (DeviceInfo.Platform == DevicePlatform.WinUI)
        {
            await Launcher.Default.OpenAsync(new Uri(authorizeUrl));
            return;
        }

        var result = await WebAuthenticator.Default.AuthenticateAsync(
            new WebAuthenticatorOptions
            {
                Url = new Uri(authorizeUrl),
                CallbackUrl = new Uri(redirectUri)
            });

        if (!result.Properties.TryGetValue("code", out var code) || string.IsNullOrWhiteSpace(code))
        {
            return;
        }

        if (result.Properties.TryGetValue("state", out var returnedState)
            && !string.Equals(returnedState, state, StringComparison.Ordinal))
        {
            return;
        }

        var tokenEndpoint = $"{authority}/protocol/openid-connect/token";
        using var httpClient = new HttpClient();
        var form = new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["client_id"] = clientId,
            ["code"] = code,
            ["redirect_uri"] = redirectUri,
            ["code_verifier"] = codeVerifier
        };

        using var response = await httpClient.PostAsync(tokenEndpoint, new FormUrlEncodedContent(form));
        response.EnsureSuccessStatusCode();

        using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var accessToken = payload.RootElement.GetProperty("access_token").GetString() ?? string.Empty;
        var idToken = payload.RootElement.GetProperty("id_token").GetString() ?? string.Empty;
        var refreshToken = payload.RootElement.TryGetProperty("refresh_token", out var rt)
            ? rt.GetString()
            : null;
        var expiresIn = payload.RootElement.TryGetProperty("expires_in", out var exp)
            ? exp.GetInt32()
            : 0;

        var expiresAt = DateTimeOffset.UtcNow.AddSeconds(expiresIn);
        await _authStateProvider.SetTokensAsync(accessToken, idToken, refreshToken, expiresAt);
    }

    public async Task RegisterAsync(string returnUrl)
    {
        await LoginAsync(returnUrl);
    }

    public async Task LogoutAsync()
    {
        await _authStateProvider.ClearAsync();
    }
}
