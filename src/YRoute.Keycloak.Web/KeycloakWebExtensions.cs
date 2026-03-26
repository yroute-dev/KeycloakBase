using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using System.Net;
using System.Security.Claims;
using System.Text.Json;
using YRoute.Keycloak.Base.Services;
using YRoute.Keycloak.Web.Services;

namespace YRoute.Keycloak.Web;

public sealed class KeycloakWebConfiguration
{
    public required string Authority { get; init; }
    public required string Realm { get; init; }
    public required string ClientId { get; init; }
    public bool ClientSecretSet { get; init; }
    public string? RedirectBaseUrl { get; init; }
    public required string ApiServiceBaseAddress { get; init; }
}

public static class KeycloakWebExtensions
{
    private sealed class KeycloakWebLogging
    {
    }

    public static KeycloakWebConfiguration AddKeycloakWeb(this WebApplicationBuilder builder)
    {
        builder.Services.AddDataProtection()
            .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, "DataProtectionKeys")))
            .SetApplicationName("KeycloakTest.Web");

        var keycloakSection = builder.Configuration.GetSection("Keycloak");
        var realm = keycloakSection["Realm"] ?? "master";
        var clientId = keycloakSection["ClientId"] ?? "web-client";
        var clientSecret = keycloakSection["ClientSecret"];
        var redirectBaseUrl = keycloakSection["RedirectBaseUrl"];

        var keycloakAuthority = builder.Configuration["Keycloak:Authority"]
            ?? "http://localhost:8080";

        if (!keycloakAuthority.Contains("/realms/"))
        {
            keycloakAuthority = $"{keycloakAuthority.TrimEnd('/')}/realms/{realm}";
        }

        builder.Services.AddAuthentication(options =>
        {
            options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
        })
        .AddCookie(options =>
        {
            options.Cookie.Name = "KeycloakTest.Auth";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.IsEssential = true;
            options.ExpireTimeSpan = TimeSpan.FromHours(8);
            options.SlidingExpiration = true;

            options.LoginPath = "/auth/login";
            options.LogoutPath = "/auth/logout";
            options.AccessDeniedPath = "/auth/access-denied";

            options.Events = new CookieAuthenticationEvents
            {
                OnSigningIn = context =>
                {
                    context.Properties.IsPersistent = true;
                    if (context.Properties.ExpiresUtc is null)
                    {
                        context.Properties.ExpiresUtc = DateTimeOffset.UtcNow.Add(options.ExpireTimeSpan);
                    }

                    return Task.CompletedTask;
                },
                OnValidatePrincipal = async context =>
                {
                    var refresher = context.HttpContext.RequestServices
                        .GetRequiredService<CookieOidcRefresher>();
                    await refresher.ValidateOrRefreshCookieAsync(
                        context, OpenIdConnectDefaults.AuthenticationScheme);
                }
            };
        })
        .AddOpenIdConnect(options =>
        {
            options.Authority = keycloakAuthority;
            options.MapInboundClaims = false;

            options.CorrelationCookie.SameSite = SameSiteMode.None;
            options.NonceCookie.SameSite = SameSiteMode.None;
            options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.Always;
            options.NonceCookie.SecurePolicy = CookieSecurePolicy.Always;

            options.MetadataAddress = $"{keycloakAuthority}/.well-known/openid-configuration";
            options.ClientId = clientId;
            options.ClientSecret = clientSecret ?? "your-client-secret";
            options.ResponseType = OpenIdConnectResponseType.Code;
            options.PushedAuthorizationBehavior = PushedAuthorizationBehavior.Disable;

            options.Scope.Clear();
            options.Scope.Add("openid");
            options.Scope.Add("profile");
            options.Scope.Add("email");
            options.Scope.Add("offline_access");

            options.SaveTokens = true;

            options.TokenValidationParameters = new TokenValidationParameters
            {
                NameClaimType = "preferred_username",
                RoleClaimType = "role"
            };

            options.RequireHttpsMetadata = false;

            var httpHandler = new SocketsHttpHandler
            {
                PooledConnectionLifetime = TimeSpan.FromMinutes(15),
                PooledConnectionIdleTimeout = TimeSpan.FromMinutes(5),
                MaxConnectionsPerServer = 10,
            };
            options.Backchannel = new HttpClient(httpHandler, disposeHandler: false)
            {
                DefaultRequestVersion = HttpVersion.Version11,
                DefaultVersionPolicy = HttpVersionPolicy.RequestVersionExact
            };

            options.BackchannelTimeout = TimeSpan.FromSeconds(60);
            options.GetClaimsFromUserInfoEndpoint = true;

            options.Events = new OpenIdConnectEvents
            {
                OnTokenValidated = context =>
                {
                    var identity = context.Principal?.Identity as ClaimsIdentity;
                    if (identity != null)
                    {
                        var hasRoleClaims = identity.Claims.Any(c =>
                            c.Type == ClaimTypes.Role || c.Type == "role");

                        var realmAccess = context.Principal?.FindFirst("realm_access")?.Value;
                        if (!hasRoleClaims && !string.IsNullOrEmpty(realmAccess))
                        {
                            try
                            {
                                using var doc = JsonDocument.Parse(realmAccess);
                                if (doc.RootElement.TryGetProperty("roles", out var rolesElement))
                                {
                                    foreach (var role in rolesElement.EnumerateArray())
                                    {
                                        var roleValue = role.GetString();
                                        if (!string.IsNullOrEmpty(roleValue))
                                        {
                                            identity.AddClaim(new Claim(ClaimTypes.Role, roleValue));
                                            identity.AddClaim(new Claim("role", roleValue));
                                        }
                                    }
                                }
                            }
                            catch (JsonException)
                            {
                            }
                        }
                    }

                    return Task.CompletedTask;
                },
                OnRedirectToIdentityProvider = context =>
                {
                    if (context.Properties.Items.TryGetValue("kc_action", out var kcAction))
                    {
                        context.ProtocolMessage.SetParameter("kc_action", kcAction);
                    }

                    if (!string.IsNullOrWhiteSpace(redirectBaseUrl))
                    {
                        context.ProtocolMessage.RedirectUri =
                            $"{redirectBaseUrl.TrimEnd('/')}/signin-oidc";
                    }

                    var logger = context.HttpContext.RequestServices
                        .GetRequiredService<ILogger<KeycloakWebLogging>>();
                    logger.LogInformation("Redirecting to Keycloak: {Url}", context.ProtocolMessage.CreateAuthenticationRequestUrl());
                    return Task.CompletedTask;
                },
                OnAuthenticationFailed = context =>
                {
                    var logger = context.HttpContext.RequestServices
                        .GetRequiredService<ILogger<KeycloakWebLogging>>();
                    logger.LogError(context.Exception,
                        "OpenID Connect Authentifizierung fehlgeschlagen: {Message}",
                        context.Exception?.Message);

                    context.Response.Redirect($"/auth-error?error={Uri.EscapeDataString(context.Exception?.Message ?? "Unknown error")}");
                    context.HandleResponse();
                    return Task.CompletedTask;
                },
                OnRemoteFailure = context =>
                {
                    var logger = context.HttpContext.RequestServices
                        .GetRequiredService<ILogger<KeycloakWebLogging>>();
                    logger.LogError(context.Failure,
                        "Remote authentication failure: {Message}",
                        context.Failure?.Message);

                    var errorMessage = context.Failure?.Message ?? "Unknown error";
                    context.Response.Redirect($"/auth-error?error={Uri.EscapeDataString(errorMessage)}");
                    context.HandleResponse();
                    return Task.CompletedTask;
                }
            };
        });

        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy("IsAdmin", policy => policy.RequireRole("admin"));
            options.AddPolicy("CanEdit", policy => policy.RequireRole("admin", "edit"));
            options.AddPolicy("CanRead", policy => policy.RequireRole("admin", "edit", "readonly"));
        });

        builder.Services.AddCascadingAuthenticationState();

        builder.Services.AddHttpContextAccessor();

        var apiServiceBaseAddress = builder.Configuration["services:apiservice:https:0"]
            ?? builder.Configuration["services:apiservice:http:0"]
            ?? builder.Configuration["ApiService:BaseAddress"]
            ?? "https+http://apiservice";

        builder.Services.AddScoped<BearerTokenHandler>();
        builder.Services.AddHttpClient("ApiService", client =>
        {
            client.BaseAddress = new Uri(apiServiceBaseAddress);
        })
        .AddHttpMessageHandler<BearerTokenHandler>();

        builder.Services.AddScoped(sp =>
            sp.GetRequiredService<IHttpClientFactory>().CreateClient("ApiService"));

        builder.Services.AddSingleton<CookieOidcRefresher>();

        builder.Services.AddSingleton<KeycloakReadiness>();
        builder.Services.AddHostedService<KeycloakReadinessService>();

        builder.Services.AddScoped<IAuthService, AuthService>();
        builder.Services.AddScoped<IUserProfileService, UserProfileService>();
        builder.Services.AddScoped<IAuthNavigationService, WebAuthNavigationService>();
        builder.Services.AddScoped<ErrorState>();

        return new KeycloakWebConfiguration
        {
            Authority = keycloakAuthority,
            Realm = realm,
            ClientId = clientId,
            ClientSecretSet = !string.IsNullOrWhiteSpace(clientSecret),
            RedirectBaseUrl = redirectBaseUrl,
            ApiServiceBaseAddress = apiServiceBaseAddress
        };
    }

    public static void UseKeycloakWeb(this WebApplication app)
    {
        app.UseAuthentication();
        app.UseAuthorization();
    }

    public static void MapKeycloakEndpoints(this WebApplication app)
    {
        app.MapGet("/auth-error", (string? error) =>
        {
            var html = $@"
<!DOCTYPE html>
<html>
<head><title>Auth Error</title></head>
<body style='font-family: sans-serif; padding: 20px; background: #1a1a2e; color: white;'>
    <h1 style='color: #ff6b6b;'>🔐 Authentifizierungsfehler</h1>
    <div style='background: #16213e; padding: 20px; border-radius: 8px; margin: 20px 0;'>
        <h3>Fehlermeldung:</h3>
        <pre style='background: #0f0f23; padding: 15px; border-radius: 4px; overflow-x: auto;'>{error ?? "Unbekannter Fehler"}</pre>
    </div>
    <h3>Mögliche Ursachen:</h3>
    <ul>
        <li>Client Secret stimmt nicht überein</li>
        <li>Token konnte nicht validiert werden</li>
        <li>HTTPS Zertifikat Problem</li>
    </ul>
    <a href='/' style='color: #4ecdc4;'>← Zurück zur Startseite</a>
</body>
</html>";
            return Results.Content(html, "text/html");
        }).AllowAnonymous();

        app.MapGet("/auth/login", async (HttpContext context, string? returnUrl) =>
        {
            var readiness = context.RequestServices.GetRequiredService<KeycloakReadiness>();
            if (!readiness.IsReady)
            {
                return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            }

            returnUrl ??= "/";
            await context.ChallengeAsync(OpenIdConnectDefaults.AuthenticationScheme,
                new AuthenticationProperties { RedirectUri = returnUrl });
            return Results.Empty;
        }).AllowAnonymous();

        app.MapGet("/auth/register", async (HttpContext context, string? returnUrl) =>
        {
            var readiness = context.RequestServices.GetRequiredService<KeycloakReadiness>();
            if (!readiness.IsReady)
            {
                return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            }

            returnUrl ??= "/";
            var properties = new AuthenticationProperties { RedirectUri = returnUrl };
            properties.Items["kc_action"] = "register";
            await context.ChallengeAsync(OpenIdConnectDefaults.AuthenticationScheme, properties);
            return Results.Empty;
        }).AllowAnonymous();

        app.MapGet("/auth/logout", async (HttpContext context) =>
        {
            var readiness = context.RequestServices.GetRequiredService<KeycloakReadiness>();
            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            if (!readiness.IsReady)
            {
                return Results.Redirect("/");
            }
            await context.SignOutAsync(OpenIdConnectDefaults.AuthenticationScheme,
                new AuthenticationProperties { RedirectUri = "/" });
            return Results.Empty;
        }).RequireAuthorization();

        app.MapGet("/auth/access-denied", () => Results.Redirect("/access-denied"))
            .AllowAnonymous();
    }

    public static void LogKeycloakConfiguration(this WebApplication app, KeycloakWebConfiguration config, IConfiguration configuration)
    {
        app.Logger.LogInformation(
            "Keycloak config: Authority={Authority}, Realm={Realm}, ClientId={ClientId}, ClientSecretSet={ClientSecretSet}",
            config.Authority,
            config.Realm,
            config.ClientId,
            config.ClientSecretSet);

        app.Logger.LogInformation("ApiService base address: {BaseAddress}", config.ApiServiceBaseAddress);

        if (app.Environment.IsDevelopment())
        {
            if (configuration is IConfigurationRoot configRoot)
            {
                foreach (var provider in configRoot.Providers.Reverse())
                {
                    if (provider.TryGet("Keycloak:Realm", out var value) && !string.IsNullOrWhiteSpace(value))
                    {
                        var masked = value.Length > 6 ? $"{value[..3]}***{value[^3..]}" : "***";
                        app.Logger.LogInformation(
                            "Keycloak config source: Provider={Provider}, ClientSecret={Masked}",
                            provider.ToString(),
                            masked);
                        break;
                    }
                }
            }
        }
    }
}
