using Liber.Api.Common;
using Liber.Application.Common;
using Liber.Application.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Liber.Api.Controllers;

[Route(Prefix)]
[Tags("Şikayətlər")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class ReportsController(IReportService service) : ApiController
{
    [Authorize]
    [HttpPost("books/{id:guid}/reports")]
    [EnableRateLimiting(RateLimits.Reports)]
    [EndpointSummary("Kitab haqqında şikayət göndər")]
    [EndpointDescription("Növlər: Copyright (müəllif hüququ), WrongInfo (səhv məlumat), BrokenFile (açılmayan fayl). Eyni növdə açıq şikayət varsa, 409 qaytarılır.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Create(Guid id, CreateReportRequest request, CancellationToken ct) =>
        ToResponse(await service.CreateAsync(CurrentUserId, id, request, ct));

    [Authorize(Policies.Management)]
    [HttpGet("manage/reports")]
    [EndpointSummary("Bütün şikayətlər")]
    [EndpointDescription("Açıq şikayətlər əvvəl, onların arasında ən çox gözləyən birinci gəlir.")]
    [ProducesResponseType<PagedResult<ReportListItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<ReportListItem>>> Search([FromQuery] ReportListQuery query, CancellationToken ct) =>
        await service.SearchAsync(query, ct);

    [Authorize(Policies.Management)]
    [HttpPost("manage/reports/{id:guid}/close")]
    [EndpointSummary("Şikayəti bağla")]
    [EndpointDescription("outcome: Resolved (həll edildi) və ya Dismissed (əsassızdır). Kitabı gizlətmək üçün: POST /manage/books/{id}/hide")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Close(Guid id, CloseReportRequest request, CancellationToken ct) =>
        ToResponse(await service.CloseAsync(CurrentUserId, id, request, ct));
}
