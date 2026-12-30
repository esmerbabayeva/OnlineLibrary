using System.Buffers.Text;
using System.Runtime.CompilerServices;
using System.Text;
using Liber.Application.Common;
using Liber.Application.Emails;
using Liber.Domain.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Liber.Application.Auth;

public interface IAuthService
{
    Task<Result<AuthSession>> RegisterAsync(RegisterRequest request, CancellationToken ct);
    Task<Result<AuthSession>> LoginAsync(LoginRequest request, CancellationToken ct);
    Task RequestPasswordResetAsync(ForgotPasswordRequest request, CancellationToken ct);
    Task<Result> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct);
}

public sealed class AuthService(
    UserManager<AppUser> users,
    ISessionService sessions,
    IUnitOfWork unitOfWork,
    IEmailQueue emails,
    IOptions<ClientOptions> client,
    IMemoryCache cache,
    TimeProvider clock) : IAuthService
{
    private const int MaxResetEmailsPerHour = 3;

    public Task<Result<AuthSession>> RegisterAsync(RegisterRequest request, CancellationToken ct) =>
        unitOfWork.InTransactionAsync<Result<AuthSession>>(async () =>
        {
            var email = request.Email.Trim();
            var user = new AppUser
            {
                UserName = email,
                Email = email,
                FullName = request.FullName.Trim(),
                PreferredLanguage = request.PreferredLanguage,
                CreatedUtc = clock.GetUtcNow().UtcDateTime
            };

            var created = await users.CreateAsync(user, request.Password);
            if (created.HasError("DuplicateEmail", "DuplicateUserName")) return Errors.Auth.EmailTaken;
            created.ThrowIfFailed();
            (await users.AddToRoleAsync(user, Roles.User)).ThrowIfFailed();

            return await sessions.StartAsync(user, ct);
        }, ct);

    public async Task<Result<AuthSession>> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null) return Errors.Auth.InvalidCredentials;
        if (await users.IsLockedOutAsync(user)) return Errors.Auth.LockedOut;

        if (!await users.CheckPasswordAsync(user, request.Password))
        {
            await users.AccessFailedAsync(user);
            return Errors.Auth.InvalidCredentials;
        }

        if (user.IsBlocked) return Errors.Auth.Blocked;

        await users.ResetAccessFailedCountAsync(user);
        return await sessions.StartAsync(user, ct);
    }

    public async Task RequestPasswordResetAsync(ForgotPasswordRequest request, CancellationToken ct)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null || user.IsBlocked || !MaySendResetEmail(user.Id)) return;

        var token = Base64Url.EncodeToString(Encoding.UTF8.GetBytes(await users.GeneratePasswordResetTokenAsync(user)));
        var link = $"{client.Value.BaseUrl.TrimEnd('/')}/reset-password?user={user.Id}&token={token}";
        await emails.EnqueueAsync(EmailTemplates.PasswordReset(user.Email!, user.FullName, link, user.PreferredLanguage), ct);
    }

    public async Task<Result> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct)
    {
        var user = await users.FindByIdAsync(request.UserId.ToString());
        if (user is null || !TryDecode(request.Token, out var token)) return Errors.Auth.ResetTokenInvalid;

        var result = await unitOfWork.InTransactionAsync<Result>(async () =>
        {
            var reset = await users.ResetPasswordAsync(user, token, request.NewPassword);
            if (reset.HasError("InvalidToken")) return Errors.Auth.ResetTokenInvalid;
            reset.ThrowIfFailed();

            (await users.SetLockoutEndDateAsync(user, null)).ThrowIfFailed();
            await sessions.RevokeAllAsync(user.Id, ct);
            return Result.Success();
        }, ct);

        sessions.InvalidateCache(user.Id);
        return result;
    }

    /// <summary>Requests come from anyone who knows the address, so one mailbox gets only a few emails.</summary>
    private bool MaySendResetEmail(Guid userId)
    {
        var requests = cache.GetOrCreate($"reset-emails:{userId}", entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1);
            return new StrongBox<int>();
        })!;
        return Interlocked.Increment(ref requests.Value) <= MaxResetEmailsPerHour;
    }

    private static bool TryDecode(string value, out string token)
    {
        try
        {
            token = Encoding.UTF8.GetString(Base64Url.DecodeFromChars(value));
            return true;
        }
        catch (FormatException)
        {
            token = string.Empty;
            return false;
        }
    }
}
