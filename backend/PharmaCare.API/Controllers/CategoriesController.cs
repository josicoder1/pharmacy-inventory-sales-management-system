using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaCare.API.DTOs.Categories;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Controllers;

[ApiController]
[Authorize]
[Route("api/categories")]
public sealed class CategoriesController : ControllerBase
{
    private readonly ICategoryService _categories;

    public CategoriesController(ICategoryService categories)
    {
        _categories = categories;
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CategoryResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CategoryResponse>>> GetAll(
        [FromQuery] bool? activeOnly,
        CancellationToken cancellationToken)
    {
        return Ok(await _categories.GetAllAsync(activeOnly, cancellationToken));
    }

    [HttpGet("{categoryId:int}")]
    [ProducesResponseType<CategoryResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CategoryResponse>> GetById(
        int categoryId,
        CancellationToken cancellationToken)
    {
        return Ok(await _categories.GetByIdAsync(categoryId, cancellationToken));
    }

    [Authorize(Roles = "Administrator")]
    [HttpPost]
    [ProducesResponseType<CategoryResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CategoryResponse>> Create(
        [FromBody] SaveCategoryRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _categories.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { categoryId = result.CategoryId }, result);
    }

    [Authorize(Roles = "Administrator")]
    [HttpPut("{categoryId:int}")]
    [ProducesResponseType<CategoryResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CategoryResponse>> Update(
        int categoryId,
        [FromBody] SaveCategoryRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _categories.UpdateAsync(categoryId, request, cancellationToken));
    }

    [Authorize(Roles = "Administrator")]
    [HttpDelete("{categoryId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(
        int categoryId,
        CancellationToken cancellationToken)
    {
        await _categories.DeleteAsync(categoryId, cancellationToken);
        return NoContent();
    }
}
