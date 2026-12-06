using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Dracarys.Api.Tests.Support;

namespace Dracarys.Api.Tests;

/// <summary>F02-T06: <c>GET /v1/executions/{execution_id}</c>; F02-CA06, F02-CA07.</summary>
public sealed class ExecutionQueryTests : IDisposable
{
    readonly ApiHost host = new();

    public void Dispose() => host.Dispose();

    /// <summary>The 200 examples of getExecution in doc/openapi.yaml.</summary>
    public static TheoryData<string> OpenApiExamples => ["pending", "succeeded", "failed"];

    static JsonObject OpenApiExample(string name) => (JsonObject)OpenApiContract
        .Node("paths", "/v1/executions/{execution_id}", "get", "responses", "200", "content", "application/json", "examples", name, "value")
        .DeepClone();

    [Theory]
    [MemberData(nameof(OpenApiExamples))]
    public async Task Ca06_a_command_recorded_as_in_the_openapi_example_is_returned_as_that_example(string example)
    {
        var expected = OpenApiExample(example);
        host.Db.InsertExecution(expected);

        using var response = await host.Get($"/v1/executions/{expected["id"]}");
        var execution = await Responses.AssertExecution(response);

        Assert.True(JsonNode.DeepEquals(expected, JsonNode.Parse(execution.GetRawText())), execution.GetRawText());
    }

    [Fact]
    public async Task Optional_fields_appear_only_when_they_exist()
    {
        var pending = OpenApiExample("pending");
        host.Db.InsertExecution(pending);

        using var response = await host.Get($"/v1/executions/{pending["id"]}");
        var execution = await Responses.AssertExecution(response);

        Assert.Equal(
            ["id", "automation_id", "origin", "status", "created_at", "attempts"],
            execution.EnumerateObject().Select(field => field.Name));
    }

    [Fact]
    public async Task A_running_command_shows_its_start_without_finish_or_result()
    {
        host.Db.InsertExecution(new JsonObject
        {
            ["id"] = "6c3e1a52-7d3b-4c55-a3bb-1e8f0c2b9d10",
            ["automation_id"] = "extract-orders",
            ["origin"] = "scheduled",
            ["status"] = "running",
            ["created_at"] = "2026-12-03T13:00:00Z",
            ["started_at"] = "2026-12-03T13:00:02Z",
            ["attempts"] = 1,
            ["executed_version"] = "d5f265b8cb2cb7dc9057def13c0887c135de883d",
        });

        using var response = await host.Get("/v1/executions/6c3e1a52-7d3b-4c55-a3bb-1e8f0c2b9d10");
        var execution = await Responses.AssertExecution(response);

        Assert.Equal("scheduled", execution.GetProperty("origin").GetString());
        Assert.Equal("2026-12-03T13:00:02Z", execution.GetProperty("started_at").GetString());
        Assert.False(execution.TryGetProperty("finished_at", out _));
        Assert.False(execution.TryGetProperty("result", out _));
    }

    [Fact]
    public async Task A_failed_execution_answers_200_with_the_failure()
    {
        var failed = OpenApiExample("failed");
        host.Db.InsertExecution(failed);

        using var response = await host.Get($"/v1/executions/{failed["id"]}");
        var execution = await Responses.AssertExecution(response);

        Assert.Equal("failed", execution.GetProperty("status").GetString());
        Assert.Equal("TIMEOUT", execution.GetProperty("result").GetProperty("failure").GetProperty("code").GetString());
    }

    [Fact]
    public async Task The_result_keeps_only_the_contract_fields_with_their_types()
    {
        var succeeded = OpenApiExample("succeeded");
        succeeded["result"] = new JsonObject
        {
            ["summary"] = "Orders extracted.",
            ["exit_code"] = 0,
            ["data"] = new JsonObject { ["total_orders"] = 2 },
            ["work_directory"] = "/var/lib/dracarys/work/4ed42947",
            ["issue_url"] = "not a url",
        };
        host.Db.InsertExecution(succeeded);

        using var response = await host.Get($"/v1/executions/{succeeded["id"]}");
        var execution = await Responses.AssertExecution(response);

        Assert.Equal(
            ["summary", "exit_code", "data"],
            execution.GetProperty("result").EnumerateObject().Select(field => field.Name));
    }

    [Fact]
    public async Task Ca07_an_unknown_id_answers_404()
    {
        using var response = await host.Get($"/v1/executions/{Guid.NewGuid()}");

        await Responses.AssertProblem(response, HttpStatusCode.NotFound, "EXECUTION_NOT_FOUND");
    }

    [Theory]
    [InlineData("not-a-uuid")]
    [InlineData("4ed42947-38a3-4bd1-9682")]
    [InlineData("4ed4294738a34bd19682d87f82a1888d")]
    [InlineData("{4ed42947-38a3-4bd1-9682-d87f82a1888d}")]
    [InlineData("4ed42947-38a3-4bd1-9682-d87f82a1888g")]
    public async Task Ca07_an_id_that_is_not_a_uuid_answers_422(string id)
    {
        using var response = await host.Get($"/v1/executions/{Uri.EscapeDataString(id)}");

        var problem = await Responses.AssertProblem(response, HttpStatusCode.UnprocessableContent, "INVALID_DATA");
        Assert.Equal("execution_id must be a UUID.", problem.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task An_id_in_uppercase_finds_the_command()
    {
        var pending = OpenApiExample("pending");
        host.Db.InsertExecution(pending);

        using var response = await host.Get($"/v1/executions/{((string)pending["id"]!).ToUpperInvariant()}");
        var execution = await Responses.AssertExecution(response);

        Assert.Equal((string)pending["id"]!, execution.GetProperty("id").GetString());
    }

    [Fact]
    public async Task A_query_with_the_database_unavailable_answers_503()
    {
        using var missing = new ApiHost(createDatabase: false);
        using var response = await missing.Get($"/v1/executions/{Guid.NewGuid()}");

        var problem = await Responses.AssertProblem(response, HttpStatusCode.ServiceUnavailable, "PERSISTENCE_UNAVAILABLE");

        // No internal data: neither the path nor the SQLite error.
        Assert.DoesNotContain(missing.Root, problem.GetRawText());
        Assert.DoesNotContain("SQLite", problem.GetRawText(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task The_execution_written_by_post_is_read_back_as_pending()
    {
        host.Db.WithFixtureCatalog();
        var id = await host.PostAccepted("/v1/executions", """{"automation_id": "extract-orders"}""");

        using var response = await host.Get($"/v1/executions/{id}");
        var execution = await Responses.AssertExecution(response);

        Assert.True(JsonNode.DeepEquals(
            JsonNode.Parse($$"""{"id": "{{id}}", "automation_id": "extract-orders", "origin": "manual", "status": "pending", "created_at": "2026-12-03T13:00:00Z", "attempts": 0}"""),
            JsonNode.Parse(execution.GetRawText())));
    }
}
