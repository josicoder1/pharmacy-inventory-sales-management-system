using Microsoft.EntityFrameworkCore;
using PharmaCare.API.Data;
using PharmaCare.API.DTOs.Categories;
using PharmaCare.API.Entities;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Services;

public sealed class CategoryService : ICategoryService
{
    private readonly PharmacyDbContext _db;
    private readonly IAuditService _audit;
    private readonly ICurrentUserService _currentUser;

    public CategoryService(PharmacyDbContext db, IAuditService audit, ICurrentUserService currentUser)
    {
        _db = db;
        _audit = audit;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<CategoryResponse>> GetAllAsync(bool? activeOnly, CancellationToken cancellationToken)
    {
        var query = _db.MedicineCategories.AsNoTracking().AsQueryable();
        if (activeOnly == true)
        {
            query = query.Where(x => x.IsActive);
        }

        var categories = await query
            .OrderBy(x => x.CategoryName)
            .ToListAsync(cancellationToken);

        return categories.Select(Map).ToList();
    }

    public async Task<CategoryResponse> GetByIdAsync(int categoryId, CancellationToken cancellationToken)
    {
        var category = await _db.MedicineCategories.AsNoTracking()
            .SingleOrDefaultAsync(x => x.CategoryId == categoryId, cancellationToken)
            ?? throw new KeyNotFoundException("Category was not found.");

        return Map(category);
    }

    public async Task<CategoryResponse> CreateAsync(SaveCategoryRequest request, CancellationToken cancellationToken)
    {
        await EnsureUniqueNameAsync(request.CategoryName, null, cancellationToken);

        var category = new MedicineCategory
        {
            CategoryName = request.CategoryName.Trim(),
            Description = request.Description?.Trim(),
            IsActive = request.IsActive
        };

        _db.MedicineCategories.Add(category);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(
            _currentUser.UserId,
            "CREATE",
            "MedicineCategories",
            category.CategoryId.ToString(),
            newValue: request,
            cancellationToken: cancellationToken);

        return Map(category);
    }

    public async Task<CategoryResponse> UpdateAsync(int categoryId, SaveCategoryRequest request, CancellationToken cancellationToken)
    {
        var category = await _db.MedicineCategories
            .SingleOrDefaultAsync(x => x.CategoryId == categoryId, cancellationToken)
            ?? throw new KeyNotFoundException("Category was not found.");

        await EnsureUniqueNameAsync(request.CategoryName, categoryId, cancellationToken);

        var oldName = category.CategoryName;
        category.CategoryName = request.CategoryName.Trim();
        category.Description = request.Description?.Trim();
        category.IsActive = request.IsActive;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(
            _currentUser.UserId,
            "UPDATE",
            "MedicineCategories",
            categoryId.ToString(),
            oldValue: new { CategoryName = oldName },
            newValue: request,
            cancellationToken: cancellationToken);

        return Map(category);
    }

    public async Task DeleteAsync(int categoryId, CancellationToken cancellationToken)
    {
        var category = await _db.MedicineCategories
            .SingleOrDefaultAsync(x => x.CategoryId == categoryId, cancellationToken)
            ?? throw new KeyNotFoundException("Category was not found.");

        // Check if any medicines are assigned to this category (US-03 criterion 3)
        var hasMedicines = await _db.Medicines.AnyAsync(x => x.CategoryId == categoryId, cancellationToken);
        if (hasMedicines)
        {
            throw new InvalidOperationException("Category cannot be deleted because it is in use by medicines.");
        }

        _db.MedicineCategories.Remove(category);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(
            _currentUser.UserId,
            "DELETE",
            "MedicineCategories",
            categoryId.ToString(),
            cancellationToken: cancellationToken);
    }

    private async Task EnsureUniqueNameAsync(string name, int? exceptCategoryId, CancellationToken cancellationToken)
    {
        var trimmed = name.Trim();
        var exists = await _db.MedicineCategories.AnyAsync(x =>
            x.CategoryName.ToLower() == trimmed.ToLower() &&
            (!exceptCategoryId.HasValue || x.CategoryId != exceptCategoryId.Value),
            cancellationToken);

        if (exists)
        {
            throw new InvalidOperationException("A category with this name already exists.");
        }
    }

    private static CategoryResponse Map(MedicineCategory c) => new(
        c.CategoryId,
        c.CategoryName,
        c.Description,
        c.IsActive);
}
