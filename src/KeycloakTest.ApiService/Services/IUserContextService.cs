// =============================================================================
// IUserContextService.cs - Interface für Benutzerkontextdienst
// =============================================================================
// Dieses Interface abstrahiert den Zugriff auf aktuelle Benutzerinformationen.
// Vorteile der Abstraktion:
// - Testbarkeit: In Unit-Tests können wir einen Mock-UserContext verwenden
// - Flexibilität: Verschiedene Implementierungen für Web/Mobile möglich
// - Separation of Concerns: Claims-Verarbeitung zentral an einer Stelle
// =============================================================================

namespace KeycloakTest.ApiService.Services;

/// <summary>
/// Service-Interface für den Zugriff auf Informationen des aktuell
/// authentifizierten Benutzers.
/// </summary>
public interface IUserContextService
{
    /// <summary>
    /// Eindeutige Benutzer-ID aus Keycloak (sub claim).
    /// Null wenn nicht authentifiziert.
    /// </summary>
    string? UserId { get; }

    /// <summary>
    /// Benutzername aus Keycloak (preferred_username claim).
    /// </summary>
    string? Username { get; }

    /// <summary>
    /// E-Mail-Adresse des Benutzers (email claim).
    /// </summary>
    string? Email { get; }

    /// <summary>
    /// Vorname des Benutzers (given_name claim).
    /// </summary>
    string? FirstName { get; }

    /// <summary>
    /// Nachname des Benutzers (family_name claim).
    /// </summary>
    string? LastName { get; }

    /// <summary>
    /// Zeitzone des Benutzers aus HTTP-Header oder Profil.
    /// Format: IANA Timezone (z.B. "Europe/Berlin").
    /// </summary>
    string TimeZone { get; }

    /// <summary>
    /// Kultur/Sprache des Benutzers aus HTTP-Header.
    /// Format: BCP 47 (z.B. "de-DE").
    /// </summary>
    string Culture { get; }

    /// <summary>
    /// Liste der Rollen des Benutzers aus Keycloak.
    /// </summary>
    IReadOnlyList<string> Roles { get; }

    /// <summary>
    /// Prüft ob der Benutzer authentifiziert ist.
    /// </summary>
    bool IsAuthenticated { get; }

    /// <summary>
    /// Prüft ob der Benutzer eine bestimmte Rolle hat.
    /// </summary>
    /// <param name="role">Name der Rolle (case-insensitive).</param>
    /// <returns>True wenn der Benutzer die Rolle hat.</returns>
    bool HasRole(string role);

    /// <summary>
    /// Prüft ob der Benutzer mindestens eine der angegebenen Rollen hat.
    /// </summary>
    /// <param name="roles">Liste der Rollen.</param>
    /// <returns>True wenn der Benutzer mindestens eine Rolle hat.</returns>
    bool HasAnyRole(params string[] roles);

    /// <summary>
    /// Prüft ob der Benutzer alle angegebenen Rollen hat.
    /// </summary>
    /// <param name="roles">Liste der Rollen.</param>
    /// <returns>True wenn der Benutzer alle Rollen hat.</returns>
    bool HasAllRoles(params string[] roles);
}
