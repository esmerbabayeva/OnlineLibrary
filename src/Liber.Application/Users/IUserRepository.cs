using Liber.Application.Common;

namespace Liber.Application.Users;

public interface IUserRepository
{
    Task<PagedResult<UserListItem>> SearchAsync(UserListQuery query, CancellationToken ct);
}
