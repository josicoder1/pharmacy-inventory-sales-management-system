using Microsoft.EntityFrameworkCore;
using PharmaCare.API.Data;
using PharmaCare.API.DTOs.StockControl;
using PharmaCare.API.Entities;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Services;

public class MovementHistoryService : IMovementHistoryService
{
    private readonly PharmacyDbContext _db;
    public MovementHistoryService(PharmacyDbContext db) => _db = db;

    private static string Label(string type) => type switch
    {
        "Receipt" => "Received",
        "Sale" => "Sold",
        "Adjustment" or "WriteOff" => "Adjusted",
        "Cancellation" => "Cancelled",
        "Return" => "Returned",
        _ => type
    };

    public async Task<MovementHistoryResponse> GetByMedicineAsync(
        int medicineId, DateOnly? fromDate, DateOnly? toDate, CancellationToken ct = default)
    {
        var medicineName = await _db.Set<Medicine>().AsNoTracking()
            .Where(m => m.MedicineId == medicineId).Select(m => m.MedicineName).FirstOrDefaultAsync(ct)
            ?? throw new KeyNotFoundException($"Medicine {medicineId} was not found.");

        if (fromDate.HasValue && toDate.HasValue && fromDate > toDate)
            throw new ArgumentException("fromDate must not be after toDate.");

        var q = from mv in _db.Set<StockMovement>().AsNoTracking()
                join b in _db.Set<MedicineBatch>().AsNoTracking() on mv.BatchId equals b.BatchId
                where b.MedicineId == medicineId
                select new { mv, b.BatchNumber };

        if (fromDate.HasValue)
        {
            var f = fromDate.Value.ToDateTime(TimeOnly.MinValue);
            q = q.Where(x => x.mv.MovementDate >= f);
        }
        if (toDate.HasValue)
        {
            var t = toDate.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            q = q.Where(x => x.mv.MovementDate < t);
        }

        var rows = await q.OrderByDescending(x => x.mv.MovementDate)
            .ThenByDescending(x => x.mv.MovementId).ToListAsync(ct);

        var userIds = rows.Select(x => (int?)x.mv.UserId).Where(u => u != null)
            .Select(u => u!.Value).Distinct().ToList();
        var users = userIds.Count == 0
            ? new Dictionary<int, string>()
            : await _db.Set<User>().AsNoTracking().Where(u => userIds.Contains(u.UserId))
                .ToDictionaryAsync(u => u.UserId, u => u.Username, ct);

        var current = await _db.Set<MedicineBatch>().AsNoTracking()
            .Where(b => b.MedicineId == medicineId).SumAsync(b => (int?)b.RemainingQuantity, ct) ?? 0;

        var lines = rows.Select(x =>
        {
            int? uid = x.mv.UserId;
            return new StockMovementLineResponse(
                x.mv.MovementId, x.mv.MovementDate, x.mv.MovementType, Label(x.mv.MovementType),
                x.mv.QuantityChange, x.mv.BatchId, x.BatchNumber, uid,
                uid.HasValue && users.TryGetValue(uid.Value, out var name) ? name : null,
                x.mv.Notes);
        }).ToList();

        return new MovementHistoryResponse(medicineId, medicineName, fromDate, toDate, current, lines);
    }
}
