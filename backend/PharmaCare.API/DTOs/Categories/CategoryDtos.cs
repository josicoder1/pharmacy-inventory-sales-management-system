using System.ComponentModel.DataAnnotations;

namespace PharmaCare.API.DTOs.Categories;

public sealed class SaveCategoryRequest
{
    [Required(ErrorMessage = "Category name is required.")]
    [StringLength(100, MinimumLength = 1, ErrorMessage = "Category name must be between 1 and 100 characters.")]
    public string CategoryName { get; init; } = string.Empty;

    [StringLength(250, ErrorMessage = "Description cannot exceed 250 characters.")]
    public string? Description { get; init; }

    public bool IsActive { get; init; } = true;
}

public sealed record CategoryResponse(
    int CategoryId,
    string CategoryName,
    string? Description,
    bool IsActive);
