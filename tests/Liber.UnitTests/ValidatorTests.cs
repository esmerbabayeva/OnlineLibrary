using Liber.Application.Auth;
using Liber.Application.Authors;
using Liber.Application.Uploads;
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
    [InlineData("Çingiz Abdullayev", null)]
    [InlineData("?!", "validation.author_name")]
    [InlineData(null, "validation.author_name")]
    public void Suggested_author_needs_a_real_name(string? name, string? expectedCode) =>
        Assert.Equal(expectedCode, UploadErrors([new UploadAuthor(null, name)], true).SingleOrDefault());

    [Fact]
    public void Upload_needs_authors_and_confirmed_rights()
    {
        Assert.Equal(["validation.rights_required", "validation.author_required"], UploadErrors(null!, false));
        Assert.Equal(["validation.too_many_authors"], UploadErrors([.. Enumerable.Repeat(new UploadAuthor(Guid.NewGuid(), null), 11)], true));
    }

    private static string[] UploadErrors(UploadAuthor[] authors, bool rightsConfirmed) =>
        new UploadBookRequestValidator(TimeProvider.System)
            .Validate(new UploadBookRequest("Kitab", "Təsvir", Guid.NewGuid(), "az", 2020, authors, rightsConfirmed))
            .Errors.Select(e => e.ErrorCode).ToArray();

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 101)]
    public void User_list_paging_is_bounded(int page, int pageSize) =>
        Assert.False(new UserListQueryValidator().Validate(new UserListQuery(Page: page, PageSize: pageSize)).IsValid);
}
