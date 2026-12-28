using Microsoft.AspNetCore.Identity;

namespace Liber.Application.Auth;

internal static class IdentityResultExtensions
{
    public static bool HasError(this IdentityResult result, params string[] codes) =>
        result.Errors.Any(e => codes.Contains(e.Code));

    public static void ThrowIfFailed(this IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException($"Identity operation failed: {string.Join(", ", result.Errors.Select(e => e.Code))}");
    }
}
