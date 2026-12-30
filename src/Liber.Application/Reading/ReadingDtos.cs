using FluentValidation;
using Liber.Application.Books;
using Liber.Application.Categories;
using Liber.Application.Common;
using Liber.Domain.Community;

namespace Liber.Application.Reading;

public sealed record ReadingPlace(ReadingShelf? Shelf, int? LastPage);

public sealed record ReadingListQuery(ReadingShelf? Shelf = null, string? Search = null, int Page = 1, int PageSize = 24) : IPagedQuery;

public sealed record ReadingListItem(BookListItem Book, int PageCount, int? LastPage, DateTime? LastReadUtc, DateTime ShelvedUtc);

public sealed record SetShelfRequest(ReadingShelf? Shelf);

public sealed record SavePageRequest(int Page);

public sealed record NoteItem(Guid Id, int Page, string Text, DateTime CreatedUtc, DateTime? UpdatedUtc);

public sealed record BookMarks(IReadOnlyList<int> Bookmarks, IReadOnlyList<NoteItem> Notes);

public sealed record AddNoteRequest(int Page, string Text);

public sealed record EditNoteRequest(string Text);

public sealed record ReadingYearQuery(int? Year = null);

public sealed record SetGoalRequest(int TargetBooks);

public sealed record FinishedInMonth(int Month, int Books, int Pages);

public sealed record FinishedInCategory(CategoryRef Category, int Books);

/// <summary>The months and categories describe one year, the list counts describe today.</summary>
public sealed record ReadingStatistics(
    int Year, int FirstYear, int CurrentYear, int? TargetBooks, IReadOnlyList<FinishedInMonth> Months,
    IReadOnlyList<FinishedInCategory> Categories, int WantToRead, int Reading);

public sealed class ReadingListQueryValidator : AbstractValidator<ReadingListQuery>
{
    public ReadingListQueryValidator() => this.AddPaging();
}

public sealed class SetShelfRequestValidator : AbstractValidator<SetShelfRequest>
{
    public SetShelfRequestValidator() => RuleFor(x => x.Shelf).Cascade(CascadeMode.Stop)
        .NotNull().WithErrorCode("validation.required")
        .IsInEnum().WithErrorCode("validation.out_of_range");
}

public sealed class AddNoteRequestValidator : AbstractValidator<AddNoteRequest>
{
    public const int MaxLength = 2000;

    public AddNoteRequestValidator() => RuleFor(x => x.Text).RequiredText(MaxLength);
}

public sealed class EditNoteRequestValidator : AbstractValidator<EditNoteRequest>
{
    public EditNoteRequestValidator() => RuleFor(x => x.Text).RequiredText(AddNoteRequestValidator.MaxLength);
}

public sealed class ReadingYearQueryValidator : AbstractValidator<ReadingYearQuery>
{
    public ReadingYearQueryValidator() => RuleFor(x => x.Year).InclusiveBetween(2000, 2100).WithErrorCode("validation.out_of_range");
}

public sealed class SetGoalRequestValidator : AbstractValidator<SetGoalRequest>
{
    public SetGoalRequestValidator() =>
        RuleFor(x => x.TargetBooks).InclusiveBetween(1, ReadingGoal.MaxBooks).WithErrorCode("validation.out_of_range");
}
