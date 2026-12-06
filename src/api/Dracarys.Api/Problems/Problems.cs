using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Dracarys.Api.Problems;

/// <summary>
/// A kind of HTTP error, with its stable code (F02-T08). The <c>type</c> is
/// <c>urn:dracarys:problem:</c> followed by the code in kebab-case. The codes are listed in
/// <c>doc/glossario.md</c>.
/// </summary>
internal sealed record ProblemKind(string Code, int Status, string Title)
{
    public string Type => "urn:dracarys:problem:" + Code.ToLowerInvariant().Replace('_', '-');
}

/// <summary>The problem codes of the API.</summary>
internal static class ProblemKinds
{
    public static readonly ProblemKind MalformedRequest = new("MALFORMED_REQUEST", StatusCodes.Status400BadRequest, "The request body is not valid JSON.");
    public static readonly ProblemKind InvalidData = new("INVALID_DATA", StatusCodes.Status422UnprocessableEntity, "The request data is invalid.");
    public static readonly ProblemKind AutomationNotFound = new("AUTOMATION_NOT_FOUND", StatusCodes.Status404NotFound, "Automation not found in the catalog.");
    public static readonly ProblemKind ExecutionNotFound = new("EXECUTION_NOT_FOUND", StatusCodes.Status404NotFound, "Execution not found.");
    public static readonly ProblemKind CandidateNotFound = new("CANDIDATE_NOT_FOUND", StatusCodes.Status404NotFound, "Candidate version not found on this instance.");
    public static readonly ProblemKind AutomationDisabled = new("AUTOMATION_DISABLED", StatusCodes.Status409Conflict, "Automation disabled on this instance.");
    public static readonly ProblemKind IdempotencyConflict = new("IDEMPOTENCY_CONFLICT", StatusCodes.Status409Conflict, "The idempotency key was already used with different content.");
    public static readonly ProblemKind ProfileIncompatible = new("PROFILE_INCOMPATIBLE", StatusCodes.Status422UnprocessableEntity, "The profile does not exist or is not compatible with the automation.");
    public static readonly ProblemKind CatalogUnavailable = new("CATALOG_UNAVAILABLE", StatusCodes.Status503ServiceUnavailable, "The automation catalog has not been loaded yet.");
    public static readonly ProblemKind PersistenceUnavailable = new("PERSISTENCE_UNAVAILABLE", StatusCodes.Status503ServiceUnavailable, "Command persistence is temporarily unavailable.");
    public static readonly ProblemKind InternalError = new("INTERNAL_ERROR", StatusCodes.Status500InternalServerError, "Unexpected error.");

    public static IReadOnlyList<ProblemKind> All { get; } =
    [
        MalformedRequest, InvalidData, AutomationNotFound, ExecutionNotFound, CandidateNotFound,
        AutomationDisabled, IdempotencyConflict, ProfileIncompatible, CatalogUnavailable,
        PersistenceUnavailable, InternalError,
    ];
}

/// <summary>The body of a Problem (RFC 9457) with the <c>code</c> extension.</summary>
internal sealed record ProblemBody(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("status")] int Status,
    [property: JsonPropertyName("code")] string Code,
    [property: JsonPropertyName("detail")] string? Detail);

/// <summary>Problem responses: <c>application/problem+json</c>, without internal data.</summary>
internal static class Problem
{
    public const string ContentType = "application/problem+json";

    static readonly JsonSerializerOptions Options = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static IResult Of(ProblemKind kind, string? detail = null) =>
        TypedResults.Json(Body(kind, detail), Options, ContentType, kind.Status);

    public static ProblemBody Body(ProblemKind kind, string? detail = null) =>
        new(kind.Type, kind.Title, kind.Status, kind.Code, detail);
}
