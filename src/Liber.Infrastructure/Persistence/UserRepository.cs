using Liber.Application.Common;
using Liber.Application.Users;
using Microsoft.EntityFrameworkCore;

namespace Liber.Infrastructure.Persistence;

internal sealed class UserRepository(LiberDbContext db) : IUserRepository
{
    public async Task<PagedResult<UserListItem>> SearchAsync(UserListQuery query, CancellationToken ct)
    {
        var rows =
            from user in db.Users.AsNoTracking()
            join userRole in db.UserRoles on user.Id equals userRole.UserId
            join role in db.Roles on userRole.RoleId equals role.Id
            select new { user, Role = role.Name! };

        if (query.Search?.Trim() is { Length: > 0 } search)
            rows = rows.Where(r => r.user.FullName.Contains(search) || r.user.Email!.Contains(search));
        if (query.Role is not null) rows = rows.Where(r => r.Role == query.Role);
        if (query.IsBlocked is { } isBlocked) rows = rows.Where(r => r.user.IsBlocked == isBlocked);

        var total = await rows.CountAsync(ct);

        rows = query.Sort switch
        {
            UserSort.Name => rows.OrderBy(r => r.user.FullName).ThenBy(r => r.user.Id),
            UserSort.Oldest => rows.OrderBy(r => r.user.CreatedUtc).ThenBy(r => r.user.Id),
            _ => rows.OrderByDescending(r => r.user.CreatedUtc).ThenBy(r => r.user.Id)
        };

        var items = await rows
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(r => new UserListItem(
                r.user.Id, r.user.Email!, r.user.FullName, r.user.AvatarKey, r.Role, r.user.IsBlocked, r.user.CreatedUtc))
            .ToListAsync(ct);

        return new PagedResult<UserListItem>(items, query.Page, query.PageSize, total);
    }
}
