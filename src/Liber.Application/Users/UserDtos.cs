using FluentValidation;
using Liber.Application.Common;
using Liber.Domain.Users;

namespace Liber.Application.Users;

public sealed record UserDto(
    Guid Id, string Email, string FullName, string? AvatarKey, string Role, string PreferredLanguage)
{
    public static UserDto From(AppUser user, string role) =>
        new(user.Id, user.Email!, user.FullName, user.AvatarKey, role, user.PreferredLanguage);
}

public sealed record UserListItem(
    Guid Id, string Email, string FullName, string? AvatarKey, string Role, bool IsBlocked, DateTime CreatedUtc);

public enum UserSort
{
    Newest,
    Oldest,
    Name
}

public sealed record UserListQuery(
    string? Search = null, string? Role = null, bool? IsBlocked = null,
    UserSort Sort = UserSort.Newest, int Page = 1, int PageSize = 20) : IPagedQuery;

public sealed record ChangeRoleRequest(string Role);

public sealed record SetBlockedRequest(bool IsBlocked);

public sealed class UserListQueryValidator : AbstractValidator<UserListQuery>
{
    public UserListQueryValidator()
    {
        this.AddPaging();
        RuleFor(x => x.Role).Must(r => r is null || Roles.All.Contains(r)).WithErrorCode("validation.role");
    }
}

public sealed class ChangeRoleRequestValidator : AbstractValidator<ChangeRoleRequest>
{
    public ChangeRoleRequestValidator() =>
        RuleFor(x => x.Role).Must(r => Roles.All.Contains(r)).WithErrorCode("validation.role");
}
