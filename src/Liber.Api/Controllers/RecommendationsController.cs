using Liber.Api.Common;
using Liber.Application.Recommendations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Liber.Api.Controllers;

[Authorize]
[Route(Prefix + "me")]
[Tags("Tövsiyələr")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class RecommendationsController(IRecommendationService recommendations) : ApiController
{
    [HttpGet("recommendations")]
    [EndpointSummary("Mənə uyğun kitablar")]
    [EndpointDescription(
        "Seçdiyim maraqlara, bəyəndiyim kitabların müəllif və kateqoriyalarına görə ən çoxu 6 kitab. Tanış olduğum kitablar göstərilmir. " +
        "Heç bir maraq və bəyənilən kitab yoxdursa, knowsReader false olur.")]
    [ProducesResponseType<RecommendedBooks>(StatusCodes.Status200OK)]
    public async Task<ActionResult<RecommendedBooks>> Get(CancellationToken ct) => await recommendations.GetForReaderAsync(CurrentUserId, ct);

    [HttpGet("interests")]
    [EndpointSummary("Maraqlarım")]
    [EndpointDescription("Seçdiyim kateqoriyaların id-ləri.")]
    [ProducesResponseType<IReadOnlyList<Guid>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<Guid>> GetInterests(CancellationToken ct) => await recommendations.GetInterestsAsync(CurrentUserId, ct);

    [HttpPut("interests")]
    [EndpointSummary("Maraqlarımı dəyiş")]
    [EndpointDescription("Göndərilən siyahı əvvəlkini əvəz edir. Boş siyahı maraqları silir.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SetInterests(SetInterestsRequest request, CancellationToken ct) =>
        ToResponse(await recommendations.SetInterestsAsync(CurrentUserId, request, ct));
}
