using Liber.Api.Common;
using Liber.Application.Common;
using Liber.Application.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Liber.Api.Controllers;

[Authorize(Policies.Administration)]
[Route(Prefix + "admin/users")]
[Tags("Admin: istifadəçilər")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public sealed class AdminUsersController(IUserAdminService service) : ApiController
{
    [HttpGet]
    [EndpointSummary("İstifadəçi siyahısı")]
    [EndpointDescription("Ad və email üzrə axtarış, rol və blok filtri, sıralama və səhifələmə.")]
    [ProducesResponseType<PagedResult<UserListItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<UserListItem>>> Search([FromQuery] UserListQuery query, CancellationToken ct) =>
        await service.SearchAsync(query, ct);

    [HttpPut("{id:guid}/role")]
    [EndpointSummary("Rol təyin et")]
    [EndpointDescription("Admin öz rolunu dəyişə bilməz. İstifadəçinin açıq sessiyaları bağlanır.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ChangeRole(Guid id, ChangeRoleRequest request, CancellationToken ct) =>
        ToResponse(await service.ChangeRoleAsync(CurrentUserId, id, request.Role, ct));

    [HttpPut("{id:guid}/blocked")]
    [EndpointSummary("Blokla və ya blokdan çıxar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SetBlocked(Guid id, SetBlockedRequest request, CancellationToken ct) =>
        ToResponse(await service.SetBlockedAsync(CurrentUserId, id, request.IsBlocked, ct));
}
