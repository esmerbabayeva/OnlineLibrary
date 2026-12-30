using Liber.Application.Common;
using Liber.Application.Files;
using Liber.Application.Images;
using Liber.Domain.Users;
using Liber.Infrastructure.Security;
using Microsoft.AspNetCore.Mvc;

namespace Liber.Api.Common;

[ApiController]
[Produces("application/json")]
public abstract class ApiController : ControllerBase
{
    protected const string Prefix = "api/v1/";
    protected const long ImageRequestLimit = ImageStore.MaxBytes + FormOverhead;
    protected const long BookRequestLimit = PdfStore.MaxBytes + ImageStore.MaxBytes + FormOverhead;

    private const long FormOverhead = 1024 * 1024;

    protected Guid CurrentUserId => Guid.Parse(User.FindFirst(LiberClaims.UserId)!.Value);

    /// <summary>For pages that guests can open too.</summary>
    protected Guid? OptionalUserId => User.FindFirst(LiberClaims.UserId) is { } claim ? Guid.Parse(claim.Value) : null;

    protected bool IsStaff => User.IsInRole(Roles.Manager) || User.IsInRole(Roles.Admin);

    protected ActionResult<T> ToResponse<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : result.Error!.ToProblem();

    protected ActionResult ToResponse(Result result) => result.IsSuccess ? NoContent() : result.Error!.ToProblem();
}

public static class Policies
{
    public const string Management = nameof(Management);
    public const string Administration = nameof(Administration);
}

public static class RateLimits
{
    public const string Auth = "auth";
    public const string Uploads = "uploads";
    public const string Reviews = "reviews";
    public const string Reports = "reports";
    public const string Requests = "requests";
    public const string PasswordChanges = "password-changes";
}
