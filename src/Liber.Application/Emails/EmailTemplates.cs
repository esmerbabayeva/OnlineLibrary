using System.Net;
using Liber.Domain.Community;
using Liber.Domain.Users;

namespace Liber.Application.Emails;

public static class EmailTemplates
{
    public static EmailMessage PasswordReset(string to, string fullName, string link, string language)
    {
        var text = language == Languages.English
            ? new Text("Reset your Liber password", $"Hello, {fullName}!",
                "Use the button below to choose a new password. The link works for 1 hour.",
                "Choose a new password", "If you did not ask for this, ignore this email. Your password stays the same.")
            : new Text("Liber şifrənizi yeniləyin", $"Salam, {fullName}!",
                "Yeni şifrə təyin etmək üçün aşağıdakı düyməni sıxın. Link 1 saat işləyir.",
                "Yeni şifrə təyin et", "Bunu siz istəməmisinizsə, məktuba fikir verməyin. Şifrəniz dəyişmir.");

        return new EmailMessage(to, text.Subject, Render(text, link));
    }

    /// <summary>The decision on a book the reader shared, or the answer to their request.</summary>
    public static EmailMessage Answer(string to, string fullName, Notification notification, string link, string language)
    {
        var (title, reason) = (notification.Title, notification.Reason);
        var isEnglish = language == Languages.English;
        var (subject, body, button, footer) = (notification.Type, isEnglish) switch
        {
            (NotificationType.BookApproved, false) => ($"“{title}” artıq Liber-dədir",
                $"Paylaşdığınız “{title}” kitabı yoxlanıldı və yayımlandı. Artıq hamı onu oxuya bilər.",
                "Kitaba bax", "Kitab paylaşdığınız üçün təşəkkür edirik."),
            (NotificationType.BookApproved, true) => ($"“{title}” is now on Liber",
                $"“{title}”, the book you shared, was reviewed and published. Everyone can read it now.",
                "Open the book", "Thank you for sharing a book."),
            (NotificationType.BookRejected, false) => ($"“{title}” yayımlanmadı",
                $"Paylaşdığınız “{title}” kitabı yoxlanıldı, amma yayımlanmadı. Səbəb: {reason}",
                "Kitabı düzəlt", "Düzəliş edib kitabı yenidən göndərə bilərsiniz."),
            (NotificationType.BookRejected, true) => ($"“{title}” was not published",
                $"“{title}”, the book you shared, was reviewed but not published. Reason: {reason}",
                "Correct the book", "You can correct it and send it again."),
            (NotificationType.RequestFulfilled, false) => ($"İstədiyiniz kitab Liber-dədir: “{title}”",
                $"“{title}” kitabını istəmişdiniz. Artıq saytda oxuya bilərsiniz.",
                "Kitaba bax", "Bu məktub kitab sorğunuza cavabdır."),
            (NotificationType.RequestFulfilled, true) => ($"The book you asked for is on Liber: “{title}”",
                $"You asked for “{title}”. You can read it on the site now.",
                "Open the book", "This email answers your book request."),
            (NotificationType.RequestDeclined, false) => ($"“{title}” sorğunuza cavab",
                $"“{title}” kitabını saytda yerləşdirə bilmədik. Səbəb: {reason}",
                "Sorğularıma bax", "Bu məktub kitab sorğunuza cavabdır."),
            (NotificationType.RequestDeclined, true) => ($"About your request for “{title}”",
                $"We could not add “{title}” to the site. Reason: {reason}",
                "See my requests", "This email answers your book request."),
            _ => throw new ArgumentOutOfRangeException(nameof(notification), notification.Type, "This notification is not sent by email.")
        };
        // A title from the outside must not break the header of the email.
        return new EmailMessage(to, subject.ReplaceLineEndings(" "), Render(new Text(subject, isEnglish ? $"Hello, {fullName}!" : $"Salam, {fullName}!", body, button, footer), link));
    }

    private static string Render(Text text, string link) => $"""
        <!doctype html>
        <html><head><meta charset="utf-8"></head>
        <body style="margin:0;padding:32px;background:#fff7fb;color:#3b2a4a;font-family:Georgia,serif">
          <div style="max-width:520px;margin:auto;background:#ffffff;padding:32px;border-left:6px solid #c4a1f7">
            <h1 style="font-size:22px;margin:0 0 16px">{Encode(text.Greeting)}</h1>
            <p style="font-size:16px;line-height:1.6">{Encode(text.Body)}</p>
            <p style="margin:28px 0">
              <a href="{Encode(link)}" style="background:#c4a1f7;color:#3b2a4a;padding:12px 20px;text-decoration:none">{Encode(text.Button)}</a>
            </p>
            <p style="font-size:14px;color:#6b5a7d">{Encode(text.Footer)}</p>
          </div>
        </body></html>
        """;

    private static string Encode(string value) => WebUtility.HtmlEncode(value);

    private sealed record Text(string Subject, string Greeting, string Body, string Button, string Footer);
}
