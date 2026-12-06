using System.Text.Json;
using Dracarys.Api.Data;
using Dracarys.Api.Problems;
using Dracarys.Api.Tests.Support;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Dracarys.Api.Tests;

/// <summary>F02-T08: Problem Details (RFC 9457) with a stable <c>code</c>.</summary>
public sealed class ProblemDetailsTests
{
    public static TheoryData<string> Codes => [.. ProblemKinds.All.Select(kind => kind.Code)];

    [Theory]
    [MemberData(nameof(Codes))]
    public void Each_code_has_an_urn_type_in_kebab_case_and_is_in_the_glossary(string code)
    {
        var kind = ProblemKinds.All.Single(kind => kind.Code == code);

        Assert.Matches("^[A-Z]+(_[A-Z]+)*$", code);
        Assert.Equal("urn:dracarys:problem:" + code.ToLowerInvariant().Replace('_', '-'), kind.Type);
        Assert.InRange(kind.Status, 400, 599);
        Assert.False(string.IsNullOrWhiteSpace(kind.Title));

        // A new contract name enters doc/glossario.md before it is used.
        var glossary = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Contracts", "glossary.md"));
        Assert.Contains($"`{code}`", glossary);
    }

    [Fact]
    public void The_codes_of_the_openapi_examples_keep_their_type_and_title()
    {
        var examples = OpenApiContract.Node("components", "responses", "CreationConflict", "content", "application/problem+json", "examples");

        foreach (var kind in new[] { ProblemKinds.AutomationDisabled, ProblemKinds.IdempotencyConflict })
        {
            var example = examples.AsObject().Select(entry => entry.Value!["value"]!).Single(value => (string)value["code"]! == kind.Code);

            Assert.Equal((string)example["type"]!, kind.Type);
            Assert.Equal((string)example["title"]!, kind.Title);
            Assert.Equal((long)example["status"]!, kind.Status);
        }
    }

    public static TheoryData<string, int> Exceptions => new()
    {
        { "busy", 5 },
        { "locked", 6 },
        { "readonly", 8 },
        { "ioerr", 10 },
        { "corrupt", 11 },
        { "full", 13 },
        { "cantopen", 14 },
        { "notadb", 26 },
        { "error", 1 },
    };

    [Theory]
    [MemberData(nameof(Exceptions))]
    public void A_sqlite_failure_of_the_database_state_is_persistence_unavailable(string name, int code)
    {
        Assert.Equal(ProblemKinds.PersistenceUnavailable, ProblemExceptionMiddleware.Classify(new SqliteException(name, code)));
    }

    [Theory]
    [InlineData(19)]
    [InlineData(20)]
    [InlineData(21)]
    [InlineData(25)]
    public void A_sqlite_failure_of_the_statement_is_an_internal_error(int code)
    {
        Assert.Equal(ProblemKinds.InternalError, ProblemExceptionMiddleware.Classify(new SqliteException("statement", code)));
    }

    [Fact]
    public void Other_exceptions_are_classified()
    {
        Assert.Equal(ProblemKinds.PersistenceUnavailable, ProblemExceptionMiddleware.Classify(new PersistenceUnavailableException("SQLite did not accept WAL mode.")));
        Assert.Equal(ProblemKinds.MalformedRequest, ProblemExceptionMiddleware.Classify(new BadHttpRequestException("Request body too large.", 413)));
        Assert.Equal(ProblemKinds.InternalError, ProblemExceptionMiddleware.Classify(new InvalidOperationException("bug")));
    }

    [Fact]
    public async Task An_unexpected_exception_becomes_a_500_problem_without_internal_data()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        context.RequestServices = new ServiceCollection()
            .AddLogging()
            .BuildServiceProvider();

        var middleware = new ProblemExceptionMiddleware(
            _ => throw new InvalidOperationException("secret detail at /var/lib/dracarys/drogon.db"),
            NullLogger<ProblemExceptionMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        Assert.Equal(500, context.Response.StatusCode);
        Assert.Equal("application/problem+json", context.Response.ContentType);

        context.Response.Body.Position = 0;
        using var body = await JsonDocument.ParseAsync(context.Response.Body, cancellationToken: TestContext.Current.CancellationToken);
        OpenApiContract.AssertValid("Problem", body.RootElement);
        Assert.Equal("INTERNAL_ERROR", body.RootElement.GetProperty("code").GetString());
        Assert.Equal("urn:dracarys:problem:internal-error", body.RootElement.GetProperty("type").GetString());
        Assert.DoesNotContain("secret", body.RootElement.GetRawText());
    }
}
