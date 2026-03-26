// =============================================================================
// TestEndpoints.cs - Test-Endpunkte für Rechteprüfung
// =============================================================================
// Diese Endpunkte dienen zum Testen und Demonstrieren der Autorisierung.
// Sie zeigen, wie verschiedene Rollen (admin, edit, readonly) geprüft werden.
// =============================================================================

using KeycloakTest.ApiService.Services;
using Microsoft.AspNetCore.Http.HttpResults;

namespace KeycloakTest.ApiService.Endpoints;

/// <summary>
/// Test-Endpunkte für die Demonstration der Rechteprüfung.
/// </summary>
public static class TestEndpoints
{
    /// <summary>
    /// Registriert alle Test-Endpunkte.
    /// </summary>
    public static IEndpointRouteBuilder MapTestEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/test")
            .WithTags("Test & Demo")
            .WithOpenApi();

        // =====================================================================
        // Öffentlicher Endpunkt - keine Authentifizierung erforderlich
        // =====================================================================
        group.MapGet("/public", () => new { 
            Message = "Dieser Endpunkt ist öffentlich zugänglich",
            Timestamp = DateTime.UtcNow 
        })
        .WithName("PublicEndpoint")
        .WithSummary("Öffentlicher Test-Endpunkt")
        .WithDescription("Keine Authentifizierung erforderlich")
        .AllowAnonymous();

        // =====================================================================
        // Authentifizierter Endpunkt - zeigt Benutzerinformationen
        // =====================================================================
        group.MapGet("/me", GetCurrentUser)
            .WithName("GetCurrentUser")
            .WithSummary("Zeigt Informationen des aktuellen Benutzers")
            .WithDescription("Zeigt User-ID, Rollen, Zeitzone und Kultur aus dem JWT-Token")
            .RequireAuthorization();

        // =====================================================================
        // Endpunkt nur für Admin
        // =====================================================================
        group.MapGet("/admin-only", () => new { 
            Message = "Du hast Admin-Rechte!",
            Timestamp = DateTime.UtcNow 
        })
        .WithName("AdminOnly")
        .WithSummary("Nur für Admin-Benutzer")
        .RequireAuthorization("IsAdmin");

        // =====================================================================
        // Endpunkt für Admin und Edit
        // =====================================================================
        group.MapGet("/can-edit", () => new { 
            Message = "Du kannst Daten bearbeiten (admin oder edit)",
            Timestamp = DateTime.UtcNow 
        })
        .WithName("CanEditTest")
        .WithSummary("Für Admin und Edit Benutzer")
        .RequireAuthorization("CanEdit");

        // =====================================================================
        // Endpunkt für alle Rollen (readonly, edit, admin)
        // =====================================================================
        group.MapGet("/can-read", () => new { 
            Message = "Du kannst Daten lesen (admin, edit oder readonly)",
            Timestamp = DateTime.UtcNow 
        })
        .WithName("CanReadTest")
        .WithSummary("Für Admin, Edit und Readonly Benutzer")
        .RequireAuthorization("CanRead");

        // =====================================================================
        // Endpunkt der alle Rollen des Benutzers auflistet
        // =====================================================================
        group.MapGet("/roles", GetUserRoles)
            .WithName("GetUserRoles")
            .WithSummary("Zeigt alle Rollen des Benutzers")
            .RequireAuthorization();

        return app;
    }

    /// <summary>
    /// Handler für GET /api/test/me
    /// Demonstriert wie Benutzerinformationen aus dem Token extrahiert werden.
    /// </summary>
    private static Ok<UserInfoResponse> GetCurrentUser(
        IUserContextService userContext)
    {
        var response = new UserInfoResponse(
            UserId: userContext.UserId ?? "Unbekannt",
            Username: userContext.Username ?? "Unbekannt",
            Email: userContext.Email,
            FirstName: userContext.FirstName,
            LastName: userContext.LastName,
            TimeZone: userContext.TimeZone,
            Culture: userContext.Culture,
            Roles: userContext.Roles.ToList(),
            IsAdmin: userContext.HasRole("admin"),
            CanEdit: userContext.HasAnyRole("admin", "edit"),
            CanRead: userContext.HasAnyRole("admin", "edit", "readonly")
        );

        return TypedResults.Ok(response);
    }

    /// <summary>
    /// Handler für GET /api/test/roles
    /// </summary>
    private static Ok<RolesResponse> GetUserRoles(
        IUserContextService userContext)
    {
        return TypedResults.Ok(new RolesResponse(
            UserId: userContext.UserId ?? "Unbekannt",
            Roles: userContext.Roles.ToList(),
            RoleCheckResults: new Dictionary<string, bool>
            {
                ["admin"] = userContext.HasRole("admin"),
                ["edit"] = userContext.HasRole("edit"),
                ["readonly"] = userContext.HasRole("readonly")
            }
        ));
    }
}

// DTO-Klassen für die Test-Endpunkte
public record UserInfoResponse(
    string UserId,
    string Username,
    string? Email,
    string? FirstName,
    string? LastName,
    string TimeZone,
    string Culture,
    List<string> Roles,
    bool IsAdmin,
    bool CanEdit,
    bool CanRead
);

public record RolesResponse(
    string UserId,
    List<string> Roles,
    Dictionary<string, bool> RoleCheckResults
);
