using Liber.Api.Common;
using Liber.Application.Common;
using Liber.Application.Reviews;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Liber.Api.Controllers;

[Authorize(Policies.Management)]
[Route(Prefix + "manage/reviews")]
[Tags("İdarəetmə: rəylər")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public sealed class ManageReviewsController(IReviewService service) : ApiController
{
    [HttpGet]
    [EndpointSummary("Bütün rəylər")]
    [EndpointDescription("Mətn, oxucu və kitab adı üzrə axtarış, qiymət və gizlilik filtri.")]
    [ProducesResponseType<PagedResult<ManagedReviewListItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<ManagedReviewListItem>>> Search([FromQuery] ManagedReviewListQuery query, CancellationToken ct) =>
        await service.SearchAllAsync(query, ct);

    [HttpPut("{id:guid}/hidden")]
    [EndpointSummary("Rəyi gizlət və ya göstər")]
    [EndpointDescription("Gizlədilmiş rəy kitabın reytinqində sayılmır.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetHidden(Guid id, SetHiddenRequest request, CancellationToken ct) =>
        ToResponse(await service.SetHiddenAsync(CurrentUserId, id, request.IsHidden, ct));
}
