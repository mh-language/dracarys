using System.Text.Json;
using System.Text.Json.Nodes;
using Dracarys.Api.Data;
using Dracarys.Api.Problems;
using Dracarys.Api.Requests;
using Microsoft.AspNetCore.Mvc;

namespace Dracarys.Api.Endpoints;

/// <summary>Body of the 202 response (schema <c>ExecutionAccepted</c>).</summary>
internal sealed record ExecutionAccepted(string Id);

/// <summary>The three operations of <c>doc/openapi.yaml</c> 0.1.0.</summary>
internal static class Endpoints
{
    public static WebApplication MapDracarysEndpoints(this WebApplication app)
    {
        app.MapPost("/v1/executions", RequestExecution).WithName("requestExecution");
        app.MapGet("/v1/executions/{execution_id}", GetExecution).WithName("getExecution");
        app.MapPost("/v1/internal/validations", RequestValidation).WithName("requestValidation");

        return app;
    }

    /// <summary><c>POST /v1/executions</c> (F02-T04, F02-T05).</summary>
    static async Task<IResult> RequestExecution(HttpContext context, CommandStore store, CancellationToken cancellationToken)
    {
        using var body = await RequestRules.ReadBodyAsync(context.Request, cancellationToken);

        if (body is null)
        {
            return Problem.Of(ProblemKinds.MalformedRequest);
        }

        var problems = new List<string>();
        var key = RequestRules.IdempotencyKey(context.Request, problems);
        var request = ExecutionRequest.Parse(body.RootElement, problems);

        if (problems.Count > 0 || request is null)
        {
            return Problem.Of(ProblemKinds.InvalidData, string.Join(" ", problems));
        }

        return ToResult(store.Create(request.ToCommand(key)), context.Request);
    }

    /// <summary><c>POST /v1/internal/validations</c> (F02-T07). No authentication at the API.</summary>
    static async Task<IResult> RequestValidation(HttpContext context, CommandStore store, CancellationToken cancellationToken)
    {
        using var body = await RequestRules.ReadBodyAsync(context.Request, cancellationToken);

        if (body is null)
        {
            return Problem.Of(ProblemKinds.MalformedRequest);
        }

        var problems = new List<string>();
        var key = RequestRules.IdempotencyKey(context.Request, problems);
        var request = ValidationRequest.Parse(body.RootElement, problems);

        if (problems.Count > 0 || request is null)
        {
            return Problem.Of(ProblemKinds.InvalidData, string.Join(" ", problems));
        }

        return ToResult(store.Create(request.ToCommand(key)), context.Request);
    }

    /// <summary><c>GET /v1/executions/{execution_id}</c> (F02-T06).</summary>
    static IResult GetExecution([FromRoute(Name = "execution_id")] string executionId, CommandStore store)
    {
        if (!Guid.TryParseExact(executionId, "D", out var id))
        {
            return Problem.Of(ProblemKinds.InvalidData, "execution_id must be a UUID.");
        }

        var row = store.Find(id);

        // A failed execution is still 200: the HTTP status describes the query, not the automation.
        return row is null
            ? Problem.Of(ProblemKinds.ExecutionNotFound)
            : TypedResults.Json(ExecutionView.From(row));
    }

    static IResult ToResult(CreateOutcome outcome, HttpRequest request) => outcome.Status switch
    {
        CreateStatus.Accepted or CreateStatus.Replayed => TypedResults.Accepted(
            $"{request.PathBase}/v1/executions/{outcome.Id}",
            new ExecutionAccepted(outcome.Id!)),
        CreateStatus.IdempotencyConflict => Problem.Of(ProblemKinds.IdempotencyConflict, "Repeat the original content or use a new key."),
        CreateStatus.CatalogUnavailable => Problem.Of(ProblemKinds.CatalogUnavailable, "Drogon has not loaded the catalog of the monorepo yet."),
        CreateStatus.AutomationNotFound => Problem.Of(ProblemKinds.AutomationNotFound, "automation_id is not in the catalog of this instance."),
        CreateStatus.CandidateNotFound => Problem.Of(ProblemKinds.CandidateNotFound, "candidate_version_id has no candidate file on this instance."),
        CreateStatus.ProfileIncompatible => Problem.Of(ProblemKinds.ProfileIncompatible, "profile_id must be the registered profile of the automation."),
        CreateStatus.AutomationDisabled => Problem.Of(ProblemKinds.AutomationDisabled, "This instance does not run the automation."),
        _ => Problem.Of(ProblemKinds.InternalError),
    };
}

/// <summary>
/// A command as the schema <c>Execution</c> describes it. An optional field only appears when it
/// has a value; the result keeps only the fields of <c>ExecutionResult</c>, with their types.
/// The CHECKs of <c>command</c> guarantee <c>finished_at</c> and <c>result</c> in a terminal status
/// and <c>result.failure</c> when the status is <c>failed</c>.
/// </summary>
internal static class ExecutionView
{
    public static JsonObject From(ExecutionRow row)
    {
        var execution = new JsonObject
        {
            ["id"] = row.Id,
            ["automation_id"] = row.AutomationId,
            ["origin"] = row.Origin,
            ["status"] = row.Status,
            ["created_at"] = row.CreatedAt,
        };

        if (row.StartedAt is not null)
        {
            execution["started_at"] = row.StartedAt;
        }

        if (row.FinishedAt is not null)
        {
            execution["finished_at"] = row.FinishedAt;
        }

        execution["attempts"] = row.Attempts;

        // The schema requires at least one character (the database does not check it).
        if (!string.IsNullOrEmpty(row.ExecutedVersion))
        {
            execution["executed_version"] = row.ExecutedVersion;
        }

        if (row.ResultJson is not null && Result(row.ResultJson) is { } result)
        {
            execution["result"] = result;
        }

        return execution;
    }

    static JsonObject? Result(string json)
    {
        using var document = JsonDocument.Parse(json);
        var stored = document.RootElement;

        if (stored.ValueKind != JsonValueKind.Object
            || !stored.TryGetProperty("summary", out var summary)
            || summary.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var result = new JsonObject { ["summary"] = summary.GetString() };

        if (stored.TryGetProperty("exit_code", out var exitCode) && exitCode.ValueKind == JsonValueKind.Number && exitCode.TryGetInt64(out var code))
        {
            result["exit_code"] = code;
        }

        if (stored.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object)
        {
            result["data"] = JsonNode.Parse(data.GetRawText());
        }

        if (stored.TryGetProperty("failure", out var failure)
            && failure.ValueKind == JsonValueKind.Object
            && failure.TryGetProperty("code", out var failureCode) && failureCode.ValueKind == JsonValueKind.String
            && failure.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.String)
        {
            result["failure"] = new JsonObject { ["code"] = failureCode.GetString(), ["message"] = message.GetString() };
        }

        if (stored.TryGetProperty("issue_url", out var issueUrl)
            && issueUrl.ValueKind == JsonValueKind.String
            && Uri.TryCreate(issueUrl.GetString(), UriKind.Absolute, out _))
        {
            result["issue_url"] = issueUrl.GetString();
        }

        return result;
    }
}
