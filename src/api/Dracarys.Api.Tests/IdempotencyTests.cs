using System.Net;
using Dracarys.Api.Configuration;
using Dracarys.Api.Tests.Support;

namespace Dracarys.Api.Tests;

/// <summary>F02-T05: idempotency by operation and content; F02-CA02, F02-CA03, F02-CA11.</summary>
public sealed class IdempotencyTests : IDisposable
{
    const string Executions = "/v1/executions";
    const string Validations = "/v1/internal/validations";
    const string Body = """{"automation_id": "extract-orders", "parameters": {"reference_date": "2026-12-03"}}""";
    const string OtherDate = """{"automation_id": "extract-orders", "parameters": {"reference_date": "2026-12-02"}}""";

    readonly ApiHost host = new();

    public IdempotencyTests() => host.Db.WithFixtureCatalog();

    public void Dispose() => host.Dispose();

    [Fact]
    public async Task Ca02_the_same_key_and_body_within_the_window_return_the_same_id_and_one_command()
    {
        var first = await host.PostAccepted(Executions, Body, "fixture-ex01-01");
        var second = await host.PostAccepted(Executions, Body, "fixture-ex01-01");

        Assert.Equal(first, second);
        Assert.Equal(1L, host.Db.CountCommands());
    }

    [Fact]
    public async Task The_content_is_compared_after_json_canonicalization()
    {
        var first = await host.PostAccepted(Executions, """{"automation_id":"extract-orders","parameters":{"limit":10,"reference_date":"2026-12-03"}}""", "canonical");

        // Other property order, spacing, escapes and number notation: the same content.
        var second = await host.PostAccepted(Executions, """
            {
              "parameters": { "reference_date": "2026\u002d12-03", "limit": 1.0e1 },
              "automation_id": "extract-orders"
            }
            """, "canonical");

        Assert.Equal(first, second);
        Assert.Equal(1L, host.Db.CountCommands());
    }

    [Fact]
    public async Task Missing_parameters_and_empty_parameters_are_the_same_content()
    {
        var first = await host.PostAccepted(Executions, """{"automation_id": "extract-orders"}""", "default-parameters");
        var second = await host.PostAccepted(Executions, """{"automation_id": "extract-orders", "parameters": {}}""", "default-parameters");

        Assert.Equal(first, second);
    }

    [Fact]
    public async Task Ca03_the_same_key_with_another_body_answers_409_idempotency_conflict()
    {
        await host.PostAccepted(Executions, Body, "fixture-ex01-01");

        using var response = await host.Post(Executions, OtherDate, "fixture-ex01-01");

        await Responses.AssertProblem(response, HttpStatusCode.Conflict, "IDEMPOTENCY_CONFLICT");
        Assert.Equal(1L, host.Db.CountCommands());
    }

    [Fact]
    public async Task The_key_is_scoped_to_the_operation()
    {
        host.AddCandidate("candidate-42-01");

        var execution = await host.PostAccepted(Executions, Body, "shared-key");
        var validation = await host.PostAccepted(Validations, """
            {"automation_id": "extract-orders", "issue_number": 42, "candidate_version_id": "candidate-42-01", "profile_id": "linux-dotnet8-x64"}
            """, "shared-key");

        Assert.NotEqual(execution, validation);
        Assert.Equal(2L, host.Db.CountCommands());
    }

    [Fact]
    public async Task The_window_is_24h_by_default_and_the_key_holds_until_its_last_second()
    {
        var first = await host.PostAccepted(Executions, Body, "window");

        host.Clock.Advance(TimeSpan.FromHours(24) - TimeSpan.FromSeconds(1));
        Assert.Equal(first, await host.PostAccepted(Executions, Body, "window"));

        using var conflict = await host.Post(Executions, OtherDate, "window");
        await Responses.AssertProblem(conflict, HttpStatusCode.Conflict, "IDEMPOTENCY_CONFLICT");
    }

