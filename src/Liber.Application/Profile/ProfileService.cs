using Liber.Application.Auth;
using Liber.Application.Common;
using Liber.Application.Users;
using Liber.Domain.Users;
using Microsoft.AspNetCore.Identity;

namespace Liber.Application.Profile;

public interface IProfileService
{
    Task<Result<UserDto>> GetAsync(Guid userId, CancellationToken ct);
    Task<Result<UserDto>> UpdateAsync(Guid userId, UpdateProfileRequest request, CancellationToken ct);
    Task<Result<UserDto>> UpdateLanguageAsync(Guid userId, UpdateLanguageRequest request, CancellationToken ct);
    Task<Result<UserDto>> SetAvatarAsync(Guid userId, Stream image, long size, CancellationToken ct);
    Task<Result<UserDto>> RemoveAvatarAsync(Guid userId, CancellationToken ct);
    Task<Result<AuthSession>> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken ct);
}

public sealed class ProfileService(
    UserManager<AppUser> users,
    ISessionService sessions,
    IUnitOfWork unitOfWork,
    IFileStorage storage,
    IImageProcessor images) : IProfileService
{
    public const long MaxAvatarBytes = 5 * 1024 * 1024;
    private const int AvatarSize = 320;

    public Task<Result<UserDto>> GetAsync(Guid userId, CancellationToken ct) =>
        WithUserAsync(userId, _ => Task.CompletedTask);

    public Task<Result<UserDto>> UpdateAsync(Guid userId, UpdateProfileRequest request, CancellationToken ct) =>
        WithUserAsync(userId, async user =>
        {
            user.FullName = request.FullName.Trim();
            (await users.UpdateAsync(user)).ThrowIfFailed();
        });

    public Task<Result<UserDto>> UpdateLanguageAsync(Guid userId, UpdateLanguageRequest request, CancellationToken ct) =>
        WithUserAsync(userId, async user =>
        {
            user.PreferredLanguage = request.Language;
            (await users.UpdateAsync(user)).ThrowIfFailed();
        });

    public async Task<Result<UserDto>> SetAvatarAsync(Guid userId, Stream image, long size, CancellationToken ct)
    {
        if (size > MaxAvatarBytes) return Errors.Files.ImageTooLarge;

        await using var processed = images.CreateSquareWebp(image, AvatarSize);
        if (processed is null) return Errors.Files.ImageInvalid;

        var key = await storage.SaveAsync(StorageFolders.Avatars, ".webp", processed, ct);
        return await ReplaceAvatarAsync(userId, key);
    }

    public Task<Result<UserDto>> RemoveAvatarAsync(Guid userId, CancellationToken ct) => ReplaceAvatarAsync(userId, null);

    public async Task<Result<AuthSession>> ChangePasswordAsync(
        Guid userId, ChangePasswordRequest request, CancellationToken ct)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null) return Errors.Users.NotFound;

        var result = await unitOfWork.InTransactionAsync<Result<AuthSession>>(async () =>
        {
            var changed = await users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
            if (changed.HasError("PasswordMismatch")) return Errors.Auth.WrongCurrentPassword;
            changed.ThrowIfFailed();

            await sessions.RevokeAllAsync(userId, ct);
            return await sessions.StartAsync(user, ct);
        }, ct);

        sessions.InvalidateCache(userId);
        return result;
    }

    private Task<Result<UserDto>> ReplaceAvatarAsync(Guid userId, string? key) =>
        WithUserAsync(userId, async user =>
        {
            var previous = user.AvatarKey;
            user.AvatarKey = key;
            (await users.UpdateAsync(user)).ThrowIfFailed();
            if (previous is not null) storage.Delete(StorageFolders.Avatars, previous);
        });

    private async Task<Result<UserDto>> WithUserAsync(Guid userId, Func<AppUser, Task> action)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null) return Errors.Users.NotFound;
        await action(user);
        return UserDto.From(user, (await users.GetRolesAsync(user)).Single());
    }
}
