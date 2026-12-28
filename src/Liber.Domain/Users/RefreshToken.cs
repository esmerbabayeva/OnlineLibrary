namespace Liber.Domain.Users;

public sealed class RefreshToken
{
    // Two tabs may present the same cookie at once; a just-rotated token is not treated as theft.
    private static readonly TimeSpan RotationGrace = TimeSpan.FromSeconds(30);

    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required Guid UserId { get; init; }
    public required string TokenHash { get; init; }
    public required DateTime CreatedUtc { get; init; }
    public required DateTime ExpiresUtc { get; init; }
    public DateTime? RevokedUtc { get; private set; }
    public Guid? ReplacedByTokenId { get; private set; }

    public RefreshTokenState GetState(DateTime utcNow)
    {
        if (utcNow >= ExpiresUtc) return RefreshTokenState.Expired;
        if (RevokedUtc is not { } revokedUtc) return RefreshTokenState.Active;
        if (ReplacedByTokenId is null) return RefreshTokenState.Revoked;
        return utcNow - revokedUtc <= RotationGrace ? RefreshTokenState.JustRotated : RefreshTokenState.Reused;
    }

    public void Revoke(DateTime utcNow) => RevokedUtc ??= utcNow;

    public void ReplaceWith(RefreshToken next, DateTime utcNow)
    {
        if (RevokedUtc is not null) return;
        RevokedUtc = utcNow;
        ReplacedByTokenId = next.Id;
    }
}

public enum RefreshTokenState
{
    Active,
    JustRotated,
    Reused,
    Revoked,
    Expired
}
