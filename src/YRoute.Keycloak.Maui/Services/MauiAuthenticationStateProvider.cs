using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Maui.Storage;

namespace YRoute.Keycloak.Maui.Services;

public sealed class MauiAuthenticationStateProvider : AuthenticationStateProvider
{
    private const string AccessTokenKey = "maui_access_token";
    private const string IdTokenKey = "maui_id_token";
    private const string RefreshTokenKey = "maui_refresh_token";
    private const string ExpiresAtKey = "maui_expires_at";

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var idToken = await SecureStorage.Default.GetAsync(IdTokenKey);
        if (string.IsNullOrWhiteSpace(idToken))
        {
            return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
        }

        var identity = new ClaimsIdentity(ParseClaims(idToken), "oidc");
        return new AuthenticationState(new ClaimsPrincipal(identity));
    }

    public async Task SetTokensAsync(string accessToken, string idToken, string? refreshToken, DateTimeOffset expiresAt)
    {
        await SecureStorage.Default.SetAsync(AccessTokenKey, accessToken);
        await SecureStorage.Default.SetAsync(IdTokenKey, idToken);
        if (!string.IsNullOrWhiteSpace(refreshToken))
        {
            await SecureStorage.Default.SetAsync(RefreshTokenKey, refreshToken);
        }
        await SecureStorage.Default.SetAsync(ExpiresAtKey, expiresAt.ToString("o"));

        await MainThread.InvokeOnMainThreadAsync(() =>
            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync()));
    }

    public async Task ClearAsync()
    {
        SecureStorage.Default.Remove(AccessTokenKey);
        SecureStorage.Default.Remove(IdTokenKey);
        SecureStorage.Default.Remove(RefreshTokenKey);
        SecureStorage.Default.Remove(ExpiresAtKey);
        await MainThread.InvokeOnMainThreadAsync(() =>
            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync()));
    }

    private static IEnumerable<Claim> ParseClaims(string jwt)
    {
        var parts = jwt.Split('.');
        if (parts.Length < 2)
        {
            return Array.Empty<Claim>();
        }

        var payload = parts[1]
            .Replace('-', '+')
            .Replace('_', '/');
        switch (payload.Length % 4)
        {
            case 2: payload += "=="; break;
            case 3: payload += "="; break;
        }

        var bytes = Convert.FromBase64String(payload);
        var claims = new List<Claim>();
        using var document = JsonDocument.Parse(bytes);
        foreach (var property in document.RootElement.EnumerateObject())
        {
            if (property.Value.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in property.Value.EnumerateArray())
                {
                    claims.Add(new Claim(property.Name, item.ToString()));
                }
            }
            else
            {
                claims.Add(new Claim(property.Name, property.Value.ToString()));
            }
        }

        return claims;
    }
}
