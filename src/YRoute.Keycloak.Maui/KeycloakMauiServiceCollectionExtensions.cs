using System.Net;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Devices;
using YRoute.Keycloak.Base.Services;
using YRoute.Keycloak.Maui.Services;

namespace YRoute.Keycloak.Maui;

public static class KeycloakMauiServiceCollectionExtensions
{
    public static IServiceCollection AddKeycloakMaui(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IAuthNavigationService, MauiAuthNavigationService>();
        services.AddSingleton<MauiOidcState>();
        services.AddSingleton<MauiOidcCallbackHandler>();
        services.AddScoped<ErrorState>();
        services.AddSingleton<AuthenticationStateProvider, MauiAuthenticationStateProvider>();

        services.AddAuthorizationCore(options =>
        {
            options.AddPolicy("IsAdmin", policy => policy.RequireRole("admin"));
            options.AddPolicy("CanEdit", policy => policy.RequireRole("admin", "edit"));
            options.AddPolicy("CanRead", policy => policy.RequireRole("admin", "edit", "readonly"));
        });

        services.AddCascadingAuthenticationState();

        services.AddTransient<MauiBearerTokenHandler>();

        var apiBaseAddress = configuration["ApiService:BaseAddress"] ?? "https://apiservice-keycloaktest.dev.localhost:7438";
        if (DeviceInfo.Platform == DevicePlatform.Android && apiBaseAddress.Contains("localhost", StringComparison.OrdinalIgnoreCase))
        {
            apiBaseAddress = apiBaseAddress.Replace("localhost", "10.0.2.2", StringComparison.OrdinalIgnoreCase);
        }

        services.AddHttpClient<MauiUserProfileService>(client =>
        {
            client.BaseAddress = new Uri(apiBaseAddress);
            client.DefaultRequestVersion = HttpVersion.Version11;
            client.DefaultVersionPolicy = HttpVersionPolicy.RequestVersionExact;
            client.DefaultRequestHeaders.ConnectionClose = true;
            client.DefaultRequestHeaders.AcceptEncoding.Clear();
        })
        .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
        {
            AllowAutoRedirect = false,
            UseProxy = false,
            AutomaticDecompression = DecompressionMethods.None
        })
        .AddHttpMessageHandler<MauiBearerTokenHandler>();

        services.AddScoped<IUserProfileService>(sp => sp.GetRequiredService<MauiUserProfileService>());

        return services;
    }
}
