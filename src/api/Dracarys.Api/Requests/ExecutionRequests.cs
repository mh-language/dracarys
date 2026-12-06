using System.Text.Json;
using Dracarys.Api.Data;

namespace Dracarys.Api.Requests;

/// <summary>Body of <c>POST /v1/executions</c> (schema <c>ExecutionRequest</c>).</summary>
internal sealed record ExecutionRequest(string AutomationId, JsonElement Parameters)
{
    static readonly string[] Properties = ["automation_id", "parameters"];

    /// <summary>The request, or null with the schema problems in <paramref name="problems"/>.</summary>
    public static ExecutionRequest? Parse(JsonElement body, List<string> problems)
    {
        if (!RequestRules.IsObject(body, Properties, problems))
        {
            return null;
        }

        var automationId = RequestRules.RequiredText(body, "automation_id", problems);
        var parameters = RequestRules.OptionalObject(body, "parameters", problems);

        return problems.Count == 0 ? new ExecutionRequest(automationId!, parameters) : null;
    }

    /// <summary>
    /// The command of a manual execution. The hash covers the request with its default applied:
    /// a body without <c>parameters</c> and one with <c>"parameters": {}</c> have the same content.
    /// </summary>
    public NewCommand ToCommand(string? idempotencyKey) => new(
        Operation: CommandStore.ExecutionsOperation,
        Origin: CommandStore.ManualOrigin,
        AutomationId: AutomationId,
        ParametersJson: RequestRules.StoredText(Parameters),
        IdempotencyKey: idempotencyKey,
        ContentHash: JsonCanonicalizer.Hash(writer =>
        {
            writer.WriteStartObject();
            writer.WriteString("automation_id", AutomationId);
            writer.WritePropertyName("parameters");
            Parameters.WriteTo(writer);
            writer.WriteEndObject();
        }));
}

/// <summary>Body of <c>POST /v1/internal/validations</c> (schema <c>ValidationRequest</c>).</summary>
internal sealed record ValidationRequest(
    string AutomationId,
    long IssueNumber,
    string CandidateVersionId,
    string ProfileId,
    JsonElement Parameters)
{
    static readonly string[] Properties = ["automation_id", "issue_number", "candidate_version_id", "profile_id", "parameters"];

    // "<id>.tar" must fit in a file name of 255 characters.
    const int CandidateIdMaxLength = 251;

    /// <summary>The request, or null with the schema problems in <paramref name="problems"/>.</summary>
    public static ValidationRequest? Parse(JsonElement body, List<string> problems)
    {
        if (!RequestRules.IsObject(body, Properties, problems))
        {
            return null;
        }

        var automationId = RequestRules.RequiredText(body, "automation_id", problems);
        var issueNumber = RequestRules.RequiredInteger(body, "issue_number", 1, problems);
        var candidateVersionId = RequestRules.RequiredText(body, "candidate_version_id", problems);
        var profileId = RequestRules.RequiredText(body, "profile_id", problems);
        var parameters = RequestRules.OptionalObject(body, "parameters", problems);

        if (candidateVersionId is not null && !IsFileName(candidateVersionId))
        {
            problems.Add("candidate_version_id must be usable as a file name: no path separators, no reserved characters and not . or ..");
        }

        return problems.Count == 0
            ? new ValidationRequest(automationId!, issueNumber!.Value, candidateVersionId!, profileId!, parameters)
            : null;
    }

    /// <summary>The command of a validation; the hash covers the request with its default applied.</summary>
    public NewCommand ToCommand(string? idempotencyKey) => new(
        Operation: CommandStore.ValidationsOperation,
        Origin: CommandStore.ValidationOrigin,
        AutomationId: AutomationId,
        ParametersJson: RequestRules.StoredText(Parameters),
        IdempotencyKey: idempotencyKey,
        ContentHash: JsonCanonicalizer.Hash(writer =>
        {
            writer.WriteStartObject();
            writer.WriteString("automation_id", AutomationId);
            writer.WriteNumber("issue_number", IssueNumber);
            writer.WriteString("candidate_version_id", CandidateVersionId);
            writer.WriteString("profile_id", ProfileId);
            writer.WritePropertyName("parameters");
            Parameters.WriteTo(writer);
            writer.WriteEndObject();
        }),
        Candidate: new CandidateRun(CandidateVersionId, ProfileId, IssueNumber));

    // The id names the file candidates/<id>.tar, so it cannot leave that directory. The reserved
    // characters are those of Windows, so that the rule is the same on every host.
    static bool IsFileName(string id) =>
        id.Length <= CandidateIdMaxLength
        && id is not "." and not ".."
        && !id.Any(character => character < 0x20 || character == 0x7F || "/\\:*?\"<>|".Contains(character));
}
