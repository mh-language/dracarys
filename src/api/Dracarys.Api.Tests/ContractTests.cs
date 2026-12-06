using System.Net;
using System.Text.Json.Nodes;
using Dracarys.Api.Tests.Support;

namespace Dracarys.Api.Tests;

/// <summary>
/// F02-T09: the responses against the schemas of <c>doc/openapi.yaml</c>, with a JSON Schema
/// validator. The helpers of <see cref="Responses"/> validate every response of the other tests too.
/// </summary>
public sealed class ContractTests : IDisposable
{
    readonly ApiHost host = new();

    public void Dispose() => host.Dispose();

    static JsonNode Example(string name) => OpenApiContract
        .Node("paths", "/v1/executions/{execution_id}", "get", "responses", "200", "content", "application/json", "examples", name, "value");

    [Theory]
    [InlineData("pending")]
    [InlineData("succeeded")]
    [InlineData("failed")]
    public void The_execution_examples_of_the_contract_are_valid(string name)
    {
        Assert.Empty(OpenApiContract.Errors("Execution", Example(name)));
    }

    [Fact]
    public void The_validator_enforces_the_conditional_rules_and_the_formats_of_execution()
    {
        var failedWithoutFailure = Example("failed").DeepClone();
        failedWithoutFailure["result"]!.AsObject().Remove("failure");
        Assert.NotEmpty(OpenApiContract.Errors("Execution", failedWithoutFailure));

        var succeededWithoutFinish = Example("succeeded").DeepClone();
        succeededWithoutFinish.AsObject().Remove("finished_at");
        Assert.NotEmpty(OpenApiContract.Errors("Execution", succeededWithoutFinish));

        var succeededWithoutResult = Example("succeeded").DeepClone();
        succeededWithoutResult.AsObject().Remove("result");
        Assert.NotEmpty(OpenApiContract.Errors("Execution", succeededWithoutResult));

        var badId = Example("pending").DeepClone();
        badId["id"] = "not-a-uuid";
        Assert.NotEmpty(OpenApiContract.Errors("Execution", badId));

        var badDate = Example("pending").DeepClone();
        badDate["created_at"] = "2026-12-03 13:00";
        Assert.NotEmpty(OpenApiContract.Errors("Execution", badDate));

        var emptyVersion = Example("succeeded").DeepClone();
        emptyVersion["executed_version"] = "";
        Assert.NotEmpty(OpenApiContract.Errors("Execution", emptyVersion));
    }

    [Fact]
    public void The_validator_enforces_execution_accepted_and_problem()
    {
        Assert.Empty(OpenApiContract.Errors("ExecutionAccepted", JsonNode.Parse("""{"id": "4ed42947-38a3-4bd1-9682-d87f82a1888d"}""")!));
        Assert.NotEmpty(OpenApiContract.Errors("ExecutionAccepted", JsonNode.Parse("""{"id": "42"}""")!));
        Assert.NotEmpty(OpenApiContract.Errors("Problem", JsonNode.Parse("""{"type": "urn:dracarys:problem:x", "title": "x", "status": 409}""")!));

        var examples = OpenApiContract.Node("components", "responses", "CreationConflict", "content", "application/problem+json", "examples").AsObject();

        Assert.All(examples, example => Assert.Empty(OpenApiContract.Errors("Problem", example.Value!["value"]!)));
    }

    [Fact]
    public void The_fixture_bodies_follow_the_request_schemas()
    {
        Assert.Empty(OpenApiContract.Errors("ExecutionRequest", FixtureDocument.JsonObject(FixtureDocument.RequestExecution)));
        Assert.Empty(OpenApiContract.Errors("ValidationRequest", FixtureDocument.JsonObject(FixtureDocument.RequestValidation)));
        Assert.Empty(OpenApiContract.Errors("Execution", FixtureDocument.JsonObject(FixtureDocument.ExecutionOfIssue42)));
    }

    [Fact]
    public async Task Every_response_of_the_three_operations_follows_its_schema()
    {
        host.Db.WithFixtureCatalog();
        host.AddCandidate("candidate-42-01");

        // 202 ExecutionAccepted from both creations.
        var execution = await host.PostAccepted("/v1/executions", """{"automation_id": "extract-orders"}""", "contract");
        await host.PostAccepted("/v1/internal/validations", FixtureDocument.JsonBlock(FixtureDocument.RequestValidation));

        // 200 Execution.
        using (var found = await host.Get($"/v1/executions/{execution}"))
        {
            await Responses.AssertExecution(found);
        }

        // Problem for each error status of the contract.
        (string Path, string? Body, string? Key, HttpStatusCode Status, string Code)[] errors =
        [
            ("/v1/executions", "{", null, HttpStatusCode.BadRequest, "MALFORMED_REQUEST"),
            ("/v1/executions", """{"automation_id": "nope"}""", null, HttpStatusCode.NotFound, "AUTOMATION_NOT_FOUND"),
            ("/v1/executions", """{"automation_id": "extract-orders-audit"}""", null, HttpStatusCode.Conflict, "AUTOMATION_DISABLED"),
            ("/v1/executions", """{"automation_id": "extract-orders", "parameters": {"x": 1}}""", "contract", HttpStatusCode.Conflict, "IDEMPOTENCY_CONFLICT"),
            ("/v1/executions", "{}", null, HttpStatusCode.UnprocessableContent, "INVALID_DATA"),
            ("/v1/internal/validations", "[", null, HttpStatusCode.BadRequest, "MALFORMED_REQUEST"),
            ("/v1/internal/validations", """{"automation_id": "extract-orders", "issue_number": 42, "candidate_version_id": "candidate-42-99", "profile_id": "linux-dotnet8-x64"}""", null, HttpStatusCode.NotFound, "CANDIDATE_NOT_FOUND"),
            ("/v1/internal/validations", """{"automation_id": "extract-orders", "issue_number": 42, "candidate_version_id": "candidate-42-01", "profile_id": "other"}""", null, HttpStatusCode.UnprocessableContent, "PROFILE_INCOMPATIBLE"),
            ($"/v1/executions/{Guid.NewGuid()}", null, null, HttpStatusCode.NotFound, "EXECUTION_NOT_FOUND"),
            ("/v1/executions/42", null, null, HttpStatusCode.UnprocessableContent, "INVALID_DATA"),
        ];

        foreach (var (path, body, key, status, code) in errors)
        {
            using var response = body is null ? await host.Get(path) : await host.Post(path, body, key);
            await Responses.AssertProblem(response, status, code);
        }

        host.Db.Execute("DELETE FROM catalog");

        using var unavailable = await host.Post("/v1/executions", """{"automation_id": "extract-orders"}""");
        await Responses.AssertProblem(unavailable, HttpStatusCode.ServiceUnavailable, "CATALOG_UNAVAILABLE");
    }
}
