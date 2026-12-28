using Microsoft.AspNetCore.Identity;

namespace Liber.Domain.Users;

public sealed class AppUser : IdentityUser<Guid>
{
    public required string FullName { get; set; }
    public string? AvatarKey { get; set; }
    public string PreferredLanguage { get; set; } = Languages.Default;
    public bool IsBlocked { get; set; }
    public DateTime CreatedUtc { get; set; }
}
