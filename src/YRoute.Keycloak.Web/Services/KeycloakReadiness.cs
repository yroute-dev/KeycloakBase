using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace YRoute.Keycloak.Web.Services;

public sealed class KeycloakReadiness
{
    public bool IsReady { get; set; }
    public string? LastError { get; set; }
}

public sealed class KeycloakReadinessService : BackgroundService
{
    private readonly IConfiguration _configuration;
    private readonly KeycloakReadiness _readiness;
    private readonly ILogger<KeycloakReadinessService> _logger;

    public KeycloakReadinessService(
        IConfiguration configuration,
        KeycloakReadiness readiness,
        ILogger<KeycloakReadinessService> logger)
    {
        _configuration = configuration;
        _readiness = readiness;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var authority = _configuration["Keycloak:Authority"] ?? "http://localhost:8080";
        var realm = _configuration["Keycloak:Realm"] ?? "master";

        if (!authority.Contains("/realms/"))
        {
            authority = $"{authority.TrimEnd('/')}/realms/{realm}";
        }

        var metadataUrl = $"{authority}/.well-known/openid-configuration";

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var handler = new HttpClientHandler
                {
                    AllowAutoRedirect = false,
                    UseProxy = false,
                    AutomaticDecompression = DecompressionMethods.None
                };
                using var client = new HttpClient(handler)
                {
                    DefaultRequestVersion = HttpVersion.Version11,
                    DefaultVersionPolicy = HttpVersionPolicy.RequestVersionExact
                };
                client.DefaultRequestHeaders.ConnectionClose = true;
                client.DefaultRequestHeaders.AcceptEncoding.Clear();

                using var response = await client.GetAsync(metadataUrl, stoppingToken);
                if (response.IsSuccessStatusCode)
                {
                    _readiness.IsReady = true;
                    _readiness.LastError = null;
                    return;
                }

                _readiness.IsReady = false;
                _readiness.LastError = $"{(int)response.StatusCode} {response.ReasonPhrase}";
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _readiness.IsReady = false;
                _readiness.LastError = ex.Message;
                _logger.LogWarning(ex, "Keycloak readiness check failed");
            }

            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
    }
}
