using System.Text.Json;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;

namespace YRoute.Keycloak.Maui.Services;

public sealed class MauiOidcCallbackHandler
{
    private readonly MauiOidcState _state;
    private readonly MauiAuthenticationStateProvider _authStateProvider;
    private readonly ILogger<MauiOidcCallbackHandler> _logger;

    public MauiOidcCallbackHandler(
        MauiOidcState state,
        AuthenticationStateProvider authenticationStateProvider,
        ILogger<MauiOidcCallbackHandler> logger)
    {
        _state = state;
        _authStateProvider = (MauiAuthenticationStateProvider)authenticationStateProvider;
        _logger = logger;
    }

    public async Task HandleAsync(Uri uri)
    {
        try
        {
            _logger.LogInformation("OIDC callback received: {Uri}", uri);
            if (string.IsNullOrWhiteSpace(_state.CodeVerifier)
                || string.IsNullOrWhiteSpace(_state.Authority)
                || string.IsNullOrWhiteSpace(_state.ClientId)
                || string.IsNullOrWhiteSpace(_state.RedirectUri))
            {
                _logger.LogWarning("OIDC callback ignored: missing pending state");
                await ShowErrorAsync("OIDC callback ignored: missing pending state");
                return;
            }

            var query = ParseQuery(uri.Query);
            if (!query.TryGetValue("code", out var code) || string.IsNullOrWhiteSpace(code))
            {
                _logger.LogWarning("OIDC callback ignored: missing code");
                await ShowErrorAsync("OIDC callback ignored: missing code");
                return;
            }

            if (!string.IsNullOrWhiteSpace(_state.State)
                && query.TryGetValue("state", out var returnedState)
                && !string.Equals(returnedState, _state.State, StringComparison.Ordinal))
            {
                _logger.LogWarning("OIDC callback ignored: state mismatch");
                await ShowErrorAsync("OIDC callback ignored: state mismatch");
                return;
            }

            var tokenEndpoint = $"{_state.Authority}/protocol/openid-connect/token";
            using var httpClient = new HttpClient();
            var form = new Dictionary<string, string>
            {
                ["grant_type"] = "authorization_code",
                ["client_id"] = _state.ClientId,
                ["code"] = code,
                ["redirect_uri"] = _state.RedirectUri,
                ["code_verifier"] = _state.CodeVerifier
            };

            using var response = await httpClient.PostAsync(tokenEndpoint, new FormUrlEncodedContent(form));
            _logger.LogInformation("OIDC token response: {StatusCode}", (int)response.StatusCode);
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
            await MainThread.InvokeOnMainThreadAsync(() =>
                _authStateProvider.SetTokensAsync(accessToken, idToken, refreshToken, expiresAt));
            _state.Clear();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "OIDC callback failed");
            await ShowErrorAsync(ex.Message);
        }
    }

    private static Task ShowErrorAsync(string message)
    {
        return MainThread.InvokeOnMainThreadAsync(async () =>
        {
            if (Application.Current?.MainPage != null)
            {
                await Application.Current.MainPage.DisplayAlert("Anmeldung fehlgeschlagen", message, "OK");
            }
        });
    }

    private static Dictionary<string, string> ParseQuery(string query)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(query))
        {
            return result;
        }

        var trimmed = query.TrimStart('?');
        foreach (var pair in trimmed.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            var key = Uri.UnescapeDataString(parts[0]);
            var value = parts.Length > 1 ? Uri.UnescapeDataString(parts[1]) : string.Empty;
            result[key] = value;
        }

        return result;
    }
}
