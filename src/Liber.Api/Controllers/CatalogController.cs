using Liber.Api.Common;
using Liber.Application.Authors;
using Liber.Application.Books;
using Liber.Application.Categories;
using Liber.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace Liber.Api.Controllers;

[Route(Prefix)]
[Tags("Kataloq")]
public sealed class CatalogController(IBookCatalogService books, IAuthorService authors, ICategoryService categories)
    : ApiController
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
