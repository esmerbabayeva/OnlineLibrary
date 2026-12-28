using Liber.Domain.Community;

namespace Liber.UnitTests;

public class ReviewTests
{
    private static Review Create(int rating) => new(Guid.NewGuid(), Guid.NewGuid(), rating, null);

    [Theory]
    [InlineData(null, 4, 1, 4)]
    [InlineData(4, 2, 0, -2)]
    [InlineData(4, null, -1, -4)]
    [InlineData(4, 4, 0, 0)]
    [InlineData(null, null, 0, 0)]
    public void Rating_change_is_the_difference_between_two_states(int? before, int? after, int count, int sum) =>
        Assert.Equal(new RatingChange(count, sum), RatingChange.Between(before, after));

    [Fact]
    public void Hidden_and_deleted_reviews_are_not_counted()
    {
        var review = Create(5);
        Assert.Equal(5, review.CountedRating);
        review.IsHidden = true;
        Assert.Null(review.CountedRating);
        review.IsHidden = false;
        review.Delete();
        Assert.Null(review.CountedRating);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Rating_stays_between_one_and_five(int rating) => Assert.Throws<ArgumentOutOfRangeException>(() => Create(rating));
}
