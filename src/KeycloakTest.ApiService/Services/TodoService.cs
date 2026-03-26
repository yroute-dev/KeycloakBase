// =============================================================================
// TodoService.cs - Implementierung der ToDo-Business-Logik
// =============================================================================
// Diese Klasse enthält die gesamte Geschäftslogik für ToDo-Operationen.
// Sie nutzt MongoDB für die Datenspeicherung und den UserContextService
// für Benutzerinformationen (UserId, Zeitzone, Kultur).
// =============================================================================

using KeycloakTest.ApiService.Dtos;
using KeycloakTest.ApiService.Models;
using MongoDB.Driver;

namespace KeycloakTest.ApiService.Services;

/// <summary>
/// Implementierung des ToDo-Services.
/// Verwendet MongoDB für Persistenz und IUserContextService für Benutzerkontext.
/// </summary>
public class TodoService : ITodoService
{
    private readonly IMongoCollection<TodoItem> _todoCollection;
    private readonly IUserContextService _userContext;
    private readonly ILogger<TodoService> _logger;

    // Name der MongoDB-Collection
    private const string CollectionName = "todos";

    public TodoService(
        IMongoDatabase database,
        IUserContextService userContext,
        ILogger<TodoService> logger)
    {
        // MongoDB Collection holen (wird automatisch erstellt wenn nicht vorhanden)
        _todoCollection = database.GetCollection<TodoItem>(CollectionName);
        _userContext = userContext;
        _logger = logger;

        // Index für schnelle Abfragen nach UserId erstellen
        CreateIndexes();
    }

    /// <summary>
    /// Erstellt Indizes für häufige Abfragen.
    /// Wird einmalig beim Start ausgeführt.
    /// </summary>
    private void CreateIndexes()
    {
        try
        {
            var indexKeys = Builders<TodoItem>.IndexKeys;

            // Index auf UserId für schnelle Filterung
            _todoCollection.Indexes.CreateOne(
                new CreateIndexModel<TodoItem>(indexKeys.Ascending(x => x.UserId)));

            // Compound Index für häufige Sortierung
            _todoCollection.Indexes.CreateOne(
                new CreateIndexModel<TodoItem>(
                    indexKeys.Ascending(x => x.UserId).Descending(x => x.CreatedAt)));

            _logger.LogInformation("MongoDB Indizes erstellt");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Fehler beim Erstellen der Indizes (möglicherweise existieren sie bereits)");
        }
    }

    public async Task<TodoListResponse> GetTodosAsync(
        TodoQueryParameters parameters,
        CancellationToken cancellationToken = default)
    {
        var userId = _userContext.UserId
            ?? throw new UnauthorizedAccessException("Benutzer nicht authentifiziert");

        _logger.LogInformation(
            "Lade ToDos für Benutzer {UserId} mit Parametern: Page={Page}, PageSize={PageSize}",
            userId, parameters.Page, parameters.PageSize);

        // Filter aufbauen
        var filterBuilder = Builders<TodoItem>.Filter;
        var filter = filterBuilder.Eq(x => x.UserId, userId);

        // Optional: Filter nach Erledigt-Status
        if (parameters.IsCompleted.HasValue)
        {
            filter &= filterBuilder.Eq(x => x.IsCompleted, parameters.IsCompleted.Value);
        }

        // Optional: Filter nach Priorität
        if (parameters.Priority.HasValue)
        {
            filter &= filterBuilder.Eq(x => x.Priority, parameters.Priority.Value);
        }

        // Optional: Suche in Titel und Beschreibung
        if (!string.IsNullOrWhiteSpace(parameters.SearchTerm))
        {
            // Case-insensitive Suche mit Regex
            var searchFilter = filterBuilder.Or(
                filterBuilder.Regex(x => x.Title,
                    new MongoDB.Bson.BsonRegularExpression(parameters.SearchTerm, "i")),
                filterBuilder.Regex(x => x.Description,
                    new MongoDB.Bson.BsonRegularExpression(parameters.SearchTerm, "i"))
            );
            filter &= searchFilter;
        }

        // Gesamtanzahl für Paginierung
        var totalCount = await _todoCollection.CountDocumentsAsync(filter, cancellationToken: cancellationToken);

        // Sortierung aufbauen
        var sortBuilder = Builders<TodoItem>.Sort;
        var sortBy = string.IsNullOrWhiteSpace(parameters.SortBy)
            ? "createdAt"
            : parameters.SortBy;
        var sortDescending = parameters.SortDescending ?? true;

        SortDefinition<TodoItem> sort = sortBy.ToLowerInvariant() switch
        {
            "title" => sortDescending
                ? sortBuilder.Descending(x => x.Title)
                : sortBuilder.Ascending(x => x.Title),
            "priority" => sortDescending
                ? sortBuilder.Descending(x => x.Priority)
                : sortBuilder.Ascending(x => x.Priority),
            "duedate" => sortDescending
                ? sortBuilder.Descending(x => x.DueDate)
                : sortBuilder.Ascending(x => x.DueDate),
            "iscompleted" => sortDescending
                ? sortBuilder.Descending(x => x.IsCompleted)
                : sortBuilder.Ascending(x => x.IsCompleted),
            _ => sortDescending
                ? sortBuilder.Descending(x => x.CreatedAt)
                : sortBuilder.Ascending(x => x.CreatedAt)
        };

        // Paginierung berechnen
        var skip = (parameters.Page - 1) * parameters.PageSize;

        // Daten abrufen
        var items = await _todoCollection
            .Find(filter)
            .Sort(sort)
            .Skip(skip)
            .Limit(parameters.PageSize)
            .ToListAsync(cancellationToken);

        // In Response-DTOs umwandeln
        var responseItems = items.Select(MapToResponse).ToList();

        return new TodoListResponse(
            Items: responseItems,
            TotalCount: (int)totalCount,
            Page: parameters.Page ?? 1,
            PageSize: parameters.PageSize ?? 10,
            TotalPages: (int)Math.Ceiling((double)totalCount / parameters.PageSize ?? 10)
        );
    }

