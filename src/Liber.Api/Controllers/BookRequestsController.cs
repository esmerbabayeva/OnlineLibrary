using Liber.Api.Common;
using Liber.Application.Common;
using Liber.Application.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Liber.Api.Controllers;

[Authorize]
[Route(Prefix)]
[Tags("Kitab sorğuları")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class BookRequestsController(IBookRequestService requests) : ApiController
{
    [HttpGet("requests")]
    [EndpointSummary("Oxucuların axtardığı kitablar")]
    [EndpointDescription("Hələ cavablanmamış sorğular, yenidən köhnəyə. Kimin istədiyi göstərilmir.")]
    [ProducesResponseType<PagedResult<BookRequestItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<BookRequestItem>>> SearchOpen([FromQuery] BookRequestListQuery query, CancellationToken ct) =>
        await requests.SearchOpenAsync(query, ct);

    [HttpGet("me/requests")]
    [EndpointSummary("Mənim sorğularım")]
    [ProducesResponseType<PagedResult<BookRequestItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<BookRequestItem>>> SearchOwn([FromQuery] BookRequestListQuery query, CancellationToken ct) =>
        await requests.SearchOwnAsync(CurrentUserId, query, ct);

    [HttpPost("me/requests")]
    [EnableRateLimiting(RateLimits.Requests)]
    [EndpointSummary("Saytda olmayan kitabı istə")]
    [EndpointDescription("Eyni kitab üçün açıq sorğu varsa, 409 qaytarılır. Bir oxucunun eyni anda ən çoxu 20 açıq sorğusu olur.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Create(CreateBookRequest request, CancellationToken ct) =>
        ToResponse(await requests.CreateAsync(CurrentUserId, request, ct));

    [HttpDelete("me/requests/{id:guid}")]
    [EndpointSummary("Açıq sorğumu geri götür")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Withdraw(Guid id, CancellationToken ct) => ToResponse(await requests.WithdrawAsync(CurrentUserId, id, ct));

    [Authorize(Policies.Management)]
    [HttpGet("manage/requests")]
    [EndpointSummary("Bütün sorğular")]
    [EndpointDescription("Açıq sorğular əvvəl, onların arasında ən çox gözləyən birinci gəlir.")]
    [ProducesResponseType<PagedResult<BookRequestItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<BookRequestItem>>> SearchAll([FromQuery] ManagedBookRequestQuery query, CancellationToken ct) =>
        await requests.SearchAllAsync(query, ct);

    [Authorize(Policies.Management)]
    [HttpPost("manage/requests/{id:guid}/fulfill")]
    [EndpointSummary("Sorğuya saytdakı kitabla cavab ver")]
    [EndpointDescription("Kitab yayımlanmış olmalıdır. İstəyənə saytda və emaillə bildiriş gedir.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Fulfill(Guid id, FulfillBookRequest request, CancellationToken ct) =>
        ToResponse(await requests.FulfillAsync(CurrentUserId, id, request, ct));

    [Authorize(Policies.Management)]
    [HttpPost("manage/requests/{id:guid}/decline")]
    [EndpointSummary("Sorğunu səbəblə rədd et")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Decline(Guid id, DeclineBookRequest request, CancellationToken ct) =>
        ToResponse(await requests.DeclineAsync(CurrentUserId, id, request, ct));
}
