using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Liber.Api.Common;

public sealed class GlobalExceptionHandler(IProblemDetailsService problems, ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, code) = Classify(exception);
        if (status >= 500) logger.LogError(exception, "Unhandled exception");

        var problem = new ProblemDetails { Status = status };
        if (code is not null) problem.Extensions[ProblemResults.ErrorCodeKey] = code;

        context.Response.StatusCode = status;
        return await problems.TryWriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = problem });
    }

    // Services check these rules first; the database still decides when two requests arrive together.
    private static (int Status, string? Code) Classify(Exception exception) => exception switch
    {
        BadHttpRequestException bad => (bad.StatusCode, null),
        DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "entity.changed"),
        DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 } } =>
            (StatusCodes.Status409Conflict, "entity.duplicate"),
        _ => (StatusCodes.Status500InternalServerError, null)
    };
}
