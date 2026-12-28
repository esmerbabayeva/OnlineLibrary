using Liber.Application.Common;
using Liber.Infrastructure.Security;
using Microsoft.AspNetCore.Mvc;

namespace Liber.Api.Common;

[ApiController]
[Produces("application/json")]
public abstract class ApiController : ControllerBase
{
    protected const string Prefix = "api/v1/";

    protected Guid CurrentUserId => Guid.Parse(User.FindFirst(LiberClaims.UserId)!.Value);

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
}
