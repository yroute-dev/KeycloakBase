// =============================================================================
// UserProfile.cs - Benutzerprofil für Profilbilder und Einstellungen
// =============================================================================
// Speichert zusätzliche Benutzerinformationen, die nicht in Keycloak sind.
// Keycloak ist der "Master" für Identität, hier speichern wir App-spezifische Daten.
// =============================================================================

using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace KeycloakTest.ApiService.Models;

/// <summary>
/// Erweiterte Benutzerinformationen, die in MongoDB gespeichert werden.
/// Keycloak speichert Identitätsdaten, hier speichern wir App-spezifische Daten.
/// </summary>
public class UserProfile
{
    /// <summary>
    /// MongoDB-interne ID.
    /// </summary>
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    /// <summary>
    /// Keycloak User-ID (sub Claim aus JWT).
    /// Dies ist der Verbindungsschlüssel zu Keycloak.
    /// </summary>
    [BsonElement("keycloakUserId")]
    public required string KeycloakUserId { get; set; }

    /// <summary>
    /// Base64-kodiertes Profilbild.
    /// Für einfache Speicherung direkt in MongoDB.
    /// In Produktion: Besser als GridFS oder externer Speicher.
    /// </summary>
    [BsonElement("profileImageBase64")]
    public string? ProfileImageBase64 { get; set; }

    /// <summary>
    /// MIME-Type des Profilbildes (z.B. "image/png", "image/jpeg").
    /// </summary>
    [BsonElement("profileImageMimeType")]
    public string? ProfileImageMimeType { get; set; }

    [BsonElement("addressLine1")]
    public string? AddressLine1 { get; set; }

    [BsonElement("addressLine2")]
    public string? AddressLine2 { get; set; }

    [BsonElement("postalCode")]
    public string? PostalCode { get; set; }

    [BsonElement("city")]
    public string? City { get; set; }

    [BsonElement("country")]
    public string? Country { get; set; }

    /// <summary>
    /// Bevorzugte Zeitzone des Benutzers.
    /// Wird bei API-Anfragen automatisch ausgelesen und weitergegeben.
    /// </summary>
    [BsonElement("preferredTimeZone")]
    public string PreferredTimeZone { get; set; } = "UTC";

    /// <summary>
    /// Bevorzugte Kultur/Sprache.
    /// Beispiel: "de-DE", "en-US"
    /// </summary>
    [BsonElement("preferredCulture")]
    public string PreferredCulture { get; set; } = "de-DE";

    /// <summary>
    /// Zeitpunkt der Profilerstellung.
    /// </summary>
    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Zeitpunkt der letzten Profilaktualisierung.
    /// </summary>
    [BsonElement("updatedAt")]
    public DateTime? UpdatedAt { get; set; }
}
