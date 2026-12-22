using Microsoft.EntityFrameworkCore;
using PharmaCare.API.Data;
using PharmaCare.API.DTOs;
using PharmaCare.API.Entities;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Services;

public sealed class MedicineService : IMedicineService
{
    private readonly PharmacyDbContext _db;
    private readonly IAuditService _audit;
    private readonly ICurrentUserService _currentUser;

    public MedicineService(PharmacyDbContext db, IAuditService audit, ICurrentUserService currentUser)
    {
        _db = db;
        _audit = audit;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<MedicineResponse>> GetAsync(string? search, CancellationToken cancellationToken)
    {
        var query = _db.Medicines.AsNoTracking().Include(x => x.Category).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x =>
                x.MedicineName.Contains(term) ||
                x.GenericName.Contains(term) ||
                x.Strength.Contains(term));
        }

        var medicines = await query
            .OrderBy(x => x.MedicineName)
            .ThenBy(x => x.Strength)
            .Take(100)
            .ToListAsync(cancellationToken);

        return medicines.Select(Map).ToList();
    }

    public async Task<MedicineResponse> GetByIdAsync(int medicineId, CancellationToken cancellationToken)
    {
        var medicine = await _db.Medicines.AsNoTracking()
            .Include(x => x.Category)
            .SingleOrDefaultAsync(x => x.MedicineId == medicineId, cancellationToken)
            ?? throw new KeyNotFoundException("Medicine was not found.");
        return Map(medicine);
    }

    public async Task<MedicineResponse> CreateAsync(SaveMedicineRequest request, CancellationToken cancellationToken)
    {
        await ValidateCategoryAsync(request.CategoryId, cancellationToken);
        await EnsureUniqueAsync(request, null, cancellationToken);

        var medicine = new Medicine();
        Apply(medicine, request);
        medicine.CreatedAt = DateTime.UtcNow;
        _db.Medicines.Add(medicine);
        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync(_currentUser.UserId, "CREATE", "Medicines", medicine.MedicineId.ToString(), newValue: request, cancellationToken: cancellationToken);
        return await GetByIdAsync(medicine.MedicineId, cancellationToken);
    }

    public async Task<MedicineResponse> UpdateAsync(
        int medicineId,
        SaveMedicineRequest request,
        CancellationToken cancellationToken)
    {
        var medicine = await _db.Medicines.SingleOrDefaultAsync(x => x.MedicineId == medicineId, cancellationToken)
            ?? throw new KeyNotFoundException("Medicine was not found.");
        await ValidateCategoryAsync(request.CategoryId, cancellationToken);
        await EnsureUniqueAsync(request, medicineId, cancellationToken);

        var oldPrice = medicine.SellingPrice;
        Apply(medicine, request);
        await _db.SaveChangesAsync(cancellationToken);

        if (oldPrice != medicine.SellingPrice)
        {
            await _audit.LogAsync(
                _currentUser.UserId,
                "PRICE_CHANGE",
                "Medicines",
                medicineId.ToString(),
                newValue: new { OldPrice = oldPrice, NewPrice = medicine.SellingPrice },
                cancellationToken: cancellationToken);
        }

        return await GetByIdAsync(medicineId, cancellationToken);
    }

    public async Task SetActiveAsync(int medicineId, bool isActive, CancellationToken cancellationToken)
    {
        var medicine = await _db.Medicines.SingleOrDefaultAsync(x => x.MedicineId == medicineId, cancellationToken)
            ?? throw new KeyNotFoundException("Medicine was not found.");
        var wasActive = medicine.IsActive;
        medicine.IsActive = isActive;
        await _db.SaveChangesAsync(cancellationToken);

        if (wasActive != isActive)
        {
            await _audit.LogAsync(
                _currentUser.UserId,
                isActive ? "ACTIVATE" : "DEACTIVATE",
                "Medicines",
                medicineId.ToString(),
                cancellationToken: cancellationToken);
        }
    }

    public async Task<MedicineAvailabilityResponse> GetAvailabilityAsync(
        int medicineId,
        bool includeBatches,
        CancellationToken cancellationToken)
    {
        var exists = await _db.Medicines.AnyAsync(x => x.MedicineId == medicineId, cancellationToken);
        if (!exists)
            throw new KeyNotFoundException("Medicine was not found.");

        var today = DateOnly.FromDateTime(AppClock.Now);
        var batches = await _db.MedicineBatches.AsNoTracking()
            .Where(x => x.MedicineId == medicineId && x.ExpiryDate > today && x.RemainingQuantity > 0)
            .OrderBy(x => x.ExpiryDate)
            .ThenBy(x => x.BatchId)
            .Select(x => new BatchAvailabilityResponse(
                x.BatchId, x.BatchNumber, x.ExpiryDate, x.RemainingQuantity))
            .ToListAsync(cancellationToken);

        return new MedicineAvailabilityResponse(
            medicineId,
            batches.Sum(x => x.RemainingQuantity),
            includeBatches ? batches : null);
    }

    private async Task ValidateCategoryAsync(int categoryId, CancellationToken cancellationToken)
    {
        if (!await _db.MedicineCategories.AnyAsync(x => x.CategoryId == categoryId && x.IsActive, cancellationToken))
            throw new ArgumentException("An active category must be selected.");
    }

    private async Task EnsureUniqueAsync(
        SaveMedicineRequest request,
        int? exceptMedicineId,
        CancellationToken cancellationToken)
    {
        var medicineName = request.MedicineName.Trim().ToLower();
        var strength = request.Strength.Trim().ToLower();
        var dosageForm = request.DosageForm.Trim().ToLower();
        var duplicate = await _db.Medicines.AnyAsync(x =>
            x.MedicineName.ToLower() == medicineName &&
            x.Strength.ToLower() == strength &&
            x.DosageForm.ToLower() == dosageForm &&
            (!exceptMedicineId.HasValue || x.MedicineId != exceptMedicineId.Value),
            cancellationToken);
        if (duplicate)
            throw new InvalidOperationException("A medicine with the same name, strength, and dosage form already exists.");
    }

    private static void Apply(Medicine medicine, SaveMedicineRequest request)
    {
        medicine.CategoryId = request.CategoryId;
        medicine.MedicineName = request.MedicineName.Trim();
        medicine.GenericName = request.GenericName.Trim();
        medicine.Strength = request.Strength.Trim();
        medicine.DosageForm = request.DosageForm.Trim();
        medicine.Unit = request.Unit.Trim();
        medicine.SellingPrice = request.SellingPrice;
        medicine.ReorderLevel = request.ReorderLevel;
        medicine.IsPrescriptionOnly = request.IsPrescriptionOnly;
    }

    private static MedicineResponse Map(Medicine medicine) => new(
        medicine.MedicineId,
        medicine.CategoryId,
        medicine.Category.CategoryName,
        medicine.MedicineName,
        medicine.GenericName,
        medicine.Strength,
        medicine.DosageForm,
        medicine.Unit,
        medicine.SellingPrice,
        medicine.ReorderLevel,
        medicine.IsPrescriptionOnly,
        medicine.IsActive);
}