    public async Task<TodoResponse?> GetTodoByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        var userId = _userContext.UserId
            ?? throw new UnauthorizedAccessException("Benutzer nicht authentifiziert");

        // Finde das Item und stelle sicher, dass es dem Benutzer gehört
        var item = await _todoCollection
            .Find(x => x.Id == id && x.UserId == userId)
            .FirstOrDefaultAsync(cancellationToken);

        return item == null ? null : MapToResponse(item);
    }

    public async Task<TodoResponse> CreateTodoAsync(
        CreateTodoRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = _userContext.UserId
            ?? throw new UnauthorizedAccessException("Benutzer nicht authentifiziert");

        _logger.LogInformation(
            "Erstelle neues ToDo für Benutzer {UserId}: {Title}",
            userId, request.Title);

        // Neues TodoItem erstellen mit allen Kontextinformationen
        var item = new TodoItem
        {
            Title = request.Title,
            Description = request.Description,
            Priority = request.Priority,
            DueDate = request.DueDate,
            IsCompleted = false,
            UserId = userId,
            // Benutzerkontext speichern (nützlich für Reporting/Analytics)
            UserTimeZone = _userContext.TimeZone,
            UserCulture = _userContext.Culture,
            CreatedAt = DateTime.UtcNow
        };

        // In MongoDB speichern
        await _todoCollection.InsertOneAsync(item, cancellationToken: cancellationToken);

        _logger.LogInformation("ToDo erstellt mit ID: {Id}", item.Id);

        return MapToResponse(item);
    }

    public async Task<TodoResponse?> UpdateTodoAsync(
        string id,
        UpdateTodoRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = _userContext.UserId
            ?? throw new UnauthorizedAccessException("Benutzer nicht authentifiziert");

        _logger.LogInformation(
            "Aktualisiere ToDo {Id} für Benutzer {UserId}",
            id, userId);

        // Update Definition erstellen
        var update = Builders<TodoItem>.Update
            .Set(x => x.Title, request.Title)
            .Set(x => x.Description, request.Description)
            .Set(x => x.IsCompleted, request.IsCompleted)
            .Set(x => x.Priority, request.Priority)
            .Set(x => x.DueDate, request.DueDate)
            .Set(x => x.UpdatedAt, DateTime.UtcNow)
            .Set(x => x.UpdatedBy, userId);

        // Finde und aktualisiere das Dokument
        var result = await _todoCollection.FindOneAndUpdateAsync(
            x => x.Id == id && x.UserId == userId,
            update,
            new FindOneAndUpdateOptions<TodoItem> { ReturnDocument = ReturnDocument.After },
            cancellationToken);

        return result == null ? null : MapToResponse(result);
    }

    public async Task<TodoResponse?> PatchTodoCompletedAsync(
        string id,
        PatchTodoCompletedRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = _userContext.UserId
            ?? throw new UnauthorizedAccessException("Benutzer nicht authentifiziert");

        _logger.LogInformation(
            "Setze ToDo {Id} auf IsCompleted={IsCompleted} für Benutzer {UserId}",
            id, request.IsCompleted, userId);

        // Nur IsCompleted und Audit-Felder aktualisieren
        var update = Builders<TodoItem>.Update
            .Set(x => x.IsCompleted, request.IsCompleted)
            .Set(x => x.UpdatedAt, DateTime.UtcNow)
            .Set(x => x.UpdatedBy, userId);

        // WICHTIG: Bei PATCH prüfen wir nur, ob das Item existiert,
        // nicht ob der Benutzer der Owner ist (readonly darf auch patchen)
        var result = await _todoCollection.FindOneAndUpdateAsync(
            x => x.Id == id && x.UserId == userId,
            update,
            new FindOneAndUpdateOptions<TodoItem> { ReturnDocument = ReturnDocument.After },
            cancellationToken);

        return result == null ? null : MapToResponse(result);
    }

    public async Task<bool> DeleteTodoAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        var userId = _userContext.UserId
            ?? throw new UnauthorizedAccessException("Benutzer nicht authentifiziert");

        _logger.LogInformation(
            "Lösche ToDo {Id} für Benutzer {UserId}",
            id, userId);

        // Lösche nur wenn das Item dem Benutzer gehört
        var result = await _todoCollection.DeleteOneAsync(
            x => x.Id == id && x.UserId == userId,
            cancellationToken);

        return result.DeletedCount > 0;
    }

    public async Task<bool> IsOwnerAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        var userId = _userContext.UserId;
        if (userId == null) return false;

        var exists = await _todoCollection
            .Find(x => x.Id == id && x.UserId == userId)
            .AnyAsync(cancellationToken);

        return exists;
    }

    /// <summary>
    /// Konvertiert ein TodoItem zu einem TodoResponse DTO.
    /// Zentralisiert die Mapping-Logik.
    /// </summary>
    private static TodoResponse MapToResponse(TodoItem item) => new(
        Id: item.Id!,
        Title: item.Title,
        Description: item.Description,
        IsCompleted: item.IsCompleted,
        Priority: item.Priority,
        DueDate: item.DueDate,
        UserId: item.UserId,
        UserTimeZone: item.UserTimeZone,
        UserCulture: item.UserCulture,
        CreatedAt: item.CreatedAt,
        UpdatedAt: item.UpdatedAt,
        UpdatedBy: item.UpdatedBy
    );
}
