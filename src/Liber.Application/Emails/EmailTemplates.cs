using System.Net;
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

    private static string Render(Text text, string link) => $"""
        <!doctype html>
        <html><head><meta charset="utf-8"></head>
        <body style="margin:0;padding:32px;background:#f6f1e4;color:#1f2a30;font-family:Georgia,serif">
          <div style="max-width:520px;margin:auto;background:#fffdf7;padding:32px;border-left:6px solid #9b2c3a">
            <h1 style="font-size:22px;margin:0 0 16px">{Encode(text.Greeting)}</h1>
            <p style="font-size:16px;line-height:1.6">{Encode(text.Body)}</p>
            <p style="margin:28px 0">
              <a href="{Encode(link)}" style="background:#9b2c3a;color:#fff;padding:12px 20px;text-decoration:none">{Encode(text.Button)}</a>
            </p>
            <p style="font-size:14px;color:#5b6468">{Encode(text.Footer)}</p>
          </div>
        </body></html>
        """;

    private static string Encode(string value) => WebUtility.HtmlEncode(value);

    private sealed record Text(string Subject, string Greeting, string Body, string Button, string Footer);
}
