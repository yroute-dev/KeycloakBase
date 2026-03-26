// =============================================================================
// AppHost.cs - Aspire Application Host Konfiguration
// =============================================================================
// Dieses File konfiguriert alle Container und Dienste für die verteilte Anwendung.
// Aspire orchestriert Keycloak (Identity), MongoDB (Daten), Redis (Cache) und die Apps.
// =============================================================================

var builder = DistributedApplication.CreateBuilder(args);

var keycloakThemesDirectory = Path.GetFullPath(Path.Combine(builder.AppHostDirectory, "..", "KeycloakThemes"));
Directory.CreateDirectory(keycloakThemesDirectory);
Directory.CreateDirectory(Path.Combine(keycloakThemesDirectory, "yroute"));

// =============================================================================
// KEYCLOAK - Identity Provider für Authentifizierung und Autorisierung
// =============================================================================
// Keycloak ist ein Open-Source Identity and Access Management System.
// Es übernimmt die gesamte Benutzerverwaltung, Login, Token-Ausgabe etc.
// Da Aspire.Hosting.Keycloak noch nicht stabil ist, verwenden wir einen Container.
// =============================================================================
var keycloak = builder.AddContainer("keycloak", "quay.io/keycloak/keycloak", "latest")
    .WithHttpEndpoint(port: 8080, targetPort: 8080, name: "http")
    // Admin-Credentials für die Keycloak Admin Console
    .WithEnvironment("KEYCLOAK_ADMIN", "admin")
    .WithEnvironment("KEYCLOAK_ADMIN_PASSWORD", "admin")
    // Keycloak im Dev-Modus starten (keine HTTPS-Pflicht, schneller Start)
    .WithArgs("start-dev")
    // Persistente Speicherung der Keycloak-Daten
    .WithVolume("keycloak-data", "/opt/keycloak/data")
    // Custom Theme Mount
    .WithBindMount(keycloakThemesDirectory, "/opt/keycloak/themes");

// =============================================================================
// MONGODB - NoSQL Datenbank für Anwendungsdaten
// =============================================================================
// MongoDB speichert unsere ToDo-Items, Benutzerprofile (Profilbilder) etc.
// Es ist eine dokumentenorientierte Datenbank, ideal für flexible Datenstrukturen.
// =============================================================================
var mongodb = builder.AddMongoDB("mongodb", port: 27017)
    .WithDataVolume("mongodb-data") // Persistente Speicherung
    .WithMongoExpress(); // Web-UI für MongoDB-Administration (Port 8081)

// Die Datenbank "keycloaktest" wird automatisch erstellt wenn nötig
var mongoDatabase = mongodb.AddDatabase("keycloaktest-db");

// =============================================================================
// REDIS - In-Memory Cache für Session und Performance
// =============================================================================
var cache = builder.AddRedis("cache")
    .WithDataVolume("redis-data");

// Keycloak HTTP Endpoint für Referenzen
var keycloakEndpoint = keycloak.GetEndpoint("http");

// =============================================================================
// API SERVICE - Backend mit ToDo-Funktionalität
// =============================================================================
// Die API ist geschützt durch Keycloak (JWT Bearer Token Authentifizierung).
// Sie greift auf MongoDB zu und prüft Benutzerrollen für Autorisierung.
// =============================================================================
var apiService = builder.AddProject<Projects.KeycloakTest_ApiService>("apiservice")
    .WithHttpHealthCheck("/health")
    // MongoDB für Datenspeicherung
    .WithReference(mongoDatabase)
    .WaitFor(mongodb)
    // Warten bis Keycloak verfügbar ist
    .WaitFor(keycloak)
    // Umgebungsvariablen für Keycloak-Konfiguration
    .WithEnvironment("Keycloak__Authority", keycloakEndpoint)
    .WithEnvironment("Keycloak__Realm", "master")
    .WithEnvironment("Keycloak__ClientId", "api-client");

// =============================================================================
// WEB FRONTEND - Blazor Server Anwendung
// =============================================================================
// Das Web-Frontend nutzt OpenID Connect für den Login-Flow.
// Nach erfolgreichem Login erhält es ein Access Token für API-Aufrufe.
// =============================================================================
builder.AddProject<Projects.KeycloakTest_Web>("webfrontend")
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health")
    // Cache für Session-Speicherung
    .WithReference(cache)
    .WaitFor(cache)
    // API für Datenoperationen
    .WithReference(apiService)
    .WaitFor(apiService)
    // MongoDB für Profilbilder
    .WithReference(mongoDatabase)
    .WaitFor(mongodb)
    // Warten bis Keycloak verfügbar ist
    .WaitFor(keycloak)
    // Keycloak-Konfiguration - WICHTIG: localhost:8080 für Browser-Zugriff!
    // Die Authority URL muss die sein, die der BROWSER erreichen kann (nicht Docker-intern)
    .WithEnvironment("Keycloak__Authority", "http://localhost:8080")
    .WithEnvironment("Keycloak__Realm", "master")
    .WithEnvironment("Keycloak__ClientId", "web-client")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development");

// =============================================================================
// MAUI APP - Mobile/Desktop Anwendung
// =============================================================================
// Die MAUI App verwendet ebenfalls Keycloak für Authentifizierung,
// aber mit einem separaten Client-Setup (Public Client für mobile Apps).
// ExcludeFromManifest() = Nicht automatisch starten, manuell über Dashboard startbar
// =============================================================================
builder.AddProject<Projects.KeycloakTest>("keycloaktest")
    .WithExplicitStart();  // Startet nicht automatisch - manuell im Dashboard starten

// =============================================================================
// TAILWINDCSS WATCH - Automatisches CSS-Building während der Entwicklung
// =============================================================================
// Startet "npm run css:watch" automatisch beim Start von Aspire.
// TailwindCSS kompiliert dann automatisch bei jeder Änderung.
// =============================================================================
// Pfad zum Web-Projekt (relativ zum AppHost)
var webProjectPath = Path.GetFullPath(Path.Combine(builder.AppHostDirectory, "..", "KeycloakTest", "KeycloakTest.Web"));

// npm als Executable starten mit dem css:watch Script
builder.AddExecutable("tailwind-watch", "npm", webProjectPath, "run", "css:watch")
    .ExcludeFromManifest(); // Nicht in Produktions-Manifest aufnehmen

// Anwendung starten - alle Container werden orchestriert gestartet
await builder.Build().RunAsync();
