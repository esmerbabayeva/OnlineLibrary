using Liber.Application.Auth;
using Liber.Application.Common;
using Liber.Application.Images;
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
    IImageStore images) : IProfileService
{
    private static readonly ImageSpec Avatar = new(StorageFolders.Avatars, 320, 320, ImageFit.Cover);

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
        var saved = await images.SaveAsync(Avatar, image, size, ct);
        return saved.IsSuccess ? await ReplaceAvatarAsync(userId, saved.Value) : saved.Error!;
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
            images.Delete(Avatar, previous);
        });

    private async Task<Result<UserDto>> WithUserAsync(Guid userId, Func<AppUser, Task> action)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null) return Errors.Users.NotFound;
        await action(user);
        return UserDto.From(user, (await users.GetRolesAsync(user)).Single());
    }
}
