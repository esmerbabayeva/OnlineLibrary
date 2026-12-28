using FluentValidation;
using Liber.Application.Common;
using Liber.Domain.Community;

namespace Liber.Application.Reports;

public sealed record CreateReportRequest(ReportType? Type, string Description);

public sealed record CloseReportRequest(ReportStatus Outcome, string? Note);

public sealed record ReportedBook(Guid Id, string Slug, string Title, string CoverKey, bool IsHidden);

public sealed record ReportListItem(
    Guid Id, ReportedBook Book, ReportType Type, string Description, string Reporter, ReportStatus Status, DateTime CreatedUtc,
    string? ClosedBy, DateTime? ClosedUtc, string? Note);

public sealed record ReportListQuery(
    string? Search = null, ReportStatus? Status = null, ReportType? Type = null, int Page = 1, int PageSize = 20) : IPagedQuery;

public sealed class CreateReportRequestValidator : AbstractValidator<CreateReportRequest>
{
    public CreateReportRequestValidator()
    {
        RuleFor(x => x.Type).NotNull().WithErrorCode("validation.required").IsInEnum().WithErrorCode("validation.required");
        RuleFor(x => x.Description).RequiredText(1000);
    }
}

public sealed class CloseReportRequestValidator : AbstractValidator<CloseReportRequest>
{
    public CloseReportRequestValidator()
    {
        RuleFor(x => x.Outcome).Must(o => o is ReportStatus.Resolved or ReportStatus.Dismissed).WithErrorCode("validation.required");
        RuleFor(x => x.Note).OptionalText(1000);
    }
}

public sealed class ReportListQueryValidator : AbstractValidator<ReportListQuery>
{
    public ReportListQueryValidator() => this.AddPaging();
}
