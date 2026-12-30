using Liber.Api.Common;
using Liber.Application.Collections;
using Liber.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Liber.Api.Controllers;

[Route(Prefix + "collections")]
[Tags("Kolleksiyalar")]
public sealed class CollectionsController(ICollectionService collections) : ApiController
{
    [HttpGet]
    [EndpointSummary("Paylaşılmış kolleksiyalar")]
    [EndpointDescription("Hamıya açıq və içində kitab olan kolleksiyalar, son dəyişən əvvəl. Ad üzrə axtarış.")]
    [ProducesResponseType<PagedResult<CollectionListItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<CollectionListItem>>> Search([FromQuery] CollectionListQuery query, CancellationToken ct) =>
        await collections.SearchPublicAsync(query, ct);

    [HttpGet("{slug}")]
    [EndpointSummary("Kolleksiya və kitabları")]
    [EndpointDescription("Bağlı kolleksiyanı yalnız sahibi görür, başqasına 404 qaytarılır. Kitablar sahibin qoyduğu sıradadır.")]
    [ProducesResponseType<CollectionDetails>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CollectionDetails>> Get(string slug, CancellationToken ct) =>
        ToResponse(await collections.GetAsync(slug, OptionalUserId, ct));
}

[Authorize]
[Route(Prefix + "me")]
[Tags("Kolleksiyalar")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class MyCollectionsController(ICollectionService collections) : ApiController
{
    [HttpGet("collections")]
    [EndpointSummary("Mənim kolleksiyalarım")]
    [ProducesResponseType<PagedResult<CollectionListItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<CollectionListItem>>> Search([FromQuery] CollectionListQuery query, CancellationToken ct) =>
        await collections.SearchOwnAsync(CurrentUserId, query, ct);

    [HttpGet("books/{bookId:guid}/collections")]
    [EndpointSummary("Bu kitab hansı kolleksiyalarımdadır")]
    [EndpointDescription("Bütün kolleksiyalarım (ən çoxu 100) və kitabın hər birində olub-olmaması.")]
    [ProducesResponseType<IReadOnlyList<CollectionChoice>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<CollectionChoice>> ListChoices(Guid bookId, CancellationToken ct) =>
        await collections.ListChoicesAsync(CurrentUserId, bookId, ct);

    [HttpPost("collections")]
    [EndpointSummary("Kolleksiya yarat")]
    [EndpointDescription("bookId göndərilsə, kitab dərhal kolleksiyaya düşür. Bir oxucunun ən çoxu 100 kolleksiyası olur.")]
    [ProducesResponseType<CollectionChoice>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CollectionChoice>> Create(CreateCollectionRequest request, CancellationToken ct)
    {
        var result = await collections.CreateAsync(CurrentUserId, request, ct);
        return result.IsSuccess ? Created($"/{Prefix}collections/{result.Value.Slug}", result.Value) : result.Error!.ToProblem();
    }

    [HttpPut("collections/{id:guid}")]
    [EndpointSummary("Kolleksiyanı dəyiş")]
    [EndpointDescription("Ad, təsvir və hamıya açıq olub-olmaması. Ünvan (slug) dəyişmir.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, UpdateCollectionRequest request, CancellationToken ct) =>
        ToResponse(await collections.UpdateAsync(CurrentUserId, id, request, ct));

    [HttpDelete("collections/{id:guid}")]
    [EndpointSummary("Kolleksiyanı sil")]
    [EndpointDescription("Kitablara toxunulmur.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        ToResponse(await collections.DeleteAsync(CurrentUserId, id, ct));

    [HttpPut("collections/{id:guid}/books/{bookId:guid}")]
    [EndpointSummary("Kitabı kolleksiyaya əlavə et")]
    [EndpointDescription("Kitab sona əlavə olunur. Bir kolleksiyada ən çoxu 100 kitab olur.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddBook(Guid id, Guid bookId, CancellationToken ct) =>
        ToResponse(await collections.AddBookAsync(CurrentUserId, id, bookId, ct));

    [HttpDelete("collections/{id:guid}/books/{bookId:guid}")]
    [EndpointSummary("Kitabı kolleksiyadan çıxar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveBook(Guid id, Guid bookId, CancellationToken ct) =>
        ToResponse(await collections.RemoveBookAsync(CurrentUserId, id, bookId, ct));

    [HttpPut("collections/{id:guid}/order")]
    [EndpointSummary("Kitabların sırasını dəyiş")]
    [EndpointDescription("Kitab id-ləri istənilən sırada göndərilir. Siyahıda olmayan kitablar sonda qalır.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Arrange(Guid id, ArrangeCollectionRequest request, CancellationToken ct) =>
        ToResponse(await collections.ArrangeAsync(CurrentUserId, id, request, ct));
}
