using Liber.Api.Common;
using Liber.Application.Authors;
using Liber.Application.Books;
using Liber.Application.Categories;
using Liber.Application.Common;
using Liber.Application.Recommendations;
using Liber.Application.Reviews;
using Microsoft.AspNetCore.Mvc;

namespace Liber.Api.Controllers;

[Route(Prefix)]
[Tags("Kataloq")]
public sealed class CatalogController(
    IBookCatalogService books, IAuthorService authors, ICategoryService categories, IReviewService reviews,
    IRecommendationService recommendations) : ApiController
{
    [HttpGet("books")]
    [EndpointSummary("Kitab siyahısı")]
    [EndpointDescription("Ad və müəllif üzrə axtarış (\"eli\" yazanda \"Əli\" tapılır), kateqoriya, müəllif, dil və il filtri, sıralama və səhifələmə.")]
    [ProducesResponseType<PagedResult<BookListItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<BookListItem>>> SearchBooks([FromQuery] BookListQuery query, CancellationToken ct) =>
        await books.SearchAsync(query, ct);

    [HttpGet("books/{slug}")]
    [EndpointSummary("Kitab detalı")]
    [ProducesResponseType<BookDetails>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookDetails>> GetBook(string slug, CancellationToken ct) =>
        ToResponse(await books.GetAsync(slug, ct));

    [HttpGet("books/{id:guid}/reviews")]
    [EndpointSummary("Kitabın rəyləri")]
    [EndpointDescription("Yalnız mətni olan və gizlədilməmiş rəylər, yenidən köhnəyə. Saytda görünməyən kitabın rəyləri də bağlıdır, 404 qaytarılır.")]
    [ProducesResponseType<PagedResult<ReviewItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<ReviewItem>>> SearchReviews(Guid id, [FromQuery] ReviewListQuery query, CancellationToken ct) =>
        ToResponse(await reviews.SearchPublicAsync(id, query, ct));

    [HttpGet("books/{id:guid}/similar")]
    [EndpointSummary("Oxşar kitablar")]
    [EndpointDescription("Eyni müəllif, kateqoriya və dilə görə ən yaxın 6 kitab. Uyğunu yoxdursa, siyahı boş qaytarılır.")]
    [ProducesResponseType<IReadOnlyList<BookListItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<BookListItem>>> GetSimilar(Guid id, CancellationToken ct) =>
        ToResponse(await recommendations.GetSimilarAsync(id, ct));

    [HttpGet("book-filters")]
    [EndpointSummary("Filtr üçün mövcud dillər və illər")]
    [ProducesResponseType<BookFilters>(StatusCodes.Status200OK)]
    public async Task<ActionResult<BookFilters>> GetBookFilters(CancellationToken ct) => await books.GetFiltersAsync(ct);

    [HttpGet("authors")]
    [EndpointSummary("Müəllif siyahısı")]
    [ProducesResponseType<PagedResult<AuthorListItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<AuthorListItem>>> SearchAuthors([FromQuery] AuthorListQuery query, CancellationToken ct) =>
        await authors.SearchAsync(query, publicOnly: true, ct);

    [HttpGet("authors/{slug}")]
    [EndpointSummary("Müəllif detalı")]
    [EndpointDescription("Müəllifin kitabları üçün: GET /books?author={slug}")]
    [ProducesResponseType<AuthorDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AuthorDto>> GetAuthor(string slug, CancellationToken ct) =>
        ToResponse(await authors.GetBySlugAsync(slug, ct));

    [HttpGet("categories")]
    [EndpointSummary("Kateqoriyalar və kitab sayları")]
    [ProducesResponseType<IReadOnlyList<CategoryDto>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<CategoryDto>> ListCategories(CancellationToken ct) => await categories.ListAsync(ct);
}
