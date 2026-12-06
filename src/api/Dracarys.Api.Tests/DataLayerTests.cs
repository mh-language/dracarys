using System.Diagnostics;
using System.Net;
using System.Text.Json.Nodes;
using Dracarys.Api.Configuration;
using Dracarys.Api.Data;
using Dracarys.Api.Tests.Support;
using Microsoft.Data.Sqlite;

namespace Dracarys.Api.Tests;

/// <summary>F02-T03: the data layer over Drogon's database.</summary>
public sealed class DataLayerTests : IDisposable
{
    const string Body = """{"automation_id": "extract-orders", "parameters": {"reference_date": "2026-12-03"}}""";

    readonly ApiHost host = new();

    public void Dispose() => host.Dispose();

    [Fact]
    public void Each_connection_runs_in_wal_mode_with_busy_timeout()
    {
        // A file left in rollback-journal mode: the API switches it to WAL, as Drogon does.
        using (var connection = host.Db.Open())
        using (var pragma = connection.CreateCommand())
        {
            pragma.CommandText = "PRAGMA journal_mode = DELETE;";
            Assert.Equal("delete", pragma.ExecuteScalar());
        }

        var database = new DrogonDatabase(new ApiSettings(host.DatabasePath, host.DataDirectory, TimeSpan.FromHours(24)));

        using var opened = database.Open();
        using var query = opened.CreateCommand();

        query.CommandText = "PRAGMA busy_timeout;";
        Assert.Equal((long)DrogonDatabase.BusyTimeoutMilliseconds, query.ExecuteScalar());

        // The retry of Microsoft.Data.Sqlite stops at the same bound as SQLite's busy handler.
        Assert.Equal(DrogonDatabase.BusyTimeoutSeconds, opened.DefaultTimeout);
        Assert.Equal(DrogonDatabase.BusyTimeoutSeconds, query.CommandTimeout);

        query.CommandText = "PRAGMA journal_mode;";
        Assert.Equal("wal", query.ExecuteScalar());
    }

    [Fact]
    public async Task A_request_waits_for_a_lock_held_by_drogon_and_gives_up_after_the_busy_timeout()
    {
        host.Db.WithFixtureCatalog();
        _ = host.Client;

        // Released within the busy timeout: the request waits for the lock and is accepted.
        using (var drogon = host.Db.HoldWriteLock())
        {
            var request = Task.Run(() => host.Post("/v1/executions", Body), TestContext.Current.CancellationToken);
            await Task.Delay(500, TestContext.Current.CancellationToken);
            Assert.False(request.IsCompleted, "the request should wait for the write lock");

            drogon.Release();

            using var response = await request;
            await Responses.AssertAccepted(response);
        }

        // Held beyond it: 503 after about BusyTimeoutSeconds, not after the 30 s that
        // Microsoft.Data.Sqlite would otherwise keep retrying SQLITE_BUSY.
        using (host.Db.HoldWriteLock())
        {
            var elapsed = Stopwatch.StartNew();
            using var response = await Task.Run(() => host.Post("/v1/executions", Body), TestContext.Current.CancellationToken);
            elapsed.Stop();

            await Responses.AssertProblem(response, HttpStatusCode.ServiceUnavailable, "PERSISTENCE_UNAVAILABLE");
            Assert.InRange(
                elapsed.Elapsed,
                TimeSpan.FromSeconds(DrogonDatabase.BusyTimeoutSeconds) - TimeSpan.FromMilliseconds(500),
                TimeSpan.FromSeconds(DrogonDatabase.BusyTimeoutSeconds + 3));
        }

        Assert.Equal(1L, host.Db.CountCommands());
    }

    [Fact]
    public async Task A_database_deleted_while_the_api_runs_answers_503_and_is_not_recreated()
    {
        host.Db.WithFixtureCatalog();
        var id = await host.PostAccepted("/v1/executions", Body);

        // Every request opens the file at the path: none keeps using the deleted one.
        foreach (var file in new[] { host.DatabasePath, host.DatabasePath + "-wal", host.DatabasePath + "-shm" })
        {
            File.Delete(file);
        }

        using var post = await host.Post("/v1/executions", Body);
        await Responses.AssertProblem(post, HttpStatusCode.ServiceUnavailable, "PERSISTENCE_UNAVAILABLE");

        using var get = await host.Get($"/v1/executions/{id}");
        await Responses.AssertProblem(get, HttpStatusCode.ServiceUnavailable, "PERSISTENCE_UNAVAILABLE");

        Assert.False(File.Exists(host.DatabasePath));
    }

