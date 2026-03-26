// =============================================================================
// Program.cs - Blazor Web Application Konfiguration
// =============================================================================
// Konfiguriert die Blazor Server Anwendung mit:
// - OpenID Connect Authentifizierung (Keycloak)
// - Cascading Authentication State
// - API-Client mit Token-Weiterleitung
// - TailwindCSS (via npm build process)
// =============================================================================

using KeycloakTest.Web.Components;
using KeycloakTest.Web.Services;
using KeycloakTest.Shared.Services;
using YRoute.Keycloak.Web;

var builder = WebApplication.CreateBuilder(args);

// =============================================================================
// ASPIRE SERVICE DEFAULTS
// =============================================================================
builder.AddServiceDefaults();

// =============================================================================
// GLOBALE HTTP-EINSTELLUNGEN (HTTP/2 für unverschlüsseltes HTTP deaktivieren)
// =============================================================================
AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", false);
AppContext.SetSwitch("System.Net.Http.UseSocketsHttpHandler", true);

// =============================================================================
// MONGODB (für Profilbilder)
// =============================================================================
builder.AddMongoDBClient("keycloaktest-db"); // ### Keycloak Login Code

var keycloakConfig = builder.AddKeycloakWeb(); // ### Keycloak Login Code

// =============================================================================
// BLAZOR UND WEITERE SERVICES
// =============================================================================
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Device-specific services
builder.Services.AddSingleton<IFormFactor, FormFactor>();
builder.Services.AddScoped<IClipboardService, WebClipboardService>();

var app = builder.Build();

app.Lifetime.ApplicationStarted.Register(() =>
{
    app.Logger.LogInformation("Webfrontend started and listening.");
});

app.LogKeycloakConfiguration(keycloakConfig, builder.Configuration); // ### Keycloak Login Code

// =============================================================================
// MIDDLEWARE PIPELINE
// =============================================================================
app.MapGet("/health", () => Results.Ok("OK"));
app.MapDefaultEndpoints();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

// Statische Dateien (CSS, JS, Images)
app.UseStaticFiles();
app.UseAntiforgery();

app.UseKeycloakWeb(); // ### Keycloak Login Code

app.MapStaticAssets();

app.MapKeycloakEndpoints(); // ### Keycloak Login Code

// =============================================================================
// BLAZOR RAZOR COMPONENTS
// =============================================================================
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(
        typeof(KeycloakTest.Shared._Imports).Assembly);

app.Run();

