using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace YRoute.Keycloak.Web.Services;

public class BearerTokenHandler : DelegatingHandler
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<BearerTokenHandler> _logger;

    public BearerTokenHandler(
        IHttpContextAccessor httpContextAccessor,
        ILogger<BearerTokenHandler> logger)
    {
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var httpContext = _httpContextAccessor.HttpContext;

        if (httpContext?.User?.Identity?.IsAuthenticated == true)
        {
            var accessToken = await httpContext.GetTokenAsync("access_token");

            if (!string.IsNullOrEmpty(accessToken))
            {
                request.Headers.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

                _logger.LogDebug("Access Token zum API-Request hinzugefügt");
            }
            else
            {
                _logger.LogWarning("Kein Access Token verfügbar für authentifizierten Benutzer");
            }

            var timeZone = httpContext.Request.Headers["X-User-Timezone"].FirstOrDefault()
                ?? "Europe/Berlin";
            request.Headers.TryAddWithoutValidation("X-User-Timezone", timeZone);

            var acceptLanguage = httpContext.Request.Headers["Accept-Language"].FirstOrDefault()
                ?? "de-DE";
            request.Headers.TryAddWithoutValidation("Accept-Language", acceptLanguage);
        }

        return await base.SendAsync(request, cancellationToken);
    }
}
