using System.ComponentModel.DataAnnotations;
using Liber.Api.Common;
using Liber.Application.Books;
using Liber.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Liber.Api.Controllers;

[Authorize(Policies.Management)]
[Route(Prefix + "manage/books")]
[Tags("İdarəetmə: kitablar")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public sealed class ManageBooksController(IBookManagementService service) : ApiController
{
    [HttpGet]
    [EndpointSummary("Bütün kitablar")]
    [EndpointDescription("Gözləyən, rədd edilmiş və gizlədilmiş kitablar da daxildir.")]
    [ProducesResponseType<PagedResult<ManagedBookListItem>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ManagedBookListItem>>> Search([FromQuery] ManagedBookListQuery query, CancellationToken ct) =>
        await service.SearchAsync(query, ct);

    [HttpGet("{id:guid}")]
    [EndpointSummary("Redaktə üçün kitab")]
    [ProducesResponseType<ManagedBook>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ManagedBook>> Get(Guid id, CancellationToken ct) => ToResponse(await service.GetAsync(id, ct));

    [HttpPut("{id:guid}")]
    [EndpointSummary("Kitab məlumatını dəyiş")]
    [EndpointDescription("rowVersion oxunan dəyərlə eyni olmalıdır. Kitabı arada başqası dəyişibsə, 409 qaytarılır.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(Guid id, UpdateBookRequest request, CancellationToken ct) =>
        ToResponse(await service.UpdateAsync(CurrentUserId, id, request, ct));

    [HttpPut("{id:guid}/cover")]
    [MaxRequestSize(ImageRequestLimit)]
    [EndpointSummary("Üz qabığını dəyiş")]
    [EndpointDescription("JPG, PNG və ya WebP, maksimum 5 MB.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetCover(Guid id, [Required] IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        return ToResponse(await service.SetCoverAsync(id, stream, file.Length, ct));
    }

    [HttpPost("{id:guid}/approve")]
    [EndpointSummary("Kitabı təsdiqlə")]
    [EndpointDescription("Yalnız gözləyən kitab üçün. rowVersion baxılan kitabdan götürülür: yükləyən arada nəyisə dəyişibsə, 409 qaytarılır. Kitabın yeni müəllifləri də görünən olur.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Approve(Guid id, ApproveBookRequest request, CancellationToken ct) =>
        ToResponse(await service.ApproveAsync(CurrentUserId, id, request, ct));

    [HttpPost("{id:guid}/reject")]
    [EndpointSummary("Kitabı rədd et")]
    [EndpointDescription("Səbəb məcburidir və kitabı yükləyənə göstərilir.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Reject(Guid id, RejectBookRequest request, CancellationToken ct) =>
        ToResponse(await service.RejectAsync(CurrentUserId, id, request, ct));

    [HttpPost("{id:guid}/hide")]
    [EndpointSummary("Kitabı gizlət")]
    [EndpointDescription("Yalnız təsdiqlənmiş kitab üçün. Səbəb məcburidir və kitabı yükləyənə göstərilir.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Hide(Guid id, HideBookRequest request, CancellationToken ct) =>
        ToResponse(await service.HideAsync(CurrentUserId, id, request, ct));

    [HttpPost("{id:guid}/unhide")]
    [EndpointSummary("Gizlədilmiş kitabı yenidən göstər")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Unhide(Guid id, CancellationToken ct) =>
        ToResponse(await service.UnhideAsync(CurrentUserId, id, ct));

    [HttpDelete("{id:guid}")]
    [EndpointSummary("Kitabı sil")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        ToResponse(await service.DeleteAsync(CurrentUserId, id, ct));
}
