using Liber.Api.Common;
using Liber.Application.Reading;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Liber.Api.Controllers;

[Authorize]
[Route(Prefix + "me")]
[Tags("Əlfəcin və qeydlər")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class MarksController(IMarkService marks) : ApiController
{
    [HttpGet("books/{bookId:guid}/marks")]
    [EndpointSummary("Bu kitabdakı əlfəcin və qeydlərim")]
    [EndpointDescription("Hər ikisi səhifə sırası ilə gəlir. Onları yalnız sahibi görür.")]
    [ProducesResponseType<BookMarks>(StatusCodes.Status200OK)]
    public async Task<ActionResult<BookMarks>> Get(Guid bookId, CancellationToken ct) => await marks.GetAsync(CurrentUserId, bookId, ct);

    [HttpPut("books/{bookId:guid}/bookmarks/{page:int}")]
    [EndpointSummary("Səhifəyə əlfəcin qoy")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddBookmark(Guid bookId, int page, CancellationToken ct) =>
        ToResponse(await marks.AddBookmarkAsync(CurrentUserId, bookId, page, ct));

    [HttpDelete("books/{bookId:guid}/bookmarks/{page:int}")]
    [EndpointSummary("Əlfəcini götür")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveBookmark(Guid bookId, int page, CancellationToken ct) =>
        ToResponse(await marks.RemoveBookmarkAsync(CurrentUserId, bookId, page, ct));

    [HttpPost("books/{bookId:guid}/notes")]
    [EndpointSummary("Səhifəyə qeyd yaz")]
    [EndpointDescription("Bir kitaba ən çox 500 qeyd yazmaq olur, sonra 409 qaytarılır.")]
    [ProducesResponseType<NoteItem>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<NoteItem>> AddNote(Guid bookId, AddNoteRequest request, CancellationToken ct) =>
        ToResponse(await marks.AddNoteAsync(CurrentUserId, bookId, request, ct));

    [HttpPut("notes/{noteId:guid}")]
    [EndpointSummary("Qeydi dəyiş")]
    [ProducesResponseType<NoteItem>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NoteItem>> EditNote(Guid noteId, EditNoteRequest request, CancellationToken ct) =>
        ToResponse(await marks.EditNoteAsync(CurrentUserId, noteId, request, ct));

    [HttpDelete("notes/{noteId:guid}")]
    [EndpointSummary("Qeydi sil")]
    [EndpointDescription("Qeyd həmişəlik silinir.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveNote(Guid noteId, CancellationToken ct) =>
        ToResponse(await marks.RemoveNoteAsync(CurrentUserId, noteId, ct));
}
