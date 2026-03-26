// =============================================================================
// TodoEndpoints.cs - MinimalAPI Endpunkte für ToDo-Operationen
// =============================================================================
// Dieses File definiert alle API-Endpunkte für ToDo-Operationen.
// Best Practices:
// - Extension Methods für saubere Organisation
// - Endpoint-Gruppen mit gemeinsamer Konfiguration
// - Validation mit FluentValidation
// - Typed Results für klare API-Contracts
// - Authorization mit Policies
// =============================================================================

using FluentValidation;
using KeycloakTest.ApiService.Dtos;
using KeycloakTest.ApiService.Services;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace KeycloakTest.ApiService.Endpoints;

/// <summary>
/// Extension Methods für die Registrierung der ToDo-Endpunkte.
/// Diese Struktur hält Program.cs übersichtlich.
/// </summary>
public static class TodoEndpoints
{
    /// <summary>
    /// Registriert alle ToDo-Endpunkte.
    /// Wird in Program.cs aufgerufen: app.MapTodoEndpoints();
    /// </summary>
    public static IEndpointRouteBuilder MapTodoEndpoints(this IEndpointRouteBuilder app)
    {
        // Gruppe für alle ToDo-Endpunkte mit gemeinsamer Konfiguration
        var group = app.MapGroup("/api/todos")
            .WithTags("ToDos") // Swagger-Gruppierung
            .WithOpenApi()     // OpenAPI-Dokumentation aktivieren
            .RequireAuthorization(); // Alle Endpunkte erfordern Authentifizierung

        // =====================================================================
        // GET /api/todos - Liste aller ToDos (paginiert)
        // Erlaubt für: admin, edit, readonly
        // =====================================================================
        group.MapGet("/", GetTodos)
            .WithName("GetTodos")
            .WithSummary("Ruft eine paginierte Liste von ToDo-Einträgen ab")
            .WithDescription("Unterstützt Filterung, Sortierung und Paginierung. " +
                           "Gibt nur ToDos des authentifizierten Benutzers zurück.")
            .Produces<TodoListResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .RequireAuthorization("CanRead"); // Policy: admin, edit, oder readonly

        // =====================================================================
        // GET /api/todos/{id} - Einzelnes ToDo abrufen
        // Erlaubt für: admin, edit, readonly
        // =====================================================================
        group.MapGet("/{id}", GetTodoById)
            .WithName("GetTodoById")
            .WithSummary("Ruft ein einzelnes ToDo anhand der ID ab")
            .Produces<TodoResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized)
            .RequireAuthorization("CanRead");

        // =====================================================================
        // POST /api/todos - Neues ToDo erstellen
        // Erlaubt für: admin, edit (NICHT readonly!)
        // =====================================================================
        group.MapPost("/", CreateTodo)
            .WithName("CreateTodo")
            .WithSummary("Erstellt ein neues ToDo")
            .WithDescription("Erfordert mindestens 'edit' Berechtigung. " +
                           "readonly-Benutzer können keine ToDos erstellen.")
            .Produces<TodoResponse>(StatusCodes.Status201Created)
            .Produces<ValidationProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .RequireAuthorization("CanEdit"); // Policy: admin oder edit

        // =====================================================================
        // PUT /api/todos/{id} - ToDo vollständig aktualisieren
        // Erlaubt für: admin, edit
        // =====================================================================
        group.MapPut("/{id}", UpdateTodo)
            .WithName("UpdateTodo")
            .WithSummary("Aktualisiert ein ToDo vollständig")
            .Produces<TodoResponse>(StatusCodes.Status200OK)
            .Produces<ValidationProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .RequireAuthorization("CanEdit");

