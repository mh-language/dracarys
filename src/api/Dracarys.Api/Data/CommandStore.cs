using Dracarys.Api.Configuration;
using Microsoft.Data.Sqlite;

namespace Dracarys.Api.Data;

/// <summary>Validation run of a candidate version: the columns that only a validation fills.</summary>
internal sealed record CandidateRun(string CandidateVersionId, string ProfileId, long IssueNumber);

/// <summary>A command to record in the <c>command</c> table.</summary>
/// <param name="Operation"><c>executions</c> or <c>validations</c>: the scope of the idempotency key.</param>
/// <param name="Origin"><c>manual</c> or <c>validation</c>.</param>
/// <param name="ParametersJson">The JSON object of the automation parameters.</param>
/// <param name="IdempotencyKey">The <c>Idempotency-Key</c> header, when sent.</param>
/// <param name="ContentHash">SHA-256, in lowercase hexadecimal, of the canonical request.</param>
/// <param name="Candidate">The candidate, profile and issue of a validation.</param>
internal sealed record NewCommand(
    string Operation,
    string Origin,
    string AutomationId,
    string ParametersJson,
    string? IdempotencyKey,
    string ContentHash,
    CandidateRun? Candidate = null);

internal enum CreateStatus
{
    Accepted,
    Replayed,
    IdempotencyConflict,
    CatalogUnavailable,
    AutomationNotFound,
    CandidateNotFound,
    ProfileIncompatible,
    AutomationDisabled,
}

/// <summary>What happened to a request: the id is set when the command exists (accepted or replayed).</summary>
internal sealed record CreateOutcome(CreateStatus Status, string? Id = null);

/// <summary>A row of <c>command</c> as the API returns it in <c>GET /v1/executions/{id}</c>.</summary>
internal sealed record ExecutionRow(
    string Id,
    string AutomationId,
    string Origin,
    string Status,
    string CreatedAt,
    string? StartedAt,
    string? FinishedAt,
    long Attempts,
    string? ExecutedVersion,
    string? ResultJson);

/// <summary>
/// Commands in Drogon's queue (F02-T04 to F02-T07). Each request runs in one short
/// <c>BEGIN IMMEDIATE</c> transaction, so requests with the same idempotency key are serialized;
/// the unique index <c>command_idempotency (operation, idempotency_key)</c> backs the rule
/// against any other writer.
/// </summary>
internal sealed class CommandStore(DrogonDatabase database, ApiSettings settings, TimeProvider clock)
{
    public const string ExecutionsOperation = "executions";
    public const string ValidationsOperation = "validations";
    public const string ManualOrigin = "manual";
    public const string ValidationOrigin = "validation";

    // SQLITE_CONSTRAINT_UNIQUE: the extended code of a unique index violation.
    const int UniqueViolation = 2067;

    /// <summary>Records the command, or tells why it was not recorded. Nothing is written unless accepted.</summary>
    public CreateOutcome Create(NewCommand command)
    {
        try
        {
            return TryCreate(command);
        }
        catch (SqliteException exception) when (exception.SqliteExtendedErrorCode == UniqueViolation && command.IdempotencyKey is not null)
        {
            // Another writer recorded the same key between the read and the insert, and the unique
            // index refused this row. Reading again returns that writer's id, or the conflict.
            return TryCreate(command);
        }
    }

    /// <summary>The command with this id, or null.</summary>
    public ExecutionRow? Find(Guid id)
    {
        using var connection = database.Open();
        using var query = connection.CreateCommand();

        // The API writes ids in lowercase; the uppercase form keeps the lookup on the primary key.
        query.CommandText = """
            SELECT id, automation_id, origin, status, created_at, started_at, finished_at,
                   attempts, executed_version, result
            FROM command
            WHERE id IN ($lower, $upper)
            """;
        query.Parameters.AddWithValue("$lower", id.ToString("D"));
        query.Parameters.AddWithValue("$upper", id.ToString("D").ToUpperInvariant());

        using var reader = query.ExecuteReader();

        if (!reader.Read())
        {
            return null;
        }

        return new ExecutionRow(
            Id: reader.GetString(0),
            AutomationId: reader.GetString(1),
            Origin: reader.GetString(2),
            Status: reader.GetString(3),
            CreatedAt: reader.GetString(4),
            StartedAt: reader.IsDBNull(5) ? null : reader.GetString(5),
            FinishedAt: reader.IsDBNull(6) ? null : reader.GetString(6),
            Attempts: reader.GetInt64(7),
            ExecutedVersion: reader.IsDBNull(8) ? null : reader.GetString(8),
            ResultJson: reader.IsDBNull(9) ? null : reader.GetString(9));
    }

