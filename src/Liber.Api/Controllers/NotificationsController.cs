using Liber.Api.Common;
using Liber.Application.Common;
using Liber.Application.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Liber.Api.Controllers;

[Authorize]
[Route(Prefix + "me/notifications")]
[Tags("Bildirişlər")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class NotificationsController(INotificationService notifications) : ApiController
{
    [HttpGet]
    [EndpointSummary("Bildirişlərim")]
    [EndpointDescription(
        "Yenidən köhnəyə. Növlər: BookApproved, BookRejected (kitabıma verilən qərar), NewBook (izlədiyim müəllifin yeni kitabı), " +
        "RequestFulfilled, RequestDeclined (kitab sorğuma cavab). Mətni sayt oxucunun dilində yazır.")]
    [ProducesResponseType<PagedResult<NotificationItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<NotificationItem>>> Search([FromQuery] NotificationListQuery query, CancellationToken ct) =>
        await notifications.SearchAsync(CurrentUserId, query, ct);

    [HttpGet("unread-count")]
    [EndpointSummary("Oxunmamış bildirişlərin sayı")]
    [ProducesResponseType<UnreadCount>(StatusCodes.Status200OK)]
    public async Task<UnreadCount> CountUnread(CancellationToken ct) => await notifications.CountUnreadAsync(CurrentUserId, ct);

    [HttpPut("{id:guid}/read")]
    [EndpointSummary("Bildirişi oxunmuş say")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken ct)
    {
        await notifications.MarkReadAsync(CurrentUserId, id, ct);
        return NoContent();
    }

    [HttpPut("read")]
    [EndpointSummary("Hamısını oxunmuş say")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkAllRead(CancellationToken ct)
    {
        await notifications.MarkReadAsync(CurrentUserId, null, ct);
        return NoContent();
    }
}
