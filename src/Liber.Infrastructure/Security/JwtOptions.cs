using System.ComponentModel.DataAnnotations;

namespace Liber.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string Section = "Jwt";

    [Required, MinLength(32)]
    public string Key { get; set; } = string.Empty;

    [Required]
    public string Issuer { get; set; } = "Liber";

    [Required]
    public string Audience { get; set; } = "Liber.Client";

    [Range(1, 60)]
    public int AccessTokenMinutes { get; set; } = 15;

    [Range(1, 90)]
    public int RefreshTokenDays { get; set; } = 14;
}

public static class LiberClaims
{
    public const string UserId = "sub";
    public const string Role = "role";
    public const string Stamp = "stamp";
}
