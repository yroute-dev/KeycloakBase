// =============================================================================
// UserContextService.cs - Implementierung des Benutzerkontextdienstes
// =============================================================================
// Diese Implementierung extrahiert Benutzerinformationen aus:
// 1. JWT-Token Claims (Identität, Rollen)
// 2. HTTP-Headern (Zeitzone, Sprache)
// 
// Keycloak-spezifische Claims:
// - "sub": Eindeutige User-ID
// - "preferred_username": Benutzername
// - "realm_access.roles": Rollen im Realm
// - "resource_access.{client}.roles": Rollen für spezifischen Client
// =============================================================================

using System.Security.Claims;
using System.Text.Json;

namespace KeycloakTest.ApiService.Services;

/// <summary>
/// Implementierung des UserContextService.
/// Verwendet IHttpContextAccessor um auf den aktuellen Request zuzugreifen.
/// </summary>
public class UserContextService : IUserContextService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<UserContextService> _logger;

    // Konstanten für HTTP-Header (Custom Header für Zeitzone und Kultur)
    private const string TimeZoneHeader = "X-User-Timezone";
    private const string CultureHeader = "Accept-Language";

    public UserContextService(
        IHttpContextAccessor httpContextAccessor,
        ILogger<UserContextService> logger)
    {
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    /// <summary>
    /// Der aktuelle ClaimsPrincipal (authentifizierter Benutzer).
    /// </summary>
    private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;

    /// <summary>
    /// Der aktuelle HTTP-Request.
    /// </summary>
    private HttpRequest? Request => _httpContextAccessor.HttpContext?.Request;

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated ?? false;

    /// <summary>
    /// User-ID aus dem "sub" Claim (Standard OIDC Claim für Subject).
    /// </summary>
    public string? UserId => User?.FindFirstValue(ClaimTypes.NameIdentifier) 
        ?? User?.FindFirstValue("sub");

    /// <summary>
    /// Benutzername aus Keycloak.
    /// Fallback auf "name" wenn "preferred_username" nicht vorhanden.
    /// </summary>
    public string? Username => User?.FindFirstValue("preferred_username") 
        ?? User?.FindFirstValue(ClaimTypes.Name);

    public string? Email => User?.FindFirstValue(ClaimTypes.Email) 
        ?? User?.FindFirstValue("email");

    public string? FirstName => User?.FindFirstValue(ClaimTypes.GivenName) 
        ?? User?.FindFirstValue("given_name");

    public string? LastName => User?.FindFirstValue(ClaimTypes.Surname) 
        ?? User?.FindFirstValue("family_name");

    /// <summary>
    /// Zeitzone aus HTTP-Header oder Default "UTC".
    /// Der Client sendet seine Zeitzone im X-User-Timezone Header.
    /// </summary>
    public string TimeZone
    {
        get
        {
            var timeZone = Request?.Headers[TimeZoneHeader].FirstOrDefault();
            if (string.IsNullOrEmpty(timeZone))
            {
                timeZone = "UTC";
            }
            
            // Validierung: Prüfen ob die Zeitzone gültig ist
            try
            {
                TimeZoneInfo.FindSystemTimeZoneById(timeZone);
                return timeZone;
            }
            catch (TimeZoneNotFoundException)
            {
                _logger.LogWarning("Ungültige Zeitzone: {TimeZone}, verwende UTC", timeZone);
                return "UTC";
            }
        }
    }

    /// <summary>
    /// Kultur aus Accept-Language Header oder Default "de-DE".
    /// </summary>
    public string Culture
    {
        get
        {
            var acceptLanguage = Request?.Headers[CultureHeader].FirstOrDefault();
            if (string.IsNullOrEmpty(acceptLanguage))
            {
                return "de-DE";
            }

            // Accept-Language kann mehrere Sprachen enthalten: "de-DE,de;q=0.9,en;q=0.8"
            // Wir nehmen die erste (höchste Priorität)
            var primaryLanguage = acceptLanguage.Split(',').FirstOrDefault()?.Trim();
            return string.IsNullOrEmpty(primaryLanguage) ? "de-DE" : primaryLanguage;
        }
    }

    /// <summary>
    /// Rollen aus Keycloak JWT.
    /// Keycloak speichert Rollen in verschiedenen Claims je nach Konfiguration:
    /// - realm_access.roles: Realm-weite Rollen
    /// - resource_access.{client}.roles: Client-spezifische Rollen
    /// - role: Standard-Claim (wenn konfiguriert)
    /// </summary>
    public IReadOnlyList<string> Roles
    {
        get
        {
            var roles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (User == null) return roles.ToList().AsReadOnly();

            // 1. Standard .NET Role Claims
            var roleClaims = User.FindAll(ClaimTypes.Role);
            foreach (var claim in roleClaims)
            {
                roles.Add(claim.Value);
            }

            // 2. Keycloak "role" Claim (falls vorhanden)
            var keycloakRoles = User.FindAll("role");
            foreach (var claim in keycloakRoles)
            {
                roles.Add(claim.Value);
            }

            // 3. Keycloak realm_access.roles (JSON-Struktur)
            var realmAccess = User.FindFirstValue("realm_access");
            if (!string.IsNullOrEmpty(realmAccess))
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
                                roles.Add(roleValue);
                            }
                        }
                    }
                }
                catch (JsonException ex)
                {
                    _logger.LogWarning(ex, "Fehler beim Parsen von realm_access");
                }
            }

            _logger.LogDebug("Benutzer {UserId} hat Rollen: {Roles}", UserId, string.Join(", ", roles));

            return roles.ToList().AsReadOnly();
        }
    }

    public bool HasRole(string role) => 
        Roles.Contains(role, StringComparer.OrdinalIgnoreCase);

    public bool HasAnyRole(params string[] roles) => 
        roles.Any(r => HasRole(r));

    public bool HasAllRoles(params string[] roles) => 
        roles.All(r => HasRole(r));
}
