using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Dracarys.Api.Tests.Support;

namespace Dracarys.Api.Tests;

/// <summary>F02-T07: <c>POST /v1/internal/validations</c>; F02-CA08.</summary>
public sealed class ValidationRequestTests : IDisposable
{
    const string Path = "/v1/internal/validations";
    const string Candidate = "candidate-42-01";

    readonly ApiHost host = new();

    public ValidationRequestTests() => host.Db.WithFixtureCatalog();

    public void Dispose() => host.Dispose();

    static JsonObject Body() => new()
    {
        ["automation_id"] = "extract-orders",
        ["issue_number"] = 42,
        ["candidate_version_id"] = Candidate,
        ["profile_id"] = "linux-dotnet8-x64",
        ["parameters"] = new JsonObject { ["reference_date"] = "2026-12-03" },
    };

    static string With(string property, JsonNode? value)
    {
        var body = Body();
        body[property] = value;

        return body.ToJsonString();
    }

    static string Without(string property)
    {
        var body = Body();
        body.Remove(property);

        return body.ToJsonString();
    }

    [Fact]
    public async Task Ca08_a_registered_candidate_is_accepted_without_authentication_and_read_back_as_validation()
    {
        host.AddCandidate(Candidate);

        var id = await host.PostAccepted(Path, Body().ToJsonString());

        var command = host.Db.Command(id);
        Assert.Equal("validations", command["operation"]);
        Assert.Equal("validation", command["origin"]);
        Assert.Equal("pending", command["status"]);
        Assert.Equal(Candidate, command["candidate_version_id"]);
        Assert.Equal("linux-dotnet8-x64", command["profile_id"]);
        Assert.Equal(42L, command["issue_number"]);
        Assert.Equal("""{"reference_date":"2026-12-03"}""", command["parameters"]);

        using var response = await host.Get($"/v1/executions/{id}");
        var execution = await Responses.AssertExecution(response);
        Assert.Equal("validation", execution.GetProperty("origin").GetString());
        Assert.Equal("pending", execution.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Ca08_without_the_candidate_file_the_answer_is_404()
    {
        using var response = await host.Post(Path, Body().ToJsonString());

        await Responses.AssertProblem(response, HttpStatusCode.NotFound, "CANDIDATE_NOT_FOUND");
        Assert.Equal(0L, host.Db.CountCommands());
    }

    [Fact]
    public async Task A_candidate_directory_is_not_a_candidate_file()
    {
        Directory.CreateDirectory(System.IO.Path.Combine(host.DataDirectory, "candidates", Candidate + ".tar"));

        using var response = await host.Post(Path, Body().ToJsonString());

        await Responses.AssertProblem(response, HttpStatusCode.NotFound, "CANDIDATE_NOT_FOUND");
    }

    [Theory]
    [InlineData("automation_id")]
    [InlineData("issue_number")]
    [InlineData("candidate_version_id")]
    [InlineData("profile_id")]
    public async Task A_missing_required_field_answers_422(string property)
    {
        host.AddCandidate(Candidate);

        using var response = await host.Post(Path, Without(property));

        var problem = await Responses.AssertProblem(response, HttpStatusCode.UnprocessableContent, "INVALID_DATA");
        Assert.Contains($"{property} is required.", problem.GetProperty("detail").GetString());
        Assert.Equal(0L, host.Db.CountCommands());
    }

    public static TheoryData<string, string> InvalidFields => new()
    {
        { "issue_number", "0" },
        { "issue_number", "-1" },
        { "issue_number", "4.5" },
        { "issue_number", "\"42\"" },
        { "issue_number", "null" },
        { "candidate_version_id", "\"\"" },
        { "candidate_version_id", "\"../candidate-42-01\"" },
        { "candidate_version_id", "\"candidates/candidate-42-01\"" },
        { "candidate_version_id", "\"..\"" },
        { "candidate_version_id", "\"a\\\\b\"" },
        { "candidate_version_id", "\"c:candidate\"" },
        { "profile_id", "\"\"" },
        { "automation_id", "42" },
        { "parameters", "\"reference_date=2026-12-03\"" },
        { "requested_by", "\"gendry\"" },
    };

    [Theory]
    [MemberData(nameof(InvalidFields))]
    public async Task A_field_outside_the_schema_answers_422(string property, string json)
    {
        host.AddCandidate(Candidate);

        using var response = await host.Post(Path, With(property, JsonNode.Parse(json)));

        await Responses.AssertProblem(response, HttpStatusCode.UnprocessableContent, "INVALID_DATA");
        Assert.Equal(0L, host.Db.CountCommands());
    }

    [Fact]
    public async Task An_issue_number_written_as_42_0_is_the_integer_42()
    {
        host.AddCandidate(Candidate);

        var id = await host.PostAccepted(Path, Body().ToJsonString().Replace("\"issue_number\":42", "\"issue_number\":42.0"));

        Assert.Equal(42L, host.Db.Command(id)["issue_number"]);
    }

    [Fact]
    public async Task An_unknown_automation_answers_404()
    {
        host.AddCandidate(Candidate);

        using var response = await host.Post(Path, With("automation_id", "unknown-automation"));

        await Responses.AssertProblem(response, HttpStatusCode.NotFound, "AUTOMATION_NOT_FOUND");
    }

    [Fact]
    public async Task An_unknown_profile_answers_422_profile_incompatible()
    {
        host.AddCandidate(Candidate);

        using var response = await host.Post(Path, With("profile_id", "linux-dotnet99-x64"));

        await Responses.AssertProblem(response, HttpStatusCode.UnprocessableContent, "PROFILE_INCOMPATIBLE");
        Assert.Equal(0L, host.Db.CountCommands());
    }

    [Fact]
    public async Task A_registered_profile_other_than_the_automation_one_answers_422_profile_incompatible()
    {
        host.AddCandidate(Candidate);
        host.Db.AddProfile("windows-dotnet-framework-48-x86");

        using var response = await host.Post(Path, With("profile_id", "windows-dotnet-framework-48-x86"));

        await Responses.AssertProblem(response, HttpStatusCode.UnprocessableContent, "PROFILE_INCOMPATIBLE");
    }

    [Fact]
    public async Task A_disabled_automation_answers_409_and_records_nothing()
    {
        host.AddCandidate(Candidate);

        using var response = await host.Post(Path, With("automation_id", "extract-orders-audit"));

        await Responses.AssertProblem(response, HttpStatusCode.Conflict, "AUTOMATION_DISABLED");
        Assert.Equal(0L, host.Db.CountCommands());
    }

    [Fact]
    public async Task Idempotency_works_as_in_executions_on_the_validations_operation()
    {
        host.AddCandidate(Candidate);

        var first = await host.PostAccepted(Path, Body().ToJsonString(), "gendry-42-01");
        Assert.Equal(first, await host.PostAccepted(Path, Body().ToJsonString(), "gendry-42-01"));

        using var conflict = await host.Post(Path, With("issue_number", 43), "gendry-42-01");
        await Responses.AssertProblem(conflict, HttpStatusCode.Conflict, "IDEMPOTENCY_CONFLICT");

        Assert.Equal(1L, host.Db.CountCommands());
        Assert.Equal("validations", host.Db.Command(first)["operation"]);
    }

    [Fact]
    public async Task Before_the_catalog_is_loaded_the_answer_is_503()
    {
        host.AddCandidate(Candidate);
        host.Db.Execute("DELETE FROM catalog");

        using var response = await host.Post(Path, Body().ToJsonString());

        await Responses.AssertProblem(response, HttpStatusCode.ServiceUnavailable, "CATALOG_UNAVAILABLE");
    }

    [Fact]
    public async Task Malformed_json_answers_400()
    {
        using var response = await host.Post(Path, "{\"automation_id\": ");

        await Responses.AssertProblem(response, HttpStatusCode.BadRequest, "MALFORMED_REQUEST");
    }

    [Fact]
    public async Task Parameters_are_optional()
    {
        host.AddCandidate(Candidate);

        var id = await host.PostAccepted(Path, Without("parameters"));

        Assert.Equal("{}", host.Db.Command(id)["parameters"]);
        using var parameters = JsonDocument.Parse((string)host.Db.Command(id)["parameters"]!);
        Assert.Equal(JsonValueKind.Object, parameters.RootElement.ValueKind);
    }
}
