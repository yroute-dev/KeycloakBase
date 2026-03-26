using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using KeycloakTest.Services;
using KeycloakTest.Shared.Services;
using YRoute.Keycloak.Maui;
using YRoute.Keycloak.Maui.Services;

namespace KeycloakTest;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        builder.Configuration.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);


        // Add device-specific services used by the KeycloakTest.Shared project
        builder.Services.AddSingleton<IFormFactor, FormFactor>();
        builder.Services.AddSingleton<IClipboardService, MauiClipboardService>();

        builder.Services.AddKeycloakMaui(builder.Configuration); // ### Keycloak Login Code

        builder.Services.AddMauiBlazorWebView();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        var app = builder.Build();
        MauiAppServices.SetProvider(app.Services); // ### Keycloak Login Code
        return app;
    }
}

