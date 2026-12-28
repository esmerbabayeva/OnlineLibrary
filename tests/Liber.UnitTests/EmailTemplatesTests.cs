using Liber.Application.Emails;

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
}
