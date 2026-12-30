using Liber.Application.Auth;
using Liber.Application.Emails;
using Liber.Domain.Community;
using Liber.Domain.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Liber.Application.Notifications;

public interface INotificationMailer
{
    /// <summary>Call it after the change is saved: a decision that was not stored must not be announced.</summary>
    Task SendAsync(Notification notification);
}

/// <summary>Emails the answers to what the reader sent. News about followed authors stays on the site.</summary>
public sealed class NotificationMailer(UserManager<AppUser> users, IEmailQueue emails, IOptions<ClientOptions> client) : INotificationMailer
{
    public async Task SendAsync(Notification notification)
    {
        var user = await users.FindByIdAsync(notification.UserId.ToString());
        if (user is null || user.IsBlocked) return;

        var link = client.Value.BaseUrl.TrimEnd('/') + PathOf(notification);
        // The decision is already saved, so the email leaves even if the browser has closed the request.
        await emails.EnqueueAsync(
            EmailTemplates.Answer(user.Email!, user.FullName, notification, link, user.PreferredLanguage), CancellationToken.None);
    }

    private static string PathOf(Notification notification) => notification.Type switch
    {
        NotificationType.BookRejected => $"/my-uploads/{notification.BookId}",
        NotificationType.RequestDeclined => "/requests",
        _ => $"/books/{notification.BookSlug}"
    };
}
