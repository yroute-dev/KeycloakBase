// =============================================================================
// TodoValidators.cs - Eingabevalidierung mit FluentValidation
// =============================================================================
// FluentValidation ist eine Best-Practice-Bibliothek für Validierung in .NET.
// Vorteile gegenüber DataAnnotations:
// - Testbar (Validierungslogik kann Unit-getestet werden)
// - Lesbar (Fluent API)
// - Erweiterbar (eigene Validierungsregeln)
// - Separation of Concerns (Validierung getrennt vom Model)
// =============================================================================

using FluentValidation;
using KeycloakTest.ApiService.Dtos;

namespace KeycloakTest.ApiService.Validators;

/// <summary>
/// Validierung für CreateTodoRequest.
/// Wird automatisch durch DI aufgelöst wenn der Endpoint validiert.
/// </summary>
public class CreateTodoRequestValidator : AbstractValidator<CreateTodoRequest>
{
    public CreateTodoRequestValidator()
    {
        // Titel ist Pflichtfeld und darf nicht leer sein
        RuleFor(x => x.Title)
            .NotEmpty()
            .WithMessage("Titel ist erforderlich")
            .MaximumLength(200)
            .WithMessage("Titel darf maximal 200 Zeichen lang sein")
            .MinimumLength(3)
            .WithMessage("Titel muss mindestens 3 Zeichen lang sein");

        // Beschreibung ist optional, aber wenn angegeben, max. 2000 Zeichen
        RuleFor(x => x.Description)
            .MaximumLength(2000)
            .WithMessage("Beschreibung darf maximal 2000 Zeichen lang sein")
            .When(x => x.Description != null);

        // Priorität muss zwischen 1 und 3 liegen
        RuleFor(x => x.Priority)
            .InclusiveBetween(1, 3)
            .WithMessage("Priorität muss zwischen 1 (Hoch) und 3 (Niedrig) liegen");

        // Fälligkeitsdatum muss in der Zukunft liegen (wenn angegeben)
        RuleFor(x => x.DueDate)
            .GreaterThan(DateTime.UtcNow.AddMinutes(-1)) // Kleine Toleranz für Zeitsynchronisation
            .WithMessage("Fälligkeitsdatum muss in der Zukunft liegen")
            .When(x => x.DueDate.HasValue);
    }
}

/// <summary>
/// Validierung für UpdateTodoRequest (vollständiges Update).
/// </summary>
public class UpdateTodoRequestValidator : AbstractValidator<UpdateTodoRequest>
{
    public UpdateTodoRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty()
            .WithMessage("Titel ist erforderlich")
            .MaximumLength(200)
            .WithMessage("Titel darf maximal 200 Zeichen lang sein")
            .MinimumLength(3)
            .WithMessage("Titel muss mindestens 3 Zeichen lang sein");

        RuleFor(x => x.Description)
            .MaximumLength(2000)
            .WithMessage("Beschreibung darf maximal 2000 Zeichen lang sein")
            .When(x => x.Description != null);

        RuleFor(x => x.Priority)
            .InclusiveBetween(1, 3)
            .WithMessage("Priorität muss zwischen 1 (Hoch) und 3 (Niedrig) liegen");

        // Beim Update: Fälligkeitsdatum kann auch in der Vergangenheit sein
        // (für bestehende Aufgaben die überfällig sind)
    }
}

/// <summary>
/// Validierung für PatchTodoCompletedRequest.
/// Einfache Validierung, da nur ein Boolean-Feld.
/// </summary>
public class PatchTodoCompletedRequestValidator : AbstractValidator<PatchTodoCompletedRequest>
{
    public PatchTodoCompletedRequestValidator()
    {
        // IsCompleted ist ein bool, keine spezielle Validierung nötig
        // Wir könnten hier Business-Logik hinzufügen, z.B.:
        // - Prüfen ob die Aufgabe bereits erledigt ist
        // - Logging wenn Status geändert wird
    }
}

/// <summary>
/// Validierung für TodoQueryParameters (Abfrage-Parameter).
/// Verhindert ungültige Paginierung und Sortierung.
/// </summary>
public class TodoQueryParametersValidator : AbstractValidator<TodoQueryParameters>
{
    // Erlaubte Sortierfelder (Whitelist gegen SQL Injection o.ä.)
    private static readonly string[] AllowedSortFields = 
        ["title", "priority", "dueDate", "createdAt", "isCompleted"];

    public TodoQueryParametersValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1)
            .WithMessage("Seitennummer muss mindestens 1 sein");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100)
            .WithMessage("Seitengröße muss zwischen 1 und 100 liegen");

        RuleFor(x => x.Priority)
            .InclusiveBetween(1, 3)
            .WithMessage("Prioritätsfilter muss zwischen 1 und 3 liegen")
            .When(x => x.Priority.HasValue);

        RuleFor(x => x.SearchTerm)
            .MaximumLength(100)
            .WithMessage("Suchbegriff darf maximal 100 Zeichen lang sein")
            .When(x => x.SearchTerm != null);

        // Whitelist für Sortierfelder (Sicherheit!)
        RuleFor(x => x.SortBy)
            .Must(sortBy => string.IsNullOrWhiteSpace(sortBy)
                || AllowedSortFields.Contains(sortBy.ToLowerInvariant()))
            .WithMessage($"Sortierfeld muss eines von: {string.Join(", ", AllowedSortFields)} sein");

        RuleFor(x => x.SortDescending)
            .Must(value => value is null || value is true or false)
            .WithMessage("SortDescending muss true oder false sein");
    }
}
