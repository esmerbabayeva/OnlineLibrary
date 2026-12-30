using Liber.Api.Common;
using Liber.Application.Books;
using Liber.Application.Common;
using Liber.Application.Favorites;
using Liber.Application.Reviews;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Liber.Api.Controllers;

[Authorize]
[Route(Prefix + "me")]
[Tags("Sevimlilər və rəylərim")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class ReaderBooksController(IFavoriteService favorites, IReviewService reviews) : ApiController
{
    [HttpGet("favorites")]
    [EndpointSummary("Sevimli kitablarım")]
    [EndpointDescription("Son əlavə olunan əvvəl gəlir. Gizlədilmiş kitablar göstərilmir.")]
    [ProducesResponseType<PagedResult<BookListItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<BookListItem>>> Favorites([FromQuery] FavoriteListQuery query, CancellationToken ct) =>
        await favorites.SearchAsync(CurrentUserId, query, ct);

    [HttpGet("books/{bookId:guid}")]
    [EndpointSummary("Bu kitabla bağlı seçimlərim")]
    [EndpointDescription("Kitab sevimlilərdədirmi, mənim rəyim, oxu siyahım və qaldığım səhifə.")]
    [ProducesResponseType<ReaderBook>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ReaderBook>> Get(Guid bookId, CancellationToken ct) =>
        await favorites.GetReaderBookAsync(CurrentUserId, bookId, ct);

    [HttpPut("books/{bookId:guid}/favorite")]
    [EndpointSummary("Sevimlilərə əlavə et")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddFavorite(Guid bookId, CancellationToken ct) =>
        ToResponse(await favorites.AddAsync(CurrentUserId, bookId, ct));

    [HttpDelete("books/{bookId:guid}/favorite")]
    [EndpointSummary("Sevimlilərdən çıxar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveFavorite(Guid bookId, CancellationToken ct) =>
        ToResponse(await favorites.RemoveAsync(CurrentUserId, bookId, ct));

    [HttpPut("books/{bookId:guid}/review")]
    [EnableRateLimiting(RateLimits.Reviews)]
    [EndpointSummary("Qiymət ver və rəy yaz")]
    [EndpointDescription("Bir oxucunun bir kitaba bir rəyi olur, təkrar göndərmə onu dəyişir. Mətn məcburi deyil. Menecerin gizlətdiyi rəy dəyişmir, 409 qaytarılır.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> SaveReview(Guid bookId, SaveReviewRequest request, CancellationToken ct) =>
        ToResponse(await reviews.SaveAsync(CurrentUserId, bookId, request, ct));

    [HttpDelete("books/{bookId:guid}/review")]
    [EndpointSummary("Rəyimi sil")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteReview(Guid bookId, CancellationToken ct) =>
        ToResponse(await reviews.DeleteAsync(CurrentUserId, bookId, ct));
}
