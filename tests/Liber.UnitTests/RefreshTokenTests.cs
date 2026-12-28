using Liber.Domain.Users;

namespace Liber.UnitTests;

public class RefreshTokenTests
{
    private static readonly DateTime Now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static RefreshToken Create() => new()
    {
        UserId = Guid.NewGuid(), TokenHash = "hash", CreatedUtc = Now, ExpiresUtc = Now.AddDays(14)
    };

    [Fact]
    public void New_token_is_active() => Assert.Equal(RefreshTokenState.Active, Create().GetState(Now));

    [Fact]
    public void Token_expires_at_its_deadline() =>
        Assert.Equal(RefreshTokenState.Expired, Create().GetState(Now.AddDays(14)));

    [Theory]
    [InlineData(0, RefreshTokenState.JustRotated)]
    [InlineData(30, RefreshTokenState.JustRotated)]
    [InlineData(31, RefreshTokenState.Reused)]
    public void Rotated_token_is_reuse_only_after_the_grace_period(int seconds, RefreshTokenState expected)
    {
        var token = Create();
        token.ReplaceWith(Create(), Now);
        Assert.Equal(expected, token.GetState(Now.AddSeconds(seconds)));
    }

    [Fact]
    public void Logged_out_token_gets_no_grace_period()
    {
        var token = Create();
        token.Revoke(Now);
        Assert.Equal(RefreshTokenState.Revoked, token.GetState(Now));
    }
}
