using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace TechSupportApi.Middleware;

public sealed class DatabaseExceptionHandler(
    ILogger<DatabaseExceptionHandler> logger, IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var postgres = exception as PostgresException
            ?? (exception as DbUpdateException)?.InnerException as PostgresException;
        var detail = postgres?.SqlState switch
        {
            PostgresErrorCodes.UniqueViolation => "A record with this unique code already exists.",
            PostgresErrorCodes.ForeignKeyViolation => "Related records prevent this operation. Shuttle history is preserved.",
            _ => null
        };
        if (detail is null)
        {
            return false;
        }
        logger.LogWarning(exception, "Database conflict for {Path}", context.Request.Path);
        context.Response.StatusCode = StatusCodes.Status409Conflict;
        await problemDetails.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new()
            {
                Status = StatusCodes.Status409Conflict, Title = "Conflict",
                Detail = detail, Instance = context.Request.Path
            }
        });
        return true;
    }
}
