// =============================================================================
// TodoDtos.cs - Data Transfer Objects für die ToDo-API
// =============================================================================
// DTOs trennen die API-Schnittstelle von den internen Datenbankmodellen.
// Dies ermöglicht:
// - Änderungen am DB-Schema ohne API-Breaking-Changes
// - Validierung nur der relevanten Eingabefelder
// - Verbergen von internen Feldern (z.B. UserId wird vom Server gesetzt)
// =============================================================================

namespace KeycloakTest.ApiService.Dtos;

// =============================================================================
// Request DTOs - Was der Client an die API sendet
// =============================================================================

/// <summary>
/// DTO für das Erstellen eines neuen ToDo-Eintrags.
/// Enthält nur die Felder, die der Client angeben darf.
/// UserId, CreatedAt etc. werden vom Server gesetzt.
/// </summary>
public record CreateTodoRequest(
    string Title,
    string? Description,
    int Priority = 2,
    DateTime? DueDate = null
);

/// <summary>
/// DTO für das vollständige Aktualisieren eines ToDo-Eintrags.
/// Alle Felder werden ersetzt (PUT-Semantik).
/// </summary>
public record UpdateTodoRequest(
    string Title,
    string? Description,
    bool IsCompleted,
    int Priority,
    DateTime? DueDate
);

/// <summary>
/// DTO für partielles Update (PATCH).
/// Nur das IsCompleted-Feld wird aktualisiert.
/// Diese Operation ist auch für "readonly" Benutzer erlaubt!
/// </summary>
public record PatchTodoCompletedRequest(
    bool IsCompleted
);

// =============================================================================
// Response DTOs - Was die API an den Client zurückgibt
// =============================================================================

/// <summary>
/// DTO für die Rückgabe eines ToDo-Eintrags.
/// Enthält alle Felder, die der Client sehen darf.
/// </summary>
public record TodoResponse(
    string Id,
    string Title,
    string? Description,
    bool IsCompleted,
    int Priority,
    DateTime? DueDate,
    string UserId,
    string? UserTimeZone,
    string? UserCulture,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    string? UpdatedBy
);

/// <summary>
/// Paginierte Liste von ToDo-Einträgen.
/// Wichtig für große Datenmengen - nie alle Daten auf einmal laden!
/// </summary>
public record TodoListResponse(
    List<TodoResponse> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages
);

// =============================================================================
// Query DTOs - Parameter für Abfragen
// =============================================================================

/// <summary>
/// Query-Parameter für das Abrufen von ToDo-Einträgen.
/// Unterstützt Filterung, Sortierung und Paginierung.
/// </summary>
public record TodoQueryParameters
{
    /// <summary>
    /// Seitennummer (1-basiert).
    /// </summary>
    public int? Page { get; init; } = 1;

    /// <summary>
    /// Anzahl Einträge pro Seite (max. 100).
    /// </summary>
    public int? PageSize { get; init; } = 10;

    /// <summary>
    /// Filter: Nur erledigte oder unerledigte anzeigen.
    /// null = alle anzeigen.
    /// </summary>
    public bool? IsCompleted { get; init; }

    /// <summary>
    /// Filter: Priorität (1, 2, 3).
    /// </summary>
    public int? Priority { get; init; }

    /// <summary>
    /// Suchbegriff für Titel/Beschreibung.
    /// </summary>
    public string? SearchTerm { get; init; }

    /// <summary>
    /// Sortierfeld: "title", "priority", "dueDate", "createdAt".
    /// </summary>
    public string? SortBy { get; init; }

    /// <summary>
    /// Sortierrichtung: true = absteigend, false = aufsteigend.
    /// </summary>
    public bool? SortDescending { get; init; }
}