    [Fact]
    public async Task The_api_never_creates_the_database_file()
    {
        using var missing = new ApiHost(createDatabase: false);

        using var post = await missing.Post("/v1/executions", Body);
        await Responses.AssertProblem(post, HttpStatusCode.ServiceUnavailable, "PERSISTENCE_UNAVAILABLE");

        using var get = await missing.Get($"/v1/executions/{Guid.NewGuid()}");
        await Responses.AssertProblem(get, HttpStatusCode.ServiceUnavailable, "PERSISTENCE_UNAVAILABLE");

        Assert.False(File.Exists(missing.DatabasePath));
    }

    [Fact]
    public async Task The_api_never_creates_tables()
    {
        using var empty = new ApiHost(createDatabase: false);

        using (var connection = new SqliteConnection($"Data Source={empty.DatabasePath};Mode=ReadWriteCreate;Pooling=False"))
        {
            connection.Open();
        }

        using var post = await empty.Post("/v1/executions", Body);
        await Responses.AssertProblem(post, HttpStatusCode.ServiceUnavailable, "PERSISTENCE_UNAVAILABLE");

        using var get = await empty.Get($"/v1/executions/{Guid.NewGuid()}");
        await Responses.AssertProblem(get, HttpStatusCode.ServiceUnavailable, "PERSISTENCE_UNAVAILABLE");

        Assert.Equal(0L, empty.Db.Scalar("SELECT count(*) FROM sqlite_master"));
    }

    [Fact]
    public async Task Dates_are_written_in_utc_with_seconds_and_z()
    {
        host.Db.WithFixtureCatalog();

        // 10:00:00.789 at -03:00 is 13:00:00 UTC; the fraction and the offset do not reach the database.
        host.Clock.Now = new DateTimeOffset(2026, 12, 3, 10, 0, 0, 789, TimeSpan.FromHours(-3));

        var id = await host.PostAccepted("/v1/executions", Body, "dates-01");
        var command = host.Db.Command(id);

        Assert.Equal("2026-12-03T13:00:00Z", command["created_at"]);
        Assert.Equal("2026-12-04T13:00:00Z", command["key_expires_at"]);
        Assert.Null(command["started_at"]);
        Assert.Null(command["finished_at"]);
        Assert.Null(command["reserved_until"]);
    }

    [Fact]
    public async Task The_contract_rules_that_the_schema_does_not_check_live_in_the_api()
    {
        host.Db.WithFixtureCatalog();

        // id: a UUID written by the API (version 7, ordered by time).
        var id = await host.PostAccepted("/v1/executions", Body);
        Assert.Equal(7, Guid.Parse(id).Version);

        // automation_id: at least one character.
        using var empty = await host.Post("/v1/executions", """{"automation_id": ""}""");
        await Responses.AssertProblem(empty, HttpStatusCode.UnprocessableContent, "INVALID_DATA");

        // executed_version: at least one character, so an empty one is not returned.
        host.Db.InsertExecution(new JsonObject
        {
            ["id"] = "0d5bb7b6-55a4-4d36-9f43-34a39d1ac2d2",
            ["automation_id"] = "extract-orders",
            ["origin"] = "manual",
            ["status"] = "running",
            ["created_at"] = "2026-12-03T13:00:00Z",
            ["started_at"] = "2026-12-03T13:00:01Z",
            ["attempts"] = 1,
            ["executed_version"] = "",
        });

        using var running = await host.Get("/v1/executions/0d5bb7b6-55a4-4d36-9f43-34a39d1ac2d2");
        var execution = await Responses.AssertExecution(running);
        Assert.False(execution.TryGetProperty("executed_version", out _));
    }
}
