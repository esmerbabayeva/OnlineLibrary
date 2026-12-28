using Liber.Application.Auth;
using Liber.Application.Common;
using Liber.Domain.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace Liber.Application.Users;

public interface IUserAdminService
{
    Task<PagedResult<UserListItem>> SearchAsync(UserListQuery query, CancellationToken ct);
    Task<Result> ChangeRoleAsync(Guid actorId, Guid userId, string role, CancellationToken ct);
    Task<Result> SetBlockedAsync(Guid actorId, Guid userId, bool isBlocked, CancellationToken ct);
}

public sealed class UserAdminService(
    UserManager<AppUser> users,
    IUserRepository repository,
    ISessionService sessions,
    IUnitOfWork unitOfWork,
    ILogger<UserAdminService> logger) : IUserAdminService
{
    public Task<PagedResult<UserListItem>> SearchAsync(UserListQuery query, CancellationToken ct) =>
        repository.SearchAsync(query, ct);

    public async Task<Result> ChangeRoleAsync(Guid actorId, Guid userId, string role, CancellationToken ct)
    {
        var result = await ModifyAsync(actorId, userId, async user =>
        {
            var current = await users.GetRolesAsync(user);
            (await users.RemoveFromRolesAsync(user, current)).ThrowIfFailed();
            (await users.AddToRoleAsync(user, role)).ThrowIfFailed();
        }, ct);

        if (result.IsSuccess) logger.LogInformation("User {ActorId} set role {Role} for {UserId}", actorId, role, userId);
        return result;
    }

    public async Task<Result> SetBlockedAsync(Guid actorId, Guid userId, bool isBlocked, CancellationToken ct)
    {
        var result = await ModifyAsync(actorId, userId, user =>
        {
            user.IsBlocked = isBlocked;
            return Task.CompletedTask;
        }, ct);

        if (result.IsSuccess) logger.LogInformation("User {ActorId} set blocked={IsBlocked} for {UserId}", actorId, isBlocked, userId);
        return result;
    }

    // Admins cannot change themselves, so at least one active admin always remains.
    private async Task<Result> ModifyAsync(Guid actorId, Guid userId, Func<AppUser, Task> change, CancellationToken ct)
    {
        if (actorId == userId) return Errors.Users.CannotModifySelf;

        var result = await unitOfWork.InTransactionAsync<Result>(async () =>
        {
            var user = await users.FindByIdAsync(userId.ToString());
            if (user is null) return Errors.Users.NotFound;

            await change(user);
            (await users.UpdateSecurityStampAsync(user)).ThrowIfFailed();
            await sessions.RevokeAllAsync(userId, ct);
            return Result.Success();
        }, ct);

        sessions.InvalidateCache(userId);
        return result;
    }
}
