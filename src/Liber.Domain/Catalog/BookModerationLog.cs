using Liber.Domain.Users;

namespace Liber.Domain.Catalog;

public enum ModerationAction : byte
{
    Submitted = 1,
    Approved = 2,
    Rejected = 3,
    Resubmitted = 4,
    Hidden = 5,
    Unhidden = 6
}

public sealed class BookModerationLog
{
    public Guid Id { get; init; }
    public Guid BookId { get; init; }
    public Guid ActorId { get; init; }
    public AppUser Actor { get; init; } = null!;
    public ModerationAction Action { get; init; }
    public string? Reason { get; init; }
    public DateTime CreatedUtc { get; init; }
}
