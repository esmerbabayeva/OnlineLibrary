using System.Net;
using Liber.Application.Emails;
using Liber.Domain.Community;

namespace Liber.UnitTests;

public class EmailTemplatesTests
{
    [Fact]
    public void User_supplied_name_is_encoded()
    {
        var email = EmailTemplates.PasswordReset("a@example.com", "<img src=x>", "http://localhost/r?a=1&b=2", "az");
        Assert.DoesNotContain("<img", email.HtmlBody);
        Assert.Contains("a=1&amp;b=2", email.HtmlBody);
    }

    [Theory]
    [InlineData("az", "Yeni şifrə təyin et")]
    [InlineData("en", "Choose a new password")]
    public void Email_uses_the_preferred_language(string language, string expected) =>
        Assert.Contains(expected, EmailTemplates.PasswordReset("a@example.com", "Leyla", "http://x", language).HtmlBody);

    [Theory]
    [InlineData("az", "Səbəb: Səhifələr <b>oxunmur</b>", "Sorğularıma bax")]
    [InlineData("en", "Reason: Səhifələr <b>oxunmur</b>", "See my requests")]
    public void Answer_tells_the_reason_in_the_preferred_language(string language, string reason, string button)
    {
        var request = new BookRequest(Guid.NewGuid(), "Əli\r\nBcc: x@example.com", null, null);
        request.Decline("Səhifələr <b>oxunmur</b>", Guid.NewGuid(), DateTime.UtcNow);
        var email = EmailTemplates.Answer(
            "a@example.com", "Leyla", Notification.RequestAnswered(request, null, DateTime.UtcNow), "http://localhost/requests", language);

        var text = WebUtility.HtmlDecode(email.HtmlBody);
        Assert.Contains(reason, text);
        Assert.Contains(button, text);
        Assert.DoesNotContain("<b>", email.HtmlBody);
        Assert.DoesNotContain('\n', email.Subject);
    }
}
