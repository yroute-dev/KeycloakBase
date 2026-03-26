// =============================================================================
// AuthorizationPolicies.cs - Konfiguration der Autorisierungsrichtlinien
// =============================================================================
// Policies definieren komplexe Autorisierungsregeln, die über einfache
// Rollenprüfungen hinausgehen. Sie können mehrere Rollen kombinieren
// und zusätzliche Bedingungen prüfen.
// =============================================================================

using Microsoft.AspNetCore.Authorization;

namespace KeycloakTest.ApiService.Authorization;

/// <summary>
/// Extension Methods zur Konfiguration der Autorisierungsrichtlinien.
/// </summary>
public static class AuthorizationPolicies
{
    // Konstanten für Rollennamen
    public const string AdminRole = "admin";
    public const string EditRole = "edit";
    public const string ReadonlyRole = "readonly";

    /// <summary>
    /// Fügt alle Autorisierungsrichtlinien zum AuthorizationBuilder hinzu.
    /// </summary>
    public static AuthorizationBuilder AddAppPolicies(this AuthorizationBuilder builder)
    {
        // =====================================================================
        // IsAdmin Policy
        // Nur Benutzer mit der "admin" Rolle haben Zugriff
        // =====================================================================
        builder.AddPolicy("IsAdmin", policy =>
        {
            policy.RequireAuthenticatedUser();
            policy.RequireRole(AdminRole);
        });

        // =====================================================================
        // CanEdit Policy
        // Benutzer mit "admin" ODER "edit" Rolle haben Zugriff
        // RequireRole mit mehreren Parametern = OR-Verknüpfung
        // =====================================================================
        builder.AddPolicy("CanEdit", policy =>
        {
            policy.RequireAuthenticatedUser();
            policy.RequireRole(AdminRole, EditRole);
        });

        // =====================================================================
        // CanRead Policy
        // Benutzer mit "admin", "edit" ODER "readonly" Rolle haben Zugriff
        // =====================================================================
        builder.AddPolicy("CanRead", policy =>
        {
            policy.RequireAuthenticatedUser();
            policy.RequireRole(AdminRole, EditRole, ReadonlyRole);
        });

        return builder;
    }

    /// <summary>
    /// Alternative Konfiguration über IServiceCollection.
    /// Nützlich wenn man AddAuthorization separat aufrufen möchte.
    /// </summary>
    public static IServiceCollection AddAppAuthorizationPolicies(this IServiceCollection services)
    {
        services.AddAuthorizationBuilder()
            .AddAppPolicies();

        return services;
    }
}
