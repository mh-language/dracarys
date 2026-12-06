using System.Net;
using System.Text.Json.Nodes;
using Dracarys.Api.Tests.Support;

namespace Dracarys.Api.Tests;

/// <summary>
/// F02-T10: the HTTP examples of <c>doc/fixtures-de-teste.md</c>, with the bodies read from the
/// document itself.
/// </summary>
public sealed class FixtureExampleTests : IDisposable
{
    readonly ApiHost host = new();

    public FixtureExampleTests() => host.Db.WithFixtureCatalog();

    public void Dispose() => host.Dispose();

    [Fact]
    public async Task Fixture_ex01_01_accepts_repeats_with_the_same_id_and_refuses_another_date()
    {
        var body = FixtureDocument.JsonBlock(FixtureDocument.RequestExecution);
        var expected = FixtureDocument.JsonObject(FixtureDocument.RequestExecution, index: 1);

        // 202 with Location and {id}; the fixture's id belongs to the double, the API generates its own.
        var id = await host.PostAccepted("/v1/executions", body, "fixture-ex01-01");
        Assert.Equal(expected.Select(field => field.Key), ["id"]);

        // The same key and body within the window: the same id, and the queue keeps one command.
        host.Clock.Advance(TimeSpan.FromMinutes(5));
        Assert.Equal(id, await host.PostAccepted("/v1/executions", body, "fixture-ex01-01"));
        Assert.Equal(1L, host.Db.CountCommands());
        Assert.Equal(1L, host.Db.Scalar("SELECT count(*) FROM command WHERE status = 'pending'"));

        // The same key with reference_date 2026-12-02: 409 IDEMPOTENCY_CONFLICT.
        var otherDate = FixtureDocument.JsonObject(FixtureDocument.RequestExecution);
        otherDate["parameters"]!["reference_date"] = "2026-12-02";

        using var conflict = await host.Post("/v1/executions", otherDate.ToJsonString(), "fixture-ex01-01");
        await Responses.AssertProblem(conflict, HttpStatusCode.Conflict, "IDEMPOTENCY_CONFLICT");
        Assert.Equal(1L, host.Db.CountCommands());
    }

    [Fact]
    public async Task The_execution_that_opened_issue_42_is_returned_as_recorded_by_drogon()
    {
        var expected = FixtureDocument.JsonObject(FixtureDocument.ExecutionOfIssue42);
        Assert.Equal("cd1d4754-e57a-4162-8f4a-d9ab2df7f107", (string)expected["id"]!);

        host.Db.InsertExecution(expected);

        using var response = await host.Get("/v1/executions/cd1d4754-e57a-4162-8f4a-d9ab2df7f107");
        var execution = await Responses.AssertExecution(response);

        Assert.True(JsonNode.DeepEquals(expected, JsonNode.Parse(execution.GetRawText())), execution.GetRawText());
        Assert.Equal("https://github.example.test/fixtures/automations/issues/42", execution.GetProperty("result").GetProperty("issue_url").GetString());
    }

    [Fact]
    public async Task The_validation_of_candidate_42_01_is_accepted_with_a_new_id()
    {
        var body = FixtureDocument.JsonObject(FixtureDocument.RequestValidation);
        Assert.Equal("candidate-42-01", (string)body["candidate_version_id"]!);
        host.AddCandidate("candidate-42-01");

        var previous = await host.PostAccepted("/v1/executions", """{"automation_id": "extract-orders"}""");
        var id = await host.PostAccepted("/v1/internal/validations", body.ToJsonString());
        Assert.NotEqual(previous, id);

        using var response = await host.Get($"/v1/executions/{id}");
        var execution = await Responses.AssertExecution(response);
        Assert.Equal("validation", execution.GetProperty("origin").GetString());
        Assert.Equal("extract-orders", execution.GetProperty("automation_id").GetString());

        var command = host.Db.Command(id);
        Assert.Equal("candidate-42-01", command["candidate_version_id"]);
        Assert.Equal("linux-dotnet8-x64", command["profile_id"]);
        Assert.Equal(42L, command["issue_number"]);
    }
}
