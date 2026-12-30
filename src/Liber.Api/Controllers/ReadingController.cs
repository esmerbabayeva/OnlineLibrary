using Liber.Api.Common;
using Liber.Application.Common;
using Liber.Application.Reading;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Liber.Api.Controllers;

[Authorize]
[Route(Prefix + "me")]
[Tags("Oxuma")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class ReadingController(IReadingService reading) : ApiController
{
    [HttpGet("reading")]
    [EndpointSummary("Oxu siyahılarım")]
    [EndpointDescription("shelf: WantToRead, Reading, Finished. Oxunanlar son oxunma vaxtına, qalanları siyahıya düşdüyü vaxta görə sıralanır.")]
    [ProducesResponseType<PagedResult<ReadingListItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<ReadingListItem>>> Search([FromQuery] ReadingListQuery query, CancellationToken ct) =>
        await reading.SearchAsync(CurrentUserId, query, ct);

    [HttpPut("books/{bookId:guid}/shelf")]
    [EndpointSummary("Kitabı siyahıya qoy")]
    [EndpointDescription("Kitab eyni anda bir siyahıda olur: WantToRead, Reading və ya Finished.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetShelf(Guid bookId, SetShelfRequest request, CancellationToken ct) =>
        ToResponse(await reading.SetShelfAsync(CurrentUserId, bookId, request.Shelf!.Value, ct));

    [HttpDelete("books/{bookId:guid}/shelf")]
    [EndpointSummary("Kitabı siyahıdan çıxar")]
    [EndpointDescription("Qalınan səhifə yadda qalır.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveFromShelf(Guid bookId, CancellationToken ct) =>
        ToResponse(await reading.RemoveFromShelfAsync(CurrentUserId, bookId, ct));

    [HttpPut("books/{bookId:guid}/progress")]
    [EndpointSummary("Qaldığım səhifəni yadda saxla")]
    [EndpointDescription("Kitab bitmiş sayılmırsa, \"Oxuyuram\" siyahısına keçir.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SavePage(Guid bookId, SavePageRequest request, CancellationToken ct) =>
        ToResponse(await reading.SavePageAsync(CurrentUserId, bookId, request.Page, ct));

    [HttpGet("reading/statistics")]
    [EndpointSummary("Oxu statistikam")]
    [EndpointDescription("İl göstərilməsə, cari il. Aylar Bakı vaxtı ilə hesablanır.")]
    [ProducesResponseType<ReadingStatistics>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ReadingStatistics>> Statistics([FromQuery] ReadingYearQuery query, CancellationToken ct) =>
        await reading.GetStatisticsAsync(CurrentUserId, query.Year, ct);

    [HttpPut("reading/goal")]
    [EndpointSummary("Bu ilin oxu hədəfini qoy")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SetGoal(SetGoalRequest request, CancellationToken ct) =>
        ToResponse(await reading.SetGoalAsync(CurrentUserId, request.TargetBooks, ct));

    [HttpDelete("reading/goal")]
    [EndpointSummary("Bu ilin oxu hədəfini sil")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveGoal(CancellationToken ct) => ToResponse(await reading.RemoveGoalAsync(CurrentUserId, ct));
}
