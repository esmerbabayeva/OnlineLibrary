using Liber.Application.Auth;
using Liber.Application.Users;

namespace Liber.UnitTests;

public class ValidatorTests
{
    [Theory]
    [InlineData("kitab123", null)]
    [InlineData("şəkər2026", null)]
    [InlineData("", "validation.required")]
    [InlineData("abc1", "validation.password_weak")]
    [InlineData("onlyletters", "validation.password_weak")]
    [InlineData("1234567890", "validation.password_weak")]
    public void Password_rule(string password, string? expectedCode)
    {
        var result = new RegisterRequestValidator().Validate(new RegisterRequest("Leyla", "leyla@example.com", password));
        Assert.Equal(expectedCode, result.Errors.SingleOrDefault()?.ErrorCode);
    }

    [Theory]
    [InlineData("  ", "validation.required")]
    [InlineData(" A ", "validation.too_short")]
    [InlineData("Əli", null)]
    public void Name_rule(string name, string? expectedCode)
    {
        var result = new RegisterRequestValidator().Validate(new RegisterRequest(name, "a@example.com", "kitab123"));
        Assert.Equal(expectedCode, result.Errors.SingleOrDefault()?.ErrorCode);
    }

    [Fact]
    public void Missing_json_fields_are_reported_instead_of_throwing()
    {
        var result = new RegisterRequestValidator().Validate(new RegisterRequest(null!, null!, null!, null!));
        Assert.Equal(4, result.Errors.Count);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 101)]
    public void User_list_paging_is_bounded(int page, int pageSize) =>
        Assert.False(new UserListQueryValidator().Validate(new UserListQuery(Page: page, PageSize: pageSize)).IsValid);
}
