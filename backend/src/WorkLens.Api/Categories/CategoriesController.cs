using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkLens.Api.Authentication;
using WorkLens.Application.Categories;
using WorkLens.Domain.Constants;
using WorkLens.Shared;

namespace WorkLens.Api.Categories;

/// <summary>Work categories (CFG-01). Anyone signed in may list them; changes need categories.manage.</summary>
[ApiController]
[Route("api/v1/categories")]
[Authorize]
public sealed class CategoriesController(ICategoryService categories) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> ListAsync(CancellationToken cancellationToken) =>
        Ok(await categories.ListAsync(cancellationToken));

    [HttpPost]
    [HasPermission(PermissionCatalog.CategoriesManage)]
    public async Task<IActionResult> CreateAsync(
        [FromBody] CategoryInput input,
        CancellationToken cancellationToken) =>
        StatusCode(StatusCodes.Status201Created, await categories.CreateAsync(input, cancellationToken));

    [HttpPut("{categoryId:guid}")]
    [HasPermission(PermissionCatalog.CategoriesManage)]
    public async Task<IActionResult> UpdateAsync(
        Guid categoryId,
        [FromBody] CategoryInput input,
        CancellationToken cancellationToken) =>
        Ok(await categories.UpdateAsync(categoryId, RequiredVersion(), input, cancellationToken));

    [HttpPost("{categoryId:guid}/activate")]
    [HasPermission(PermissionCatalog.CategoriesManage)]
    public async Task<IActionResult> ActivateAsync(Guid categoryId, CancellationToken cancellationToken) =>
        Ok(await categories.SetActiveAsync(categoryId, RequiredVersion(), isActive: true, cancellationToken));

    [HttpPost("{categoryId:guid}/deactivate")]
    [HasPermission(PermissionCatalog.CategoriesManage)]
    public async Task<IActionResult> DeactivateAsync(Guid categoryId, CancellationToken cancellationToken) =>
        Ok(await categories.SetActiveAsync(categoryId, RequiredVersion(), isActive: false, cancellationToken));

    private string RequiredVersion()
    {
        var header = Request.Headers.IfMatch.ToString().Trim('"');
        return header.Length > 0 ? header : throw new DomainException(ErrorCodes.PreconditionRequired);
    }
}
