using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace YRoute.Keycloak.Web.Services;

/// <summary>
/// Automatische, nicht interaktive Tokenaktualisierung mittels Cookie-Events.
/// Basiert auf dem .NET 10 CookieOidcRefresher-Pattern.
/// </summary>
public sealed class CookieOidcRefresher(
    IOptionsMonitor<OpenIdConnectOptions> oidcOptionsMonitor,
    ILogger<CookieOidcRefresher> logger)
{
    public async Task ValidateOrRefreshCookieAsync(
        CookieValidatePrincipalContext validateContext, string oidcScheme)
    {
        var expiresAt = validateContext.Properties.GetTokenValue("expires_at");
        if (string.IsNullOrEmpty(expiresAt)
            || !DateTimeOffset.TryParse(expiresAt, CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out var expires))
        {
            return;
        }

        if (expires - DateTimeOffset.UtcNow > TimeSpan.FromMinutes(1))
        {
            return;
        }

        var refreshToken = validateContext.Properties.GetTokenValue("refresh_token");
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return;
        }

        var oidcOptions = oidcOptionsMonitor.Get(oidcScheme);

        var oidcConfiguration = await oidcOptions.ConfigurationManager!
            .GetConfigurationAsync(validateContext.HttpContext.RequestAborted);

        var tokenEndpoint = oidcConfiguration.TokenEndpoint
            ?? throw new InvalidOperationException("Cannot refresh cookie: TokenEndpoint missing from OIDC configuration.");

        var tokenRequest = new Dictionary<string, string>
        {
            ["grant_type"] = "refresh_token",
            ["client_id"] = oidcOptions.ClientId!,
            ["client_secret"] = oidcOptions.ClientSecret ?? string.Empty,
            ["refresh_token"] = refreshToken,
            ["scope"] = string.Join(" ", oidcOptions.Scope),
        };

        logger.LogDebug("Refreshing OIDC token via {TokenEndpoint}", tokenEndpoint);

        var response = await oidcOptions.Backchannel.PostAsync(
            tokenEndpoint,
            new FormUrlEncodedContent(tokenRequest),
            validateContext.HttpContext.RequestAborted);

        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("Token refresh failed with status {StatusCode}. Rejecting principal.",
                response.StatusCode);
            validateContext.RejectPrincipal();
            return;
        }

        var message = new OpenIdConnectMessage(
            await response.Content.ReadAsStringAsync(validateContext.HttpContext.RequestAborted));

        // Validate the ID token if present, otherwise keep existing claims.
        ClaimsPrincipal? newPrincipal = null;
        if (!string.IsNullOrEmpty(message.IdToken))
        {
            var validationParameters = oidcOptions.TokenValidationParameters.Clone();
            validationParameters.ValidIssuer ??= oidcConfiguration.Issuer;
            validationParameters.IssuerSigningKeys = oidcConfiguration.SigningKeys;

            // Nonce is not required for token refresh
            var tokenHandler = oidcOptions.TokenHandler
                ?? new JsonWebTokenHandler();

            if (tokenHandler is JsonWebTokenHandler jsonHandler)
            {
                var result = await jsonHandler.ValidateTokenAsync(message.IdToken, validationParameters);
                if (result.IsValid)
                {
                    newPrincipal = new ClaimsPrincipal(result.ClaimsIdentity);
                }
                else
                {
                    logger.LogWarning("ID token validation failed during refresh: {Exception}",
                        result.Exception?.Message);
                }
            }
            else if (tokenHandler is JwtSecurityTokenHandler jwtHandler)
            {
                newPrincipal = jwtHandler.ValidateToken(message.IdToken, validationParameters, out _);
            }
        }

        // Update tokens
        validateContext.Properties.StoreTokens([
            new AuthenticationToken { Name = "access_token", Value = message.AccessToken! },
            new AuthenticationToken
            {
                Name = "refresh_token",
                Value = message.RefreshToken ?? refreshToken
            },
            new AuthenticationToken
            {
                Name = "id_token",
                Value = message.IdToken
                    ?? validateContext.Properties.GetTokenValue("id_token")
                    ?? string.Empty
            },
            new AuthenticationToken
            {
                Name = "expires_at",
                Value = DateTimeOffset.UtcNow.AddSeconds(
                    int.TryParse(message.ExpiresIn, out var expiresIn) ? expiresIn : 300
                ).ToString("o", CultureInfo.InvariantCulture)
            },
        ]);

        if (newPrincipal is not null)
        {
            validateContext.ReplacePrincipal(newPrincipal);
        }

        validateContext.ShouldRenew = true;

        logger.LogDebug("OIDC token refreshed successfully");
    }
}
