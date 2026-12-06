using System.Net;
using System.Text.Json;
using Dracarys.Api.Requests;
using Dracarys.Api.Tests.Support;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;

namespace Dracarys.Api.Tests;

/// <summary>F02-T04: <c>POST /v1/executions</c>; F02-CA01, F02-CA04, F02-CA05, F02-CA09.</summary>
public sealed class ExecutionRequestTests : IDisposable
{
    const string Path = "/v1/executions";
    const string Body = """{"automation_id": "extract-orders", "parameters": {"reference_date": "2026-12-03"}}""";

    readonly ApiHost host = new();

    public ExecutionRequestTests() => host.Db.WithFixtureCatalog();

    public void Dispose() => host.Dispose();

    [Fact]
    public async Task Ca01_an_enabled_automation_is_accepted_and_recorded_as_a_pending_manual_command()
    {
        var id = await host.PostAccepted(Path, FixtureDocument.JsonBlock(FixtureDocument.RequestExecution), "fixture-ex01-01");

        Assert.Equal(1L, host.Db.CountCommands());

        var command = host.Db.Command(id);
        Assert.Equal("executions", command["operation"]);
        Assert.Equal("extract-orders", command["automation_id"]);
        Assert.Equal("manual", command["origin"]);
        Assert.Equal("pending", command["status"]);
        Assert.Equal(0L, command["attempts"]);
        Assert.Equal("2026-12-03T13:00:00Z", command["created_at"]);
        Assert.Equal("fixture-ex01-01", command["idempotency_key"]);
        Assert.Matches("^[0-9a-f]{64}$", (string)command["content_hash"]!);
        Assert.Equal("2026-12-04T13:00:00Z", command["key_expires_at"]);
        Assert.Null(command["result"]);
        Assert.Null(command["executed_version"]);
        Assert.Null(command["candidate_version_id"]);

        using var parameters = JsonDocument.Parse((string)command["parameters"]!);
        Assert.Equal("2026-12-03", parameters.RootElement.GetProperty("reference_date").GetString());
    }

    [Fact]
    public async Task Without_a_key_each_request_records_a_command_without_idempotency_columns()
    {
        var first = await host.PostAccepted(Path, Body);
        var second = await host.PostAccepted(Path, Body);

        Assert.NotEqual(first, second);
        Assert.Equal(2L, host.Db.CountCommands());

        var command = host.Db.Command(first);
        Assert.Null(command["idempotency_key"]);
        Assert.Null(command["content_hash"]);
        Assert.Null(command["key_expires_at"]);
    }

    [Fact]
    public async Task Parameters_default_to_an_empty_object_and_keep_their_content()
    {
        var withoutParameters = await host.PostAccepted(Path, """{"automation_id": "extract-orders"}""");
        Assert.Equal("{}", host.Db.Command(withoutParameters)["parameters"]);

        var nested = await host.PostAccepted(Path, """{"automation_id": "extract-orders", "parameters": {"dates": ["2026-12-02", "2026-12-03"], "limit": 1.50, "name": "Pedidos <ação>"}}""");
        Assert.Equal("""{"dates":["2026-12-02","2026-12-03"],"limit":1.50,"name":"Pedidos <ação>"}""", host.Db.Command(nested)["parameters"]);
    }

    [Fact]
    public async Task Ca04_a_disabled_automation_answers_409_and_records_nothing()
    {
        using var response = await host.Post(Path, """{"automation_id": "extract-orders-audit", "parameters": {"reference_date": "2026-12-03"}}""", "audit-01");

        await Responses.AssertProblem(response, HttpStatusCode.Conflict, "AUTOMATION_DISABLED");
        Assert.Equal(0L, host.Db.CountCommands());
    }

