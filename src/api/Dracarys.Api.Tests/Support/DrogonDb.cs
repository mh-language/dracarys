using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;

namespace Dracarys.Api.Tests.Support;

/// <summary>
/// Drogon's database in a test: created from <c>src/agents/drogon/schema.sql</c> (copied as
/// content of this project), the single source of the tables. The test plays Drogon: it loads
/// the catalog and writes the state of the commands.
/// </summary>
public sealed class DrogonDb(string path)
{
    public const string Profile = "linux-dotnet8-x64";
    public const string Automation = "extract-orders";
    public const string DisabledAutomation = "extract-orders-audit";

    public static string SchemaPath => Path.Combine(AppContext.BaseDirectory, "Contracts", "drogon-schema.sql");

    public string FilePath { get; } = path;

    /// <summary>A new database with the schema applied, in WAL mode, as Drogon leaves it.</summary>
    public static DrogonDb Create(string path)
    {
        using (var connection = new SqliteConnection($"Data Source={path};Mode=ReadWriteCreate;Pooling=False"))
        {
            connection.Open();
            Execute(connection, File.ReadAllText(SchemaPath));
            Execute(connection, "PRAGMA journal_mode = WAL;");
        }

        return new DrogonDb(path);
    }

    /// <summary>The catalog of the fixtures: extract-orders enabled, extract-orders-audit disabled.</summary>
    public DrogonDb WithFixtureCatalog()
    {
        LoadCatalog();
        AddProfile(Profile);
        AddAutomation(Automation, Profile, enabled: true);
        AddAutomation(DisabledAutomation, Profile, enabled: false);

        return this;
    }

    public void LoadCatalog(string commit = "A") =>
        Execute("INSERT INTO catalog (id, commit_sha, loaded_at) VALUES (1, $commit, '2026-12-03T12:00:00Z')", ("$commit", commit));

    public void AddProfile(string id, bool enabled = true) => Execute("""
        INSERT INTO profile (id, os, architecture, runtime, definition, enabled)
        VALUES ($id, 'linux', 'x64', 'net8.0', json_object('id', $id), $enabled)
        """, ("$id", id), ("$enabled", enabled ? 1 : 0));

    public void AddAutomation(string id, string profileId, bool enabled) => Execute("""
        INSERT INTO automation (id, profile_id, kind, path, manifest, enabled, source_version)
        VALUES ($id, $profile, 'console', 'automations/' || $id, json_object('id', $id, 'profile', $profile), $enabled, 'A')
        """, ("$id", id), ("$profile", profileId), ("$enabled", enabled ? 1 : 0));

    public void SetAutomationEnabled(string id, bool enabled) =>
        Execute("UPDATE automation SET enabled = $enabled WHERE id = $id", ("$id", id), ("$enabled", enabled ? 1 : 0));

    /// <summary>
    /// Writes a command in the state that an Execution of the OpenAPI describes, as Drogon would.
    /// </summary>
    public void InsertExecution(JsonObject execution)
    {
        var origin = (string)execution["origin"]!;
        var status = (string)execution["status"]!;
        var automationId = (string)execution["automation_id"]!;

        Execute("""
            INSERT INTO command (
                id, operation, automation_id, origin, status, parameters, created_at, started_at,
                finished_at, attempts, reserved_until, executed_version, candidate_version_id,
                profile_id, issue_number, result, schedule_key)
            VALUES (
                $id, $operation, $automation_id, $origin, $status, '{}', $created_at, $started_at,
                $finished_at, $attempts, $reserved_until, $executed_version, $candidate,
                $profile, $issue, $result, $schedule_key)
            """,
            ("$id", (string)execution["id"]!),
            ("$operation", origin == "validation" ? "validations" : "executions"),
            ("$automation_id", automationId),
            ("$origin", origin),
            ("$status", status),
            ("$created_at", (string)execution["created_at"]!),
            ("$started_at", (string?)execution["started_at"]),
            ("$finished_at", (string?)execution["finished_at"]),
            ("$attempts", long.Parse(execution["attempts"]!.ToJsonString(), System.Globalization.CultureInfo.InvariantCulture)),
            ("$reserved_until", status == "running" ? "2026-12-03T14:05:00Z" : null),
            ("$executed_version", (string?)execution["executed_version"]),
            ("$candidate", origin == "validation" ? (string?)execution["executed_version"] ?? "candidate-42-01" : null),
            ("$profile", origin == "validation" ? Profile : null),
            ("$issue", origin == "validation" ? 42 : null),
            ("$result", execution["result"]?.ToJsonString()),
            ("$schedule_key", origin == "scheduled" ? automationId + "@2026-12-03T10:00" : null));
    }

    public long CountCommands() => (long)Scalar("SELECT count(*) FROM command")!;

    /// <summary>Every column of a command, by name.</summary>
    public Dictionary<string, object?> Command(string id)
    {
        using var connection = Open();
        using var query = connection.CreateCommand();
        query.CommandText = "SELECT * FROM command WHERE id = $id";
        query.Parameters.AddWithValue("$id", id);

        using var reader = query.ExecuteReader();
        Assert.True(reader.Read(), $"command {id} not found");

        var row = new Dictionary<string, object?>();

        for (var i = 0; i < reader.FieldCount; i++)
        {
            row[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
        }

        return row;
    }

    public object? Scalar(string sql, params (string Name, object? Value)[] parameters)
    {
        using var connection = Open();
        using var query = connection.CreateCommand();
        query.CommandText = sql;
        Bind(query, parameters);

        return query.ExecuteScalar();
    }

    public void Execute(string sql, params (string Name, object? Value)[] parameters)
    {
        using var connection = Open();
        using var statement = connection.CreateCommand();
        statement.CommandText = sql;
        Bind(statement, parameters);
        statement.ExecuteNonQuery();
    }

    /// <summary>Drogon holding the write lock (<c>BEGIN IMMEDIATE</c>) on its own connection.</summary>
    public WriteLock HoldWriteLock() => new(Open());

    /// <summary>A connection outside the pool, so that the file is released when it closes.</summary>
    public SqliteConnection Open()
    {
        var connection = new SqliteConnection($"Data Source={FilePath};Mode=ReadWrite;Pooling=False");
        connection.Open();

        return connection;
    }

    static void Execute(SqliteConnection connection, string sql)
    {
        using var statement = connection.CreateCommand();
        statement.CommandText = sql;
        statement.ExecuteNonQuery();
    }

    static void Bind(SqliteCommand statement, (string Name, object? Value)[] parameters)
    {
        foreach (var (name, value) in parameters)
        {
            statement.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }
    }
}

/// <summary>
/// A write lock held as Drogon holds it during a cycle: <c>BEGIN IMMEDIATE</c> until
/// <see cref="Release"/> (or the end of the scope) commits.
/// </summary>
public sealed class WriteLock : IDisposable
{
    readonly SqliteConnection connection;
    bool released;

    internal WriteLock(SqliteConnection connection)
    {
        this.connection = connection;
        Run("BEGIN IMMEDIATE;");
    }

    public void Release()
    {
        if (!released)
        {
            released = true;
            Run("COMMIT;");
        }
    }

    public void Dispose()
    {
        Release();
        connection.Dispose();
    }

    void Run(string sql)
    {
        using var statement = connection.CreateCommand();
        statement.CommandText = sql;
        statement.ExecuteNonQuery();
    }
}
