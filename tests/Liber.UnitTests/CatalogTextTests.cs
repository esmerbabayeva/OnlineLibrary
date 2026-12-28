using Liber.Domain.Common;

namespace Liber.UnitTests;

public class CatalogTextTests
{
    [Theory]
    [InlineData("Əli və Nino", "eli ve nino")]
    [InlineData("İNTİBAH", "intibah")]
    [InlineData("IŞIQ, ışıq!", "isiq isiq")]
    [InlineData("Gülüstani-İrəm", "gulustani irem")]
    [InlineData("Don't Panic", "dont panic")]
    [InlineData("Анна Каренина", "анна каренина")]
    [InlineData("  ...  ", "")]
    public void Search_text_ignores_case_accents_and_punctuation(string text, string expected) =>
        Assert.Equal(expected, SearchText.Fold(text));

    [Fact]
    public void Search_words_are_distinct_and_limited()
    {
        Assert.Equal(["nino", "eli"], SearchText.Words("Nino Əli nino"));
        Assert.Equal(8, SearchText.Words("a b c d e f g h i j").Length);
        Assert.Empty(SearchText.Words(null));
    }

    [Theory]
    [InlineData("Şəkər və Çörək", "seker-ve-corek")]
    [InlineData("Преступление и наказание", "prestuplenie-i-nakazanie")]
    [InlineData("شاهنامه", "kitab")]
    public void Slug_is_ascii(string text, string expected) => Assert.Equal(expected, Slug.Create(text, "kitab"));

    [Fact]
    public void Long_slug_is_cut_between_words()
    {
        var slug = Slug.Create(string.Join(' ', Enumerable.Repeat("kitabxana", 40)), "kitab");
        Assert.True(slug.Length <= 110);
        Assert.EndsWith("-kitabxana", slug);
    }

    [Fact]
    public void Taken_slug_gets_the_next_free_number() =>
        Assert.Equal("emma-3", Slug.MakeUnique("emma", ["emma", "emma-2", "emma-4"]));
}
