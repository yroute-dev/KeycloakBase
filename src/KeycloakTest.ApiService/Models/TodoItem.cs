// =============================================================================
// TodoItem.cs - Datenmodell für ToDo-Einträge
// =============================================================================
// Dieses Model repräsentiert einen einzelnen ToDo-Eintrag in MongoDB.
// Es enthält alle notwendigen Felder für CRUD-Operationen und Audit-Informationen.
// =============================================================================

using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace KeycloakTest.ApiService.Models;

/// <summary>
/// Repräsentiert einen ToDo-Eintrag in der Datenbank.
/// Die BsonId-Annotation markiert das Feld als MongoDB-Primärschlüssel.
/// </summary>
public class TodoItem
{
    /// <summary>
    /// Eindeutige ID des ToDo-Eintrags (MongoDB ObjectId).
    /// BsonRepresentation konvertiert automatisch zwischen ObjectId und string.
    /// </summary>
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    /// <summary>
    /// Titel des ToDo-Eintrags - kurze Beschreibung der Aufgabe.
    /// </summary>
    [BsonElement("title")]
    public required string Title { get; set; }

    /// <summary>
    /// Ausführliche Beschreibung der Aufgabe (optional).
    /// </summary>
    [BsonElement("description")]
    public string? Description { get; set; }

    /// <summary>
    /// Status ob die Aufgabe erledigt ist.
    /// Kann auch von "readonly" Benutzern gesetzt werden (Spezialanforderung).
    /// </summary>
    [BsonElement("isCompleted")]
    public bool IsCompleted { get; set; }

    /// <summary>
    /// Priorität der Aufgabe (1 = Hoch, 2 = Mittel, 3 = Niedrig).
    /// </summary>
    [BsonElement("priority")]
    public int Priority { get; set; } = 2;

    /// <summary>
    /// Fälligkeitsdatum der Aufgabe (optional).
    /// </summary>
    [BsonElement("dueDate")]
    public DateTime? DueDate { get; set; }

    /// <summary>
    /// User-ID des Erstellers (aus Keycloak JWT Token).
    /// Wird für Autorisierung und Filterung verwendet.
    /// </summary>
    [BsonElement("userId")]
    public required string UserId { get; set; }

    /// <summary>
    /// Zeitzone des Benutzers bei der Erstellung.
    /// Wichtig für korrekte Datumsanzeige.
    /// </summary>
    [BsonElement("userTimeZone")]
    public string? UserTimeZone { get; set; }

    /// <summary>
    /// Kultur/Sprache des Benutzers.
    /// Für Lokalisierung der Ausgabe.
    /// </summary>
    [BsonElement("userCulture")]
    public string? UserCulture { get; set; }

    /// <summary>
    /// Zeitstempel der Erstellung (UTC).
    /// Wird automatisch beim Erstellen gesetzt.
    /// </summary>
    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Zeitstempel der letzten Änderung (UTC).
    /// Wird bei jeder Aktualisierung aktualisiert.
    /// </summary>
    [BsonElement("updatedAt")]
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// User-ID des letzten Bearbeiters.
    /// Für Audit-Trail.
    /// </summary>
    [BsonElement("updatedBy")]
    public string? UpdatedBy { get; set; }
}
