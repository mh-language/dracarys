using System.Globalization;
using Dracarys.Api.Configuration;
using Microsoft.Data.Sqlite;

namespace Dracarys.Api.Data;

/// <summary>
/// Connections to Drogon's SQLite (F02-T03), the only database that the API reads and writes.
/// The API never creates the file nor a table: the connection opens in read-write mode, and the
/// tables come from <c>src/agents/drogon/schema.sql</c>, applied by Drogon (and by the tests).
/// Each connection runs with WAL and <c>busy_timeout</c>; each request uses one short transaction.
/// </summary>
internal sealed class DrogonDatabase(ApiSettings settings)
{
    /// <summary>
    /// How long a statement waits for a lock held by Drogon or by another request, before the
    /// request answers 503. Two settings must agree: SQLite's <c>busy_timeout</c>, which waits
    /// inside each step, and the command timeout of Microsoft.Data.Sqlite, which otherwise
    /// retries <c>SQLITE_BUSY</c> until its default of 30 seconds.
    /// </summary>
    public const int BusyTimeoutSeconds = 5;

    public const int BusyTimeoutMilliseconds = BusyTimeoutSeconds * 1000;

    // No pooling: every request opens the file that is at the path now. A pooled connection
    // would keep using a file deleted or replaced under it, as if it were still there.
    readonly string connectionString = new SqliteConnectionStringBuilder
    {
        DataSource = settings.DatabasePath,
        Mode = SqliteOpenMode.ReadWrite,
        Pooling = false,
        DefaultTimeout = BusyTimeoutSeconds,
    }.ToString();

    /// <summary>An open connection in WAL mode, with <c>busy_timeout</c> set.</summary>
    /// <exception cref="SqliteException">The file is missing, is not a database or cannot be opened.</exception>
    /// <exception cref="PersistenceUnavailableException">SQLite did not accept WAL mode.</exception>
    public SqliteConnection Open()
    {
        var connection = new SqliteConnection(connectionString);

        try
        {
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = string.Create(CultureInfo.InvariantCulture, $"PRAGMA busy_timeout = {BusyTimeoutMilliseconds};");
            command.ExecuteNonQuery();

            // A no-op when the file is already in WAL mode, as Drogon leaves it.
            command.CommandText = "PRAGMA journal_mode = WAL;";

            if (!string.Equals(command.ExecuteScalar() as string, "wal", StringComparison.OrdinalIgnoreCase))
            {
                throw new PersistenceUnavailableException("SQLite did not accept WAL mode.");
            }

            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }
}

/// <summary>Drogon's database cannot be used now; the API answers 503 <c>PERSISTENCE_UNAVAILABLE</c>.</summary>
internal sealed class PersistenceUnavailableException(string message) : Exception(message);

/// <summary>
/// Dates of the <c>command</c> table: UTC, <c>yyyy-MM-ddTHH:mm:ssZ</c>, without fraction or offset.
/// The CHECK <c>command_dates</c> refuses any other form, and Drogon compares <c>reserved_until</c> as
/// text, which only works with a fixed width (decision F01-T07).
/// </summary>
internal static class UtcText
{
    public const string Format = "yyyy-MM-dd'T'HH:mm:ss'Z'";

    static readonly DateTimeOffset Latest = new(9999, 12, 31, 23, 59, 59, TimeSpan.Zero);

    public static string From(DateTimeOffset instant) =>
        instant.ToUniversalTime().ToString(Format, CultureInfo.InvariantCulture);

    /// <summary>The instant plus the span, clamped to the last date with four digits in the year.</summary>
    public static string After(DateTimeOffset instant, TimeSpan span) =>
        From(Latest - instant <= span ? Latest : instant + span);
}
