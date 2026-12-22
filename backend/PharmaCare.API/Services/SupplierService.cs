using Microsoft.EntityFrameworkCore;
using PharmaCare.API.Data;
using PharmaCare.API.DTOs.Suppliers;
using PharmaCare.API.Entities;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Services;

public sealed class SupplierService : ISupplierService
{
    private readonly PharmacyDbContext _db;
    private readonly IAuditService _audit;
    private readonly ICurrentUserService _currentUser;

    public SupplierService(PharmacyDbContext db, IAuditService audit, ICurrentUserService currentUser)
    {
        _db = db;
        _audit = audit;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<SupplierResponse>> GetAllAsync(bool? activeOnly, CancellationToken cancellationToken)
    {
        var query = _db.Suppliers.AsNoTracking().AsQueryable();
        if (activeOnly == true)
        {
            query = query.Where(x => x.IsActive);
        }

        var suppliers = await query
            .OrderBy(x => x.SupplierName)
            .ToListAsync(cancellationToken);

        return suppliers.Select(Map).ToList();
    }

    public async Task<SupplierResponse> GetByIdAsync(int supplierId, CancellationToken cancellationToken)
    {
        var supplier = await _db.Suppliers.AsNoTracking()
            .SingleOrDefaultAsync(x => x.SupplierId == supplierId, cancellationToken)
            ?? throw new KeyNotFoundException("Supplier was not found.");

        return Map(supplier);
    }

    public async Task<SupplierResponse> CreateAsync(SaveSupplierRequest request, CancellationToken cancellationToken)
    {
        await EnsureUniqueNameAsync(request.SupplierName, null, cancellationToken);
        ValidatePhoneNumber(request.PhoneNumber);

        var supplier = new Supplier
        {
            SupplierName = request.SupplierName.Trim(),
            PhoneNumber = request.PhoneNumber.Trim(),
            Email = request.Email?.Trim(),
            Address = request.Address?.Trim(),
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        _db.Suppliers.Add(supplier);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(
            _currentUser.UserId,
            "CREATE",
            "Suppliers",
            supplier.SupplierId.ToString(),
            newValue: request,
            cancellationToken: cancellationToken);

        return Map(supplier);
    }

    public async Task<SupplierResponse> UpdateAsync(int supplierId, SaveSupplierRequest request, CancellationToken cancellationToken)
    {
        var supplier = await _db.Suppliers
            .SingleOrDefaultAsync(x => x.SupplierId == supplierId, cancellationToken)
            ?? throw new KeyNotFoundException("Supplier was not found.");

        await EnsureUniqueNameAsync(request.SupplierName, supplierId, cancellationToken);
        ValidatePhoneNumber(request.PhoneNumber);

        var oldName = supplier.SupplierName;
        supplier.SupplierName = request.SupplierName.Trim();
        supplier.PhoneNumber = request.PhoneNumber.Trim();
        supplier.Email = request.Email?.Trim();
        supplier.Address = request.Address?.Trim();
        supplier.IsActive = request.IsActive;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(
            _currentUser.UserId,
            "UPDATE",
            "Suppliers",
            supplierId.ToString(),
            oldValue: new { SupplierName = oldName },
            newValue: request,
            cancellationToken: cancellationToken);

        return Map(supplier);
    }

    public async Task SetActiveAsync(int supplierId, bool isActive, CancellationToken cancellationToken)
    {
        var supplier = await _db.Suppliers
            .SingleOrDefaultAsync(x => x.SupplierId == supplierId, cancellationToken)
            ?? throw new KeyNotFoundException("Supplier was not found.");

        var wasActive = supplier.IsActive;
        supplier.IsActive = isActive;
        await _db.SaveChangesAsync(cancellationToken);

        if (wasActive != isActive)
        {
            await _audit.LogAsync(
                _currentUser.UserId,
                isActive ? "ACTIVATE" : "DEACTIVATE",
                "Suppliers",
                supplierId.ToString(),
                cancellationToken: cancellationToken);
        }
    }

    public async Task DeleteAsync(int supplierId, CancellationToken cancellationToken)
    {
        var supplier = await _db.Suppliers
            .SingleOrDefaultAsync(x => x.SupplierId == supplierId, cancellationToken)
            ?? throw new KeyNotFoundException("Supplier was not found.");

        // Check if linked to stock receipts or purchase orders (US-05 criterion 3, BR-14)
        var hasTransactions = await _db.StockReceipts.AnyAsync(x => x.SupplierId == supplierId, cancellationToken) ||
                              await _db.PurchaseOrders.AnyAsync(x => x.SupplierId == supplierId, cancellationToken);

        if (hasTransactions)
        {
            throw new InvalidOperationException("Supplier cannot be deleted because it is linked to stock receipts or purchase orders. Please mark it inactive instead.");
        }

        _db.Suppliers.Remove(supplier);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(
            _currentUser.UserId,
            "DELETE",
            "Suppliers",
            supplierId.ToString(),
            cancellationToken: cancellationToken);
    }

    private async Task EnsureUniqueNameAsync(string name, int? exceptSupplierId, CancellationToken cancellationToken)
    {
        var trimmed = name.Trim();
        var exists = await _db.Suppliers.AnyAsync(x =>
            x.SupplierName.ToLower() == trimmed.ToLower() &&
            (!exceptSupplierId.HasValue || x.SupplierId != exceptSupplierId.Value),
            cancellationToken);

        if (exists)
        {
            throw new InvalidOperationException("A supplier with this name already exists.");
        }
    }

    private static void ValidatePhoneNumber(string phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
            throw new ArgumentException("Phone number is required.");
    }

    private static SupplierResponse Map(Supplier s) => new(
        s.SupplierId,
        s.SupplierName,
        s.PhoneNumber,
        s.Email,
        s.Address,
        s.IsActive,
        s.CreatedAt);
}