        // =====================================================================
        // PATCH /api/todos/{id}/completed - Erledigt-Status ändern
        // WICHTIG: Erlaubt für: admin, edit, readonly!
        // Dies ist die Spezialanforderung: readonly darf ToDos als erledigt markieren
        // =====================================================================
        group.MapPatch("/{id}/completed", PatchTodoCompleted)
            .WithName("PatchTodoCompleted")
            .WithSummary("Ändert nur den Erledigt-Status eines ToDos")
            .WithDescription("ACHTUNG: Diese Operation ist auch für 'readonly' Benutzer erlaubt! " +
                           "Dies ist ein bewusstes Design-Decision für den Anwendungsfall.")
            .Produces<TodoResponse>(StatusCodes.Status200OK)
            .Produces<ValidationProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized)
            .RequireAuthorization("CanRead"); // Absichtlich "CanRead" - readonly darf patchen!

        // =====================================================================
        // DELETE /api/todos/{id} - ToDo löschen
        // Erlaubt für: admin, edit
        // =====================================================================
        group.MapDelete("/{id}", DeleteTodo)
            .WithName("DeleteTodo")
            .WithSummary("Löscht ein ToDo")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .RequireAuthorization("CanEdit");

        return app;
    }

    // =========================================================================
    // Handler-Methoden
    // Jede Methode ist eine separate Funktion für bessere Testbarkeit
    // =========================================================================

    /// <summary>
    /// Handler für GET /api/todos
    /// </summary>
    private static async Task<Results<Ok<TodoListResponse>, ValidationProblem>> GetTodos(
        [AsParameters] TodoQueryParameters parameters,
        IValidator<TodoQueryParameters> validator,
        ITodoService todoService,
        CancellationToken cancellationToken)
    {
        // Validierung der Query-Parameter
        var validationResult = await validator.ValidateAsync(parameters, cancellationToken);
        if (!validationResult.IsValid)
        {
            return TypedResults.ValidationProblem(validationResult.ToDictionary());
        }

        var result = await todoService.GetTodosAsync(parameters, cancellationToken);
        return TypedResults.Ok(result);
    }

    /// <summary>
    /// Handler für GET /api/todos/{id}
    /// </summary>
    private static async Task<Results<Ok<TodoResponse>, NotFound>> GetTodoById(
        string id,
        ITodoService todoService,
        CancellationToken cancellationToken)
    {
        var result = await todoService.GetTodoByIdAsync(id, cancellationToken);
        return result is null 
            ? TypedResults.NotFound() 
            : TypedResults.Ok(result);
    }

    /// <summary>
    /// Handler für POST /api/todos
    /// </summary>
    private static async Task<Results<Created<TodoResponse>, ValidationProblem>> CreateTodo(
        CreateTodoRequest request,
        IValidator<CreateTodoRequest> validator,
        ITodoService todoService,
        CancellationToken cancellationToken)
    {
        // Validierung der Eingabe
        var validationResult = await validator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return TypedResults.ValidationProblem(validationResult.ToDictionary());
        }

        var result = await todoService.CreateTodoAsync(request, cancellationToken);
        
        // Created mit Location-Header für REST-Konformität
        return TypedResults.Created($"/api/todos/{result.Id}", result);
    }

    /// <summary>
    /// Handler für PUT /api/todos/{id}
    /// </summary>
    private static async Task<Results<Ok<TodoResponse>, NotFound, ValidationProblem>> UpdateTodo(
        string id,
        UpdateTodoRequest request,
        IValidator<UpdateTodoRequest> validator,
        ITodoService todoService,
        CancellationToken cancellationToken)
    {
        var validationResult = await validator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return TypedResults.ValidationProblem(validationResult.ToDictionary());
        }

        var result = await todoService.UpdateTodoAsync(id, request, cancellationToken);
        return result is null 
            ? TypedResults.NotFound() 
            : TypedResults.Ok(result);
    }

    /// <summary>
    /// Handler für PATCH /api/todos/{id}/completed
    /// WICHTIG: Keine "CanEdit" Prüfung - auch readonly darf das!
    /// </summary>
    private static async Task<Results<Ok<TodoResponse>, NotFound, ValidationProblem>> PatchTodoCompleted(
        string id,
        PatchTodoCompletedRequest request,
        IValidator<PatchTodoCompletedRequest> validator,
        ITodoService todoService,
        CancellationToken cancellationToken)
    {
        var validationResult = await validator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return TypedResults.ValidationProblem(validationResult.ToDictionary());
        }

        var result = await todoService.PatchTodoCompletedAsync(id, request, cancellationToken);
        return result is null 
            ? TypedResults.NotFound() 
            : TypedResults.Ok(result);
    }

    /// <summary>
    /// Handler für DELETE /api/todos/{id}
    /// </summary>
    private static async Task<Results<NoContent, NotFound>> DeleteTodo(
        string id,
        ITodoService todoService,
        CancellationToken cancellationToken)
    {
        var deleted = await todoService.DeleteTodoAsync(id, cancellationToken);
        return deleted 
            ? TypedResults.NoContent() 
            : TypedResults.NotFound();
    }
}
