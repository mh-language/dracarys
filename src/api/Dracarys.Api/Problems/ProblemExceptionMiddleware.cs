using Dracarys.Api.Data;
using Microsoft.Data.Sqlite;

namespace Dracarys.Api.Problems;

/// <summary>
/// Turns an exception into a Problem (F02-T08). A failure of Drogon's SQLite (file missing or
/// unreadable, lock beyond the busy timeout, I/O, full disk, schema not applied) is
/// 503 <c>PERSISTENCE_UNAVAILABLE</c>; an unreadable body is 400; anything else is 500. The log
/// keeps the exception; the response keeps only the code.
/// </summary>
internal sealed class ProblemExceptionMiddleware(RequestDelegate next, ILogger<ProblemExceptionMiddleware> logger)
{
    // Result codes that point to a bug in the statement, not to the state of the database.
    const int Constraint = 19;
    const int Mismatch = 20;
    const int Misuse = 21;
    const int Range = 25;

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception) when (!context.Response.HasStarted && !context.RequestAborted.IsCancellationRequested)
        {
            var kind = Classify(exception);

            if (kind == ProblemKinds.MalformedRequest)
            {
                logger.LogInformation(exception, "Request body could not be read");
            }
            else
            {
                logger.LogError(exception, "Request failed with {Code}", kind.Code);
            }

            context.Response.Clear();
            await Problem.Of(kind).ExecuteAsync(context);
        }
    }

    public static ProblemKind Classify(Exception exception) => exception switch
    {
        SqliteException sqlite when sqlite.SqliteErrorCode is Constraint or Mismatch or Misuse or Range => ProblemKinds.InternalError,
        SqliteException or PersistenceUnavailableException => ProblemKinds.PersistenceUnavailable,
        BadHttpRequestException => ProblemKinds.MalformedRequest,
        _ => ProblemKinds.InternalError,
    };
}
