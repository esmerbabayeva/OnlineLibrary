using Liber.Api.Common;
using Liber.Application.Categories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Liber.Api.Controllers;

[Authorize(Policies.Management)]
[Route(Prefix + "manage/categories")]
[Tags("İdarəetmə: kateqoriyalar")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
public sealed class ManageCategoriesController(ICategoryService service) : ApiController
{
    [HttpPost]
    [EndpointSummary("Kateqoriya əlavə et")]
    [ProducesResponseType<Guid>(StatusCodes.Status201Created)]
    public async Task<ActionResult<Guid>> Create(SaveCategoryRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : result.Error!.ToProblem();
    }

    [HttpPut("{id:guid}")]
    [EndpointSummary("Kateqoriyanı dəyiş")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, SaveCategoryRequest request, CancellationToken ct) =>
        ToResponse(await service.UpdateAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    [EndpointSummary("Kateqoriyanı sil")]
    [EndpointDescription("Kitabı olan kateqoriya silinmir, 409 qaytarılır.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) => ToResponse(await service.DeleteAsync(id, ct));
}
