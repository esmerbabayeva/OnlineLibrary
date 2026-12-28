using Liber.Application.Common;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;

namespace Liber.Api.Common;

public static class ProblemResults
{
    public const string ErrorCodeKey = "errorCode";

    public static ActionResult ToProblem(this Error error)
    {
        var status = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status500InternalServerError
        };
        return new ProblemActionResult(status, error.Code);
    }

    public static ActionResult Validation(IReadOnlyDictionary<string, string[]> errors) =>
        new ProblemActionResult(StatusCodes.Status400BadRequest, "validation.failed", errors);

    public static ActionResult InvalidRequest() =>
        new ProblemActionResult(StatusCodes.Status400BadRequest, "request.invalid");

    public static ActionResult RequestTooLarge() =>
        new ProblemActionResult(StatusCodes.Status413PayloadTooLarge, "file.too_large");

    /// <summary>Every error response, including framework ones, carries an error code and a trace id.</summary>
    public static void Customize(ProblemDetailsContext context)
    {
        var problem = context.ProblemDetails;
        problem.Extensions.TryAdd(ErrorCodeKey, DefaultCode(problem.Status ?? context.HttpContext.Response.StatusCode));
        problem.Extensions["traceId"] =
            context.HttpContext.Features.Get<IHttpActivityFeature>()?.Activity.TraceId.ToString()
            ?? context.HttpContext.TraceIdentifier;
    }

    private static string DefaultCode(int status) => status switch
    {
        StatusCodes.Status401Unauthorized => "auth.required",
        StatusCodes.Status403Forbidden => "auth.forbidden",
        StatusCodes.Status404NotFound => "resource.not_found",
        StatusCodes.Status413PayloadTooLarge => "file.too_large",
        StatusCodes.Status429TooManyRequests => "request.too_many",
        >= 500 => "server.error",
        _ => "request.invalid"
    };

    private sealed class ProblemActionResult(
        int status, string code, IReadOnlyDictionary<string, string[]>? errors = null) : ActionResult
    {
        public override async Task ExecuteResultAsync(ActionContext context)
        {
            var problem = new ProblemDetails { Status = status, Extensions = { [ErrorCodeKey] = code } };
            if (errors is not null) problem.Extensions["errors"] = errors;

            context.HttpContext.Response.StatusCode = status;
            await context.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>()
                .WriteAsync(new ProblemDetailsContext { HttpContext = context.HttpContext, ProblemDetails = problem });
        }
    }
}
