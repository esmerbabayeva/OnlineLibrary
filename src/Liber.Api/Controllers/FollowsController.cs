using Liber.Api.Common;
using Liber.Application.Authors;
using Liber.Application.Common;
using Liber.Application.Follows;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Liber.Api.Controllers;

[Authorize]
[Route(Prefix + "me/authors")]
[Tags("Müəllifi izləmə")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class FollowsController(IFollowService follows) : ApiController
{
    [HttpGet]
    [EndpointSummary("İzlədiyim müəlliflər")]
    [ProducesResponseType<PagedResult<AuthorListItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<AuthorListItem>>> Search([FromQuery] AuthorListQuery query, CancellationToken ct) =>
        await follows.SearchAsync(CurrentUserId, query, ct);

    [HttpGet("{authorId:guid}/follow")]
    [EndpointSummary("Müəllifi izləyirəmmi")]
    [ProducesResponseType<FollowState>(StatusCodes.Status200OK)]
    public async Task<FollowState> Get(Guid authorId, CancellationToken ct) => await follows.GetAsync(CurrentUserId, authorId, ct);

    [HttpPut("{authorId:guid}/follow")]
    [EndpointSummary("Müəllifi izlə")]
    [EndpointDescription("Müəllifin yeni kitabı təsdiqlənəndə bildiriş gəlir. Təkrar göndərmək heç nəyi dəyişmir.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Follow(Guid authorId, CancellationToken ct) =>
        ToResponse(await follows.FollowAsync(CurrentUserId, authorId, ct));

    [HttpDelete("{authorId:guid}/follow")]
    [EndpointSummary("İzləməni dayandır")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Unfollow(Guid authorId, CancellationToken ct) =>
        ToResponse(await follows.UnfollowAsync(CurrentUserId, authorId, ct));
}
