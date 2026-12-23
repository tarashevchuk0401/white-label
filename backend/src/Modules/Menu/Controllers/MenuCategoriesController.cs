using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WhiteLabel.Modules.Identity;
using WhiteLabel.SharedKernel.Modules;

namespace WhiteLabel.Modules.Menu;

[ApiController]
[Route("api/menu/categories")]
[RequireModule("Menu")]
public sealed class MenuCategoriesController(IMenuCategoryService categoryService) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    [EndpointSummary("List the current tenant's menu categories")]
    [EndpointDescription("Public endpoint; no authentication required.")]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var categories = await categoryService.ListAsync(cancellationToken);
        return Ok(categories);
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [EndpointSummary("Fetch a single menu category by id")]
    [EndpointDescription("Public endpoint; no authentication required.")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var category = await categoryService.GetByIdAsync(id, cancellationToken);
        return category is null ? NotFound() : Ok(category);
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    [EndpointSummary("Create a menu category")]
    [EndpointDescription("Requires the Admin role.")]
    public async Task<IActionResult> Create(CreateMenuCategoryRequest request, CancellationToken cancellationToken)
    {
        var category = await categoryService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = category.Id }, category);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = RoleNames.Admin)]
    [EndpointSummary("Rename a menu category")]
    [EndpointDescription("Requires the Admin role.")]
    public async Task<IActionResult> Update(Guid id, UpdateMenuCategoryRequest request, CancellationToken cancellationToken)
    {
        var category = await categoryService.UpdateAsync(id, request, cancellationToken);
        return category is null ? NotFound() : Ok(category);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = RoleNames.Admin)]
    [EndpointSummary("Delete a menu category")]
    [EndpointDescription("Requires the Admin role. Cascades to delete every dish in the category.")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var deleted = await categoryService.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
