using System.ComponentModel.DataAnnotations;
using Liber.Api.Common;
using Liber.Application.Authors;
using Liber.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Liber.Api.Controllers;

[Authorize(Policies.Management)]
[Route(Prefix + "manage/authors")]
[Tags("İdarəetmə: müəlliflər")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public sealed class ManageAuthorsController(IAuthorService service) : ApiController
{
    [HttpGet]
    [EndpointSummary("Bütün müəlliflər")]
    [ProducesResponseType<PagedResult<AuthorListItem>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<AuthorListItem>>> Search([FromQuery] AuthorListQuery query, CancellationToken ct) =>
        await service.SearchAsync(query, publicOnly: false, ct);

    [HttpGet("{id:guid}")]
    [EndpointSummary("Redaktə üçün müəllif")]
    [ProducesResponseType<AuthorDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AuthorDto>> Get(Guid id, CancellationToken ct) => ToResponse(await service.GetByIdAsync(id, ct));

    [HttpPost]
    [EndpointSummary("Müəllif əlavə et")]
    [EndpointDescription("Tarixin yalnız ili və ya ili ilə ayı məlum ola bilər. Eramızdan əvvəlki illər mənfi yazılır.")]
    [ProducesResponseType<Guid>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Guid>> Create(SaveAuthorRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess ? CreatedAtAction(nameof(Get), new { id = result.Value }, result.Value) : result.Error!.ToProblem();
    }

    [HttpPut("{id:guid}")]
    [EndpointSummary("Müəllif məlumatını dəyiş")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(Guid id, SaveAuthorRequest request, CancellationToken ct) =>
        ToResponse(await service.UpdateAsync(id, request, ct));

    [HttpPut("{id:guid}/photo")]
    [RequestSizeLimit(ImageRequestLimit)]
    [EndpointSummary("Müəllifin şəklini yüklə")]
    [EndpointDescription("JPG, PNG və ya WebP, maksimum 5 MB.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetPhoto(Guid id, [Required] IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        return ToResponse(await service.SetPhotoAsync(id, stream, file.Length, ct));
    }

    [HttpDelete("{id:guid}/photo")]
    [EndpointSummary("Müəllifin şəklini sil")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemovePhoto(Guid id, CancellationToken ct) => ToResponse(await service.RemovePhotoAsync(id, ct));

    [HttpDelete("{id:guid}")]
    [EndpointSummary("Müəllifi sil")]
    [EndpointDescription("Kitabı olan müəllif silinmir, 409 qaytarılır.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        ToResponse(await service.DeleteAsync(CurrentUserId, id, ct));
}
