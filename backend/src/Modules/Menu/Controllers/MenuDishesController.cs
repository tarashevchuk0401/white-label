using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WhiteLabel.Modules.Identity;
using WhiteLabel.SharedKernel.Modules;

namespace WhiteLabel.Modules.Menu;

[ApiController]
[Route("api/menu/dishes")]
[RequireModule("Menu")]
public sealed class MenuDishesController(IMenuDishService dishService) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    [EndpointSummary("List the current tenant's dishes, optionally filtered by category")]
    [EndpointDescription("Public endpoint; no authentication required.")]
    public async Task<IActionResult> List([FromQuery] Guid? categoryId, CancellationToken cancellationToken)
    {
        var dishes = await dishService.ListAsync(categoryId, cancellationToken);
        return Ok(dishes);
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [EndpointSummary("Fetch a single dish by id")]
    [EndpointDescription("Public endpoint; no authentication required.")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var dish = await dishService.GetByIdAsync(id, cancellationToken);
        return dish is null ? NotFound() : Ok(dish);
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    [EndpointSummary("Create a dish")]
    [EndpointDescription("Requires the Admin role. ImageUrl defaults to a seeded placeholder when omitted.")]
    public async Task<IActionResult> Create(CreateMenuDishRequest request, CancellationToken cancellationToken)
    {
        var result = await dishService.CreateAsync(request, cancellationToken);
        return result.Outcome switch
        {
            CreateMenuDishOutcome.CategoryNotFound => BadRequest(new { error = "The referenced menu category does not exist for this tenant." }),
            _ => CreatedAtAction(nameof(GetById), new { id = result.Dish!.Id }, result.Dish),
        };
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = RoleNames.Admin)]
    [EndpointSummary("Update a dish, including moving it to a different category")]
    [EndpointDescription("Requires the Admin role.")]
    public async Task<IActionResult> Update(Guid id, UpdateMenuDishRequest request, CancellationToken cancellationToken)
    {
        var result = await dishService.UpdateAsync(id, request, cancellationToken);
        return result.Outcome switch
        {
            UpdateMenuDishOutcome.DishNotFound => NotFound(),
            UpdateMenuDishOutcome.CategoryNotFound => BadRequest(new { error = "The referenced menu category does not exist for this tenant." }),
            _ => Ok(result.Dish),
        };
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = RoleNames.Admin)]
    [EndpointSummary("Delete a dish")]
    [EndpointDescription("Requires the Admin role.")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var deleted = await dishService.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
