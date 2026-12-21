using PharmaCare.API.DTOs.Categories;

namespace PharmaCare.API.Interfaces;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryResponse>> GetAllAsync(bool? activeOnly, CancellationToken cancellationToken);
    Task<CategoryResponse> GetByIdAsync(int categoryId, CancellationToken cancellationToken);
    Task<CategoryResponse> CreateAsync(SaveCategoryRequest request, CancellationToken cancellationToken);
    Task<CategoryResponse> UpdateAsync(int categoryId, SaveCategoryRequest request, CancellationToken cancellationToken);
    Task DeleteAsync(int categoryId, CancellationToken cancellationToken);
}
