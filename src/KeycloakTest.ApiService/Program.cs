// =============================================================================
// Program.cs - API Service Konfiguration
// =============================================================================
// Haupteinstiegspunkt für die API. Konfiguriert:
// - Authentifizierung (JWT Bearer mit Keycloak)
// - Autorisierung (Policies für Rollen)
// - MongoDB Datenbankverbindung
// - FluentValidation
// - Minimal API Endpoints
// =============================================================================

using FluentValidation;
using KeycloakTest.ApiService.Authorization;
using KeycloakTest.ApiService.Endpoints;
using KeycloakTest.ApiService.Services;
using KeycloakTest.ApiService.Validators;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using MongoDB.Driver;

var builder = WebApplication.CreateBuilder(args);

// =============================================================================
// ASPIRE SERVICE DEFAULTS
// =============================================================================
// Fügt OpenTelemetry, Health Checks, Service Discovery etc. hinzu
builder.AddServiceDefaults();

// =============================================================================
// MONGODB KONFIGURATION
// =============================================================================
// Aspire registriert automatisch IMongoClient durch die Connection String Referenz
// Der Connection String kommt aus der Aspire AppHost Konfiguration
builder.AddMongoDBClient("keycloaktest-db");

// IMongoDatabase als Service registrieren
builder.Services.AddScoped<IMongoDatabase>(sp =>
{
    var client = sp.GetRequiredService<IMongoClient>();
    // Datenbankname - kann auch aus Konfiguration kommen
    return client.GetDatabase("keycloaktest");
});

// =============================================================================
// JWT BEARER AUTHENTIFIZIERUNG FÜR KEYCLOAK
// =============================================================================
// Konfiguration für die Validierung von JWT-Tokens von Keycloak
var keycloakSection = builder.Configuration.GetSection("Keycloak");
var realm = keycloakSection["Realm"] ?? "master";
var clientId = keycloakSection["ClientId"] ?? "api-client";

// Die Authority-URL wird automatisch aus Aspire Service Discovery aufgelöst
// In Produktion: Feste URL verwenden
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;

        // Keycloak Authority URL (Realm-Endpunkt)
        // Format: https://keycloak-host/realms/{realm-name}
        // In Development: http://localhost:8080/realms/keycloaktest
        options.Authority = builder.Configuration["Keycloak:Authority"]
            ?? builder.Configuration["services:keycloak:https:0"]
            ?? builder.Configuration["services:keycloak:http:0"]
            ?? $"http://localhost:8080/realms/{realm}";

        // Wenn Keycloak URL nicht mit /realms endet, anhängen
        if (!options.Authority.Contains("/realms/"))
        {
            options.Authority = $"{options.Authority.TrimEnd('/')}/realms/{realm}";
        }

        // Token Validierungsparameter
        options.TokenValidationParameters = new TokenValidationParameters
        {
            // Audience validieren (Client-ID)
            ValidateAudience = true,
            ValidAudience = clientId,
            // Auch "account" als Audience akzeptieren (Keycloak Standard)
            ValidAudiences = new[] { clientId, "account" },

            // Issuer validieren
            ValidateIssuer = true,
            // IssuerValidator für flexible URL-Prüfung (http/https)
            ValidateIssuerSigningKey = true,

            // Rollen aus dem Token extrahieren
            RoleClaimType = "role",
            NameClaimType = "preferred_username"
        };

        // In Development: HTTPS-Validierung deaktivieren
        if (builder.Environment.IsDevelopment())
        {
            options.RequireHttpsMetadata = false;
            options.TokenValidationParameters.ValidateIssuer = false;
        }

        // Events für Debugging
        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = context =>
            {
                var logger = context.HttpContext.RequestServices
                    .GetRequiredService<ILogger<Program>>();
                logger.LogWarning(
                    "Authentifizierung fehlgeschlagen: {Error}",
                    context.Exception.Message);
                return Task.CompletedTask;
            },
            OnTokenValidated = context =>
            {
                var logger = context.HttpContext.RequestServices
                    .GetRequiredService<ILogger<Program>>();
                var userId = context.Principal?.FindFirst("sub")?.Value;
                logger.LogDebug("Token validiert für Benutzer: {UserId}", userId);
                return Task.CompletedTask;
            }
        };
    });

// =============================================================================
// AUTORISIERUNG MIT POLICIES
// =============================================================================
builder.Services.AddAuthorizationBuilder()
    .AddAppPolicies();

// =============================================================================
// SERVICES REGISTRIEREN
// =============================================================================
// HttpContextAccessor für Zugriff auf den aktuellen Request
builder.Services.AddHttpContextAccessor();

// UserContextService für Benutzerinformationen aus JWT
builder.Services.AddScoped<IUserContextService, UserContextService>();

// TodoService für ToDo-Operationen
builder.Services.AddScoped<ITodoService, TodoService>();
builder.Services.AddScoped<IUserProfileService, UserProfileService>();

// =============================================================================
// FLUENTVALIDATION
// =============================================================================
// Registriert alle Validators aus dem Assembly automatisch
builder.Services.AddValidatorsFromAssemblyContaining<CreateTodoRequestValidator>();

// =============================================================================
// WEITERE SERVICES
// =============================================================================
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

// =============================================================================
// CORS (Cross-Origin Resource Sharing)
// =============================================================================
// Erlaubt Anfragen vom Web-Frontend (wichtig für Blazor WebAssembly)
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()  // In Produktion: Spezifische Origins
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// =============================================================================
// MIDDLEWARE PIPELINE
// =============================================================================
app.UseExceptionHandler();

// CORS muss VOR Authentifizierung kommen
app.UseCors();

// Authentifizierung und Autorisierung
app.UseAuthentication();
app.UseAuthorization();

// OpenAPI/Swagger nur in Development
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// =============================================================================
// ENDPOINTS REGISTRIEREN
// =============================================================================
// Basis-Endpunkt zur Überprüfung ob die API läuft
app.MapGet("/", () => new
{
    Service = "KeycloakTest API",
    Status = "Running",
    Timestamp = DateTime.UtcNow,
    Documentation = "/openapi/v1.json"
}).AllowAnonymous();

// ToDo-Endpunkte (CRUD)
app.MapTodoEndpoints();
app.MapUserProfileEndpoints();

// Test-Endpunkte für Rechteprüfung
app.MapTestEndpoints();

// Aspire Default-Endpunkte (Health, Metrics)
app.MapDefaultEndpoints();

// =============================================================================
// ANWENDUNG STARTEN
// =============================================================================
await app.RunAsync();

// Partial class für Integration Tests
public partial class Program { }

