// =============================================================================
// ITodoService.cs - Interface für ToDo-Business-Logik
// =============================================================================
// Interface für den ToDo-Service.
// Definiert alle Operationen, die auf ToDo-Einträgen ausgeführt werden können.
// Die Implementierung kümmert sich um Datenbankzugriff und Geschäftslogik.
// =============================================================================

using KeycloakTest.ApiService.Dtos;
using KeycloakTest.ApiService.Models;

namespace KeycloakTest.ApiService.Services;

/// <summary>
/// Service-Interface für ToDo-Operationen.
/// Abstrahiert die Datenbankoperationen und Geschäftslogik.
/// </summary>
public interface ITodoService
{
    /// <summary>
    /// Ruft eine paginierte Liste von ToDo-Einträgen ab.
    /// </summary>
    /// <param name="parameters">Filter-, Sortier- und Paginierungsparameter.</param>
    /// <param name="cancellationToken">Token für Abbruch.</param>
    /// <returns>Paginierte Liste von ToDo-Einträgen.</returns>
    Task<TodoListResponse> GetTodosAsync(
        TodoQueryParameters parameters, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Ruft einen einzelnen ToDo-Eintrag anhand der ID ab.
    /// </summary>
    /// <param name="id">ID des ToDo-Eintrags.</param>
    /// <param name="cancellationToken">Token für Abbruch.</param>
    /// <returns>ToDo-Eintrag oder null wenn nicht gefunden.</returns>
    Task<TodoResponse?> GetTodoByIdAsync(
        string id, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Erstellt einen neuen ToDo-Eintrag.
    /// </summary>
    /// <param name="request">Daten für den neuen Eintrag.</param>
    /// <param name="cancellationToken">Token für Abbruch.</param>
    /// <returns>Der erstellte ToDo-Eintrag.</returns>
    Task<TodoResponse> CreateTodoAsync(
        CreateTodoRequest request, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Aktualisiert einen ToDo-Eintrag vollständig (PUT).
    /// </summary>
    /// <param name="id">ID des zu aktualisierenden Eintrags.</param>
    /// <param name="request">Neue Daten.</param>
    /// <param name="cancellationToken">Token für Abbruch.</param>
    /// <returns>Der aktualisierte Eintrag oder null wenn nicht gefunden.</returns>
    Task<TodoResponse?> UpdateTodoAsync(
        string id, 
        UpdateTodoRequest request, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Aktualisiert nur den Erledigt-Status (PATCH).
    /// Diese Operation ist auch für "readonly" Benutzer erlaubt!
    /// </summary>
    /// <param name="id">ID des Eintrags.</param>
    /// <param name="request">Neuer Erledigt-Status.</param>
    /// <param name="cancellationToken">Token für Abbruch.</param>
    /// <returns>Der aktualisierte Eintrag oder null wenn nicht gefunden.</returns>
    Task<TodoResponse?> PatchTodoCompletedAsync(
        string id, 
        PatchTodoCompletedRequest request, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Löscht einen ToDo-Eintrag.
    /// </summary>
    /// <param name="id">ID des zu löschenden Eintrags.</param>
    /// <param name="cancellationToken">Token für Abbruch.</param>
    /// <returns>True wenn gelöscht, false wenn nicht gefunden.</returns>
    Task<bool> DeleteTodoAsync(
        string id, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Prüft ob der aktuelle Benutzer Besitzer des ToDo-Eintrags ist.
    /// </summary>
    /// <param name="id">ID des Eintrags.</param>
    /// <param name="cancellationToken">Token für Abbruch.</param>
    /// <returns>True wenn der Benutzer Besitzer ist.</returns>
    Task<bool> IsOwnerAsync(
        string id, 
        CancellationToken cancellationToken = default);
}