    CreateOutcome TryCreate(NewCommand command)
    {
        var now = clock.GetUtcNow();
        var nowText = UtcText.From(now);

        using var connection = database.Open();
        using var transaction = connection.BeginTransaction(deferred: false);

        if (command.IdempotencyKey is { } key)
        {
            var previous = FindKey(connection, transaction, command.Operation, key);

            if (previous is not null)
            {
                // Fixed-width UTC text: the text order is the time order.
                if (string.CompareOrdinal(previous.ExpiresAt, nowText) > 0)
                {
                    return previous.ContentHash == command.ContentHash
                        ? new CreateOutcome(CreateStatus.Replayed, previous.Id)
                        : new CreateOutcome(CreateStatus.IdempotencyConflict);
                }

                // The unique index does not know the window: free the expired key before reusing it,
                // in the same transaction (decision F01-T07).
                ClearKey(connection, transaction, previous.Id);
            }
        }

        if (!CatalogLoaded(connection, transaction))
        {
            return new CreateOutcome(CreateStatus.CatalogUnavailable);
        }

        var automation = FindAutomation(connection, transaction, command.AutomationId);

        if (automation is null)
        {
            return new CreateOutcome(CreateStatus.AutomationNotFound);
        }

        if (command.Candidate is { } candidate)
        {
            if (!CandidateExists(candidate.CandidateVersionId))
            {
                return new CreateOutcome(CreateStatus.CandidateNotFound);
            }

            if (candidate.ProfileId != automation.ProfileId || !ProfileExists(connection, transaction, candidate.ProfileId))
            {
                return new CreateOutcome(CreateStatus.ProfileIncompatible);
            }
        }

        if (!automation.Enabled)
        {
            return new CreateOutcome(CreateStatus.AutomationDisabled);
        }

        var id = Guid.CreateVersion7(now).ToString("D");
        Insert(connection, transaction, id, command, nowText, now);
        transaction.Commit();

        return new CreateOutcome(CreateStatus.Accepted, id);
    }

    /// <summary>The candidate exists when <c>DRACARYS_DATA_DIR/candidates/&lt;id&gt;.tar</c> exists.</summary>
    bool CandidateExists(string candidateVersionId) =>
        File.Exists(Path.Combine(settings.DataDirectory, "candidates", candidateVersionId + ".tar"));

    void Insert(SqliteConnection connection, SqliteTransaction transaction, string id, NewCommand command, string nowText, DateTimeOffset now)
    {
        var hasKey = command.IdempotencyKey is not null;

        using var insert = Statement(connection, transaction, """
            INSERT INTO command (
                id, operation, automation_id, origin, status, parameters,
                idempotency_key, content_hash, key_expires_at, created_at, attempts,
                candidate_version_id, profile_id, issue_number)
            VALUES (
                $id, $operation, $automation_id, $origin, 'pending', $parameters,
                $idempotency_key, $content_hash, $key_expires_at, $created_at, 0,
                $candidate_version_id, $profile_id, $issue_number)
            """);
        Bind(insert, "$id", id);
        Bind(insert, "$operation", command.Operation);
        Bind(insert, "$automation_id", command.AutomationId);
        Bind(insert, "$origin", command.Origin);
        Bind(insert, "$parameters", command.ParametersJson);
        Bind(insert, "$idempotency_key", command.IdempotencyKey);
        Bind(insert, "$content_hash", hasKey ? command.ContentHash : null);
        Bind(insert, "$key_expires_at", hasKey ? UtcText.After(now, settings.IdempotencyRetention) : null);
        Bind(insert, "$created_at", nowText);
        Bind(insert, "$candidate_version_id", command.Candidate?.CandidateVersionId);
        Bind(insert, "$profile_id", command.Candidate?.ProfileId);
        Bind(insert, "$issue_number", command.Candidate?.IssueNumber);
        insert.ExecuteNonQuery();
    }

    sealed record KeyRow(string Id, string ContentHash, string ExpiresAt);

    sealed record AutomationRow(bool Enabled, string ProfileId);

    static KeyRow? FindKey(SqliteConnection connection, SqliteTransaction transaction, string operation, string key)
    {
        using var query = Statement(connection, transaction, """
            SELECT id, content_hash, key_expires_at
            FROM command
            WHERE operation = $operation AND idempotency_key = $key
            """);
        Bind(query, "$operation", operation);
        Bind(query, "$key", key);

        using var reader = query.ExecuteReader();

        return reader.Read() ? new KeyRow(reader.GetString(0), reader.GetString(1), reader.GetString(2)) : null;
    }

    static void ClearKey(SqliteConnection connection, SqliteTransaction transaction, string id)
    {
        using var update = Statement(connection, transaction, """
            UPDATE command
            SET idempotency_key = NULL, content_hash = NULL, key_expires_at = NULL
            WHERE id = $id
            """);
        Bind(update, "$id", id);
        update.ExecuteNonQuery();
    }

    static bool CatalogLoaded(SqliteConnection connection, SqliteTransaction transaction)
    {
        using var query = Statement(connection, transaction, "SELECT 1 FROM catalog WHERE id = 1");

        return query.ExecuteScalar() is not null;
    }

    static AutomationRow? FindAutomation(SqliteConnection connection, SqliteTransaction transaction, string automationId)
    {
        using var query = Statement(connection, transaction, "SELECT enabled, profile_id FROM automation WHERE id = $id");
        Bind(query, "$id", automationId);

        using var reader = query.ExecuteReader();

        return reader.Read() ? new AutomationRow(reader.GetInt64(0) == 1, reader.GetString(1)) : null;
    }

    static bool ProfileExists(SqliteConnection connection, SqliteTransaction transaction, string profileId)
    {
        using var query = Statement(connection, transaction, "SELECT 1 FROM profile WHERE id = $id");
        Bind(query, "$id", profileId);

        return query.ExecuteScalar() is not null;
    }

    static SqliteCommand Statement(SqliteConnection connection, SqliteTransaction transaction, string sql)
    {
        var statement = connection.CreateCommand();
        statement.Transaction = transaction;
        statement.CommandText = sql;

        return statement;
    }

    static void Bind(SqliteCommand statement, string name, object? value) =>
        statement.Parameters.AddWithValue(name, value ?? DBNull.Value);
}
