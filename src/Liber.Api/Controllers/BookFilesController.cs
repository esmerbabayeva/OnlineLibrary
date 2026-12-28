using Liber.Api.Common;
using Liber.Application.Books;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Liber.Api.Controllers;

[Authorize]
[Route(Prefix + "books/{id:guid}")]
[Tags("Kitab faylları")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class BookFilesController(IBookFileService service) : ApiController
{
    private const string Pdf = "application/pdf";

    [HttpGet("pdf")]
    [EndpointSummary("Oxumaq üçün PDF")]
    [EndpointDescription("Təsdiqlənmiş kitabı daxil olmuş hər kəs açır. Gözləyən, rədd edilmiş və gizlədilmiş kitabı yalnız onu yükləyən, menecer və admin açır, başqasına 404 qaytarılır.")]
    [ProducesResponseType<FileStreamResult>(StatusCodes.Status200OK, Pdf)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var result = await service.OpenAsync(id, CurrentUserId, IsStaff, ct);
        if (!result.IsSuccess) return result.Error!.ToProblem();

        KeepPrivate();
        return File(result.Value, Pdf, enableRangeProcessing: true);
    }

    [HttpGet("download")]
    [EndpointSummary("PDF-i endir")]
    [EndpointDescription("Fayl kitabın adı ilə verilir. Endirmə sayında hər oxucu bir dəfə sayılır.")]
    [ProducesResponseType<FileStreamResult>(StatusCodes.Status200OK, Pdf)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Download(Guid id, CancellationToken ct)
    {
        var result = await service.DownloadAsync(id, CurrentUserId, IsStaff, ct);
        if (!result.IsSuccess) return result.Error!.ToProblem();

        KeepPrivate();
        return File(result.Value.Content, Pdf, result.Value.FileName);
    }

    private void KeepPrivate()
    {
        Response.Headers.CacheControl = "private, no-store";
        Response.Headers.XContentTypeOptions = "nosniff";
    }
}
