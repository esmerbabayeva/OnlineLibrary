using Liber.Api.Common;
using Liber.Application.Common;
using Liber.Application.Files;
using Liber.Application.Uploads;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Liber.Api.Controllers;

[Authorize]
[Route(Prefix + "me/uploads")]
[Tags("Yüklədiklərim")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class UploadsController(IUploadService service) : ApiController
{
    private const string FormHelp =
        "PDF ən çoxu 50 MB, üz qabığı (JPG, PNG və ya WebP) ən çoxu 5 MB. " +
        "Müəlliflər authors[0].id və ya kataloqda olmayan müəllif üçün authors[0].name kimi göndərilir. ";

    [HttpGet]
    [EndpointSummary("Mənim yüklədiklərim")]
    [ProducesResponseType<PagedResult<UploadListItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<UploadListItem>>> Search([FromQuery] UploadListQuery query, CancellationToken ct) =>
        await service.SearchAsync(CurrentUserId, query, ct);

    [HttpGet("{id:guid}")]
    [EndpointSummary("Düzəliş üçün yüklənmiş kitab")]
    [ProducesResponseType<UploadDetails>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UploadDetails>> Get(Guid id, CancellationToken ct) =>
        ToResponse(await service.GetAsync(CurrentUserId, id, ct));

    [HttpPost]
    [MaxRequestSize(BookRequestLimit)]
    [EnableRateLimiting(RateLimits.Uploads)]
    [EndpointSummary("Kitab yüklə")]
    [EndpointDescription(FormHelp + "Kitab təsdiqə qədər yalnız yükləyənə, menecerə və adminə görünür. Saytda olan və ya yoxlanılan PDF ikinci dəfə qəbul edilmir, 409 qaytarılır. Bir istifadəçinin gözləyən və rədd edilmiş kitabları birlikdə 20-dən çox ola bilməz.")]
    [ProducesResponseType<Guid>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<Guid>> Create(
        [FromForm] UploadBookRequest request, IFormFile? pdf, IFormFile? cover, CancellationToken ct)
    {
        await using var files = new FormFiles(pdf, cover);
        var result = await service.CreateAsync(CurrentUserId, request, files.Pdf, files.Cover, ct);
        return result.IsSuccess ? CreatedAtAction(nameof(Get), new { id = result.Value }, result.Value) : result.Error!.ToProblem();
    }

    [HttpPut("{id:guid}")]
    [MaxRequestSize(BookRequestLimit)]
    [EnableRateLimiting(RateLimits.Uploads)]
    [EndpointSummary("Yüklənmiş kitabı düzəlt")]
    [EndpointDescription(FormHelp + "Göndərilməyən fayl dəyişmir. Rədd edilmiş kitab yenidən yoxlamaya qayıdır. Təsdiqlənmiş kitab dəyişmir, 409 qaytarılır.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Update(
        Guid id, [FromForm] UploadBookRequest request, IFormFile? pdf, IFormFile? cover, CancellationToken ct)
    {
        await using var files = new FormFiles(pdf, cover);
        return ToResponse(await service.UpdateAsync(CurrentUserId, id, request, files.Pdf, files.Cover, ct));
    }

    [HttpDelete("{id:guid}")]
    [EndpointSummary("Yüklənmiş kitabı sil")]
    [EndpointDescription("Fayl da silinir. Təsdiqlənmiş kitabı yalnız menecer və admin silə bilər.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        ToResponse(await service.DeleteAsync(CurrentUserId, id, ct));

    private sealed class FormFiles(IFormFile? pdf, IFormFile? cover) : IAsyncDisposable
    {
        public UploadedFile? Pdf { get; } = Open(pdf);
        public UploadedFile? Cover { get; } = Open(cover);

        public async ValueTask DisposeAsync()
        {
            if (Pdf is not null) await Pdf.Content.DisposeAsync();
            if (Cover is not null) await Cover.Content.DisposeAsync();
        }

        private static UploadedFile? Open(IFormFile? file) =>
            file is null ? null : new UploadedFile(file.OpenReadStream(), file.Length, file.FileName, file.ContentType);
    }
}
