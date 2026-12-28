using Liber.Api.Common;
using Liber.Application.Statistics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Liber.Api.Controllers;

[Route(Prefix)]
[Tags("Statistika")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public sealed class StatisticsController(IStatisticsService service) : ApiController
{
    [Authorize(Policies.Management)]
    [HttpGet("manage/summary")]
    [EndpointSummary("Gözləyən işlərin sayı")]
    [ProducesResponseType<StaffSummary>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StaffSummary>> GetSummary(CancellationToken ct) => await service.GetSummaryAsync(ct);

    [Authorize(Policies.Administration)]
    [HttpGet("admin/statistics")]
    [EndpointSummary("Ümumi statistika")]
    [EndpointDescription("Ümumi saylar, son 12 ay (Bakı vaxtı ilə), kateqoriyalar və ən çox endirilən kitablar.")]
    [ProducesResponseType<LibraryStatistics>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LibraryStatistics>> Get(CancellationToken ct) => await service.GetAsync(ct);
}