    [Fact]
    public async Task After_the_window_the_expired_key_is_freed_and_reused_in_the_same_transaction()
    {
        var first = await host.PostAccepted(Executions, Body, "window");

        host.Clock.Advance(TimeSpan.FromHours(24));
        var second = await host.PostAccepted(Executions, OtherDate, "window");

        Assert.NotEqual(first, second);
        Assert.Equal(2L, host.Db.CountCommands());

        var old = host.Db.Command(first);
        Assert.Null(old["idempotency_key"]);
        Assert.Null(old["content_hash"]);
        Assert.Null(old["key_expires_at"]);
        Assert.Equal("pending", old["status"]);

        var renewed = host.Db.Command(second);
        Assert.Equal("window", renewed["idempotency_key"]);
        Assert.Equal("2026-12-05T13:00:00Z", renewed["key_expires_at"]);

        // The new command now owns the key.
        Assert.Equal(second, await host.PostAccepted(Executions, OtherDate, "window"));
    }

    [Fact]
    public async Task The_retention_comes_from_DRACARYS_API_IDEMPOTENCY_RETENTION()
    {
        using var shortWindow = new ApiHost(settings: new Dictionary<string, string> { [ApiConfiguration.IdempotencyRetentionVariable] = "10m" });
        shortWindow.Db.WithFixtureCatalog();

        var first = await shortWindow.PostAccepted(Executions, Body, "short");
        Assert.Equal("2026-12-03T13:10:00Z", shortWindow.Db.Command(first)["key_expires_at"]);

        shortWindow.Clock.Advance(TimeSpan.FromMinutes(10));
        Assert.NotEqual(first, await shortWindow.PostAccepted(Executions, Body, "short"));
    }

    [Fact]
    public async Task A_replay_returns_the_original_id_even_after_the_automation_is_disabled()
    {
        var first = await host.PostAccepted(Executions, Body, "replay");

        host.Db.SetAutomationEnabled("extract-orders", enabled: false);

        Assert.Equal(first, await host.PostAccepted(Executions, Body, "replay"));
    }

    [Fact]
    public async Task A_refused_request_does_not_take_the_key()
    {
        using var disabled = await host.Post(Executions, """{"automation_id": "extract-orders-audit"}""", "refused");
        await Responses.AssertProblem(disabled, HttpStatusCode.Conflict, "AUTOMATION_DISABLED");

        await host.PostAccepted(Executions, Body, "refused");
        Assert.Equal(1L, host.Db.CountCommands());
    }

    [Fact]
    public async Task Ca11_twenty_simultaneous_requests_with_the_same_key_and_body_record_one_command()
    {
        _ = host.Client;

        // Drogon holds the write lock while the 20 requests arrive, so they are all inside the
        // API at the same time when it is released: without the serialization of BEGIN IMMEDIATE
        // and the re-read after the unique index, some of them would fail. A dedicated thread
        // releases the lock, so the release does not wait for the thread pool that the blocked
        // requests occupy.
        var drogon = host.Db.HoldWriteLock();
        var requests = new Task<HttpResponseMessage>[20];
        var completedBeforeRelease = -1;

        for (var i = 0; i < requests.Length; i++)
        {
            requests[i] = Task.Run(() => host.Post(Executions, Body, "fixture-ex01-01"), TestContext.Current.CancellationToken);
        }

        var release = new Thread(() =>
        {
            Thread.Sleep(TimeSpan.FromSeconds(1));
            completedBeforeRelease = requests.Count(request => request.IsCompleted);
            drogon.Dispose();
        });
        release.Start();

        var responses = await Task.WhenAll(requests);
        release.Join();

        Assert.Equal(0, completedBeforeRelease);

        var ids = new List<string>();

        foreach (var response in responses)
        {
            using (response)
            {
                ids.Add(await Responses.AssertAccepted(response));
            }
        }

        Assert.Single(ids.Distinct());
        Assert.Equal(1L, host.Db.CountCommands());
    }
}