    [Fact]
    public async Task Ca05_unknown_automation_malformed_json_and_missing_automation_id_answer_404_400_and_422()
    {
        using var unknown = await host.Post(Path, """{"automation_id": "unknown-automation"}""");
        await Responses.AssertProblem(unknown, HttpStatusCode.NotFound, "AUTOMATION_NOT_FOUND");

        using var malformed = await host.Post(Path, """{"automation_id": "extract-orders", """);
        await Responses.AssertProblem(malformed, HttpStatusCode.BadRequest, "MALFORMED_REQUEST");

        using var missing = await host.Post(Path, """{"parameters": {"reference_date": "2026-12-03"}}""");
        var problem = await Responses.AssertProblem(missing, HttpStatusCode.UnprocessableContent, "INVALID_DATA");
        Assert.Contains("automation_id is required.", problem.GetProperty("detail").GetString());

        Assert.Equal(0L, host.Db.CountCommands());
    }

    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("""{"automation_id": "extract-orders",}""")]
    [InlineData("""{"automation_id": "extract-orders"} {}""")]
    [InlineData("""{"automation_id": "extract-orders" /* comment */}""")]
    [InlineData("""{"automation_id": "extract-orders", "automation_id": "extract-orders-audit"}""")]
    public async Task A_body_that_is_not_one_json_value_answers_400(string body)
    {
        using var response = await host.Post(Path, body);

        await Responses.AssertProblem(response, HttpStatusCode.BadRequest, "MALFORMED_REQUEST");
    }

    [Theory]
    [InlineData("[]", "The body must be a JSON object.")]
    [InlineData("\"extract-orders\"", "The body must be a JSON object.")]
    [InlineData("{}", "automation_id is required.")]
    [InlineData("""{"automation_id": ""}""", "automation_id must not be empty.")]
    [InlineData("""{"automation_id": 5}""", "automation_id must be a string.")]
    [InlineData("""{"automation_id": null}""", "automation_id must be a string.")]
    [InlineData("""{"automation_id": "extract-orders", "parameters": []}""", "parameters must be a JSON object.")]
    [InlineData("""{"automation_id": "extract-orders", "parameters": null}""", "parameters must be a JSON object.")]
    [InlineData("""{"automation_id": "extract-orders", "profile_id": "linux-dotnet8-x64"}""", "Unexpected property: profile_id.")]
    public async Task A_body_outside_the_schema_answers_422(string body, string detail)
    {
        using var response = await host.Post(Path, body);

        var problem = await Responses.AssertProblem(response, HttpStatusCode.UnprocessableContent, "INVALID_DATA");
        Assert.Contains(detail, problem.GetProperty("detail").GetString());
        Assert.Equal(0L, host.Db.CountCommands());
    }

    [Fact]
    public async Task An_idempotency_key_longer_than_128_characters_answers_422()
    {
        using var response = await host.Post(Path, Body, new string('k', 129));

        var problem = await Responses.AssertProblem(response, HttpStatusCode.UnprocessableContent, "INVALID_DATA");
        Assert.Equal("Idempotency-Key must have 1 to 128 characters.", problem.GetProperty("detail").GetString());
        Assert.Equal(0L, host.Db.CountCommands());
    }

    [Fact]
    public void An_empty_or_repeated_idempotency_key_is_refused()
    {
        // HttpClient drops an empty header, so the rule is checked on the request as Kestrel delivers it.
        var empty = new DefaultHttpContext();
        empty.Request.Headers["Idempotency-Key"] = "";
        var problems = new List<string>();

        Assert.Null(RequestRules.IdempotencyKey(empty.Request, problems));
        Assert.Equal(["Idempotency-Key must have 1 to 128 characters."], problems);

        var repeated = new DefaultHttpContext();
        repeated.Request.Headers["Idempotency-Key"] = new StringValues(["a", "b"]);
        problems.Clear();

        Assert.Null(RequestRules.IdempotencyKey(repeated.Request, problems));
        Assert.Equal(["Idempotency-Key must be sent once."], problems);

        var missing = new DefaultHttpContext();
        problems.Clear();

        Assert.Null(RequestRules.IdempotencyKey(missing.Request, problems));
        Assert.Empty(problems);
    }

    [Fact]
    public async Task An_idempotency_key_of_128_characters_is_accepted()
    {
        var key = new string('k', 128);
        var id = await host.PostAccepted(Path, Body, key);

        Assert.Equal(key, host.Db.Command(id)["idempotency_key"]);
    }

    [Fact]
    public async Task Ca09_before_drogon_loads_the_catalog_the_api_answers_503_catalog_unavailable()
    {
        host.Db.Execute("DELETE FROM catalog");

        using var response = await host.Post(Path, Body, "before-catalog");

        await Responses.AssertProblem(response, HttpStatusCode.ServiceUnavailable, "CATALOG_UNAVAILABLE");
        Assert.Equal(0L, host.Db.CountCommands());
    }

    [Fact]
    public async Task Ca09_an_inaccessible_database_answers_503_persistence_unavailable()
    {
        using var missing = new ApiHost(createDatabase: false);
        using var response = await missing.Post(Path, Body, "no-database");

        await Responses.AssertProblem(response, HttpStatusCode.ServiceUnavailable, "PERSISTENCE_UNAVAILABLE");
    }

    [Fact]
    public async Task Ca09_a_file_that_is_not_a_database_answers_503_persistence_unavailable()
    {
        using var corrupt = new ApiHost(createDatabase: false);
        await File.WriteAllTextAsync(corrupt.DatabasePath, new string('x', 4096), TestContext.Current.CancellationToken);

        using var response = await corrupt.Post(Path, Body);

        await Responses.AssertProblem(response, HttpStatusCode.ServiceUnavailable, "PERSISTENCE_UNAVAILABLE");
    }
}
