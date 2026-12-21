using Microsoft.EntityFrameworkCore;
using PharmaCare.API.Data;
using PharmaCare.API.DTOs.StockControl;
using PharmaCare.API.Entities;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Services;

public class AlertService : IAlertService
{
    private readonly PharmacyDbContext _db;
    private readonly ISettingsService _settings;

    public AlertService(PharmacyDbContext db, ISettingsService settings)
    {
        _db = db; _settings = settings;
    }

    public async Task<LowStockAlertResponse> GetLowStockAsync(CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(AppClock.Now);

        var available = await _db.Set<MedicineBatch>().AsNoTracking()
            .Where(b => b.ExpiryDate > today)
            .GroupBy(b => b.MedicineId)
            .Select(g => new { MedicineId = g.Key, Qty = g.Sum(b => b.RemainingQuantity) })
            .ToDictionaryAsync(x => x.MedicineId, x => x.Qty, ct);

        var medicines = await _db.Set<Medicine>().AsNoTracking()
            .Select(m => new { m.MedicineId, m.MedicineName, m.ReorderLevel }).ToListAsync(ct);

        var items = medicines
            .Select(m =>
            {
                var qty = available.GetValueOrDefault(m.MedicineId, 0);
                return new { m, qty };
            })
            .Where(x => x.qty <= x.m.ReorderLevel)
            .Select(x => new LowStockItemResponse(
                x.m.MedicineId, x.m.MedicineName, x.qty, x.m.ReorderLevel,
                Math.Max(x.m.ReorderLevel * 2 - x.qty, 1)))
            .OrderBy(i => i.AvailableQuantity).ThenBy(i => i.MedicineName)
            .ToList();

        return new LowStockAlertResponse(AppClock.Now, items.Count, items,
            items.Count == 0 ? "No medicines are at or below their reorder level." : null);
    }

    public async Task<ExpiryAlertResponse> GetExpiryAsync(CancellationToken ct = default)
    {
        var settings = await _settings.GetSettingsAsync();
        var days = settings.NearExpiryDays;
        var today = DateOnly.FromDateTime(AppClock.Now);
        var limit = today.AddDays(days);

        var rows = await (
            from b in _db.Set<MedicineBatch>().AsNoTracking()
            join m in _db.Set<Medicine>().AsNoTracking() on b.MedicineId equals m.MedicineId
            where b.RemainingQuantity > 0 && b.ExpiryDate <= limit
            orderby b.ExpiryDate, m.MedicineName
            select new { b.BatchId, m.MedicineId, m.MedicineName, b.BatchNumber, b.ExpiryDate, b.RemainingQuantity }
        ).ToListAsync(ct);

        var items = rows.Select(r => new ExpiryAlertItemResponse(
            r.BatchId, r.MedicineId, r.MedicineName, r.BatchNumber, r.ExpiryDate, r.RemainingQuantity,
            r.ExpiryDate.DayNumber - today.DayNumber,
            r.ExpiryDate <= today ? "Expired" : "Near expiry")).ToList();

        var expired = items.Count(i => i.Status == "Expired");
        return new ExpiryAlertResponse(AppClock.Now, days, expired, items.Count - expired, items,
            items.Count == 0 ? "No expired or near-expiry batches." : null);
    }
}
