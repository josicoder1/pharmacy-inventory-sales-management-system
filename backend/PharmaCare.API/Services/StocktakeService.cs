using Microsoft.EntityFrameworkCore;
using PharmaCare.API.Data;
using PharmaCare.API.DTOs.StockControl;
using PharmaCare.API.Entities;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Services;

public class StocktakeService : IStocktakeService
{
    private readonly PharmacyDbContext _db;
    private readonly ICurrentUserService _current;
    private readonly IAuditService _audit;
    private readonly IStockMovementService _movements;

    public StocktakeService(PharmacyDbContext db, ICurrentUserService current,
        IAuditService audit, IStockMovementService movements)
    {
        _db = db; _current = current; _audit = audit; _movements = movements;
    }

    private int RequireUser() =>
        _current.UserId ?? throw new UnauthorizedAccessException("User is not authenticated.");

    public async Task<StocktakeResponse> CreateAsync(CancellationToken ct = default)
    {
        var userId = RequireUser();
        var batches = await _db.Set<MedicineBatch>().AsNoTracking()
            .Select(b => new { b.BatchId, b.RemainingQuantity }).ToListAsync(ct);
        if (batches.Count == 0)
            throw new InvalidOperationException("There are no batches to count.");

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var stocktake = new Stocktake { StocktakeDate = AppClock.Now, Status = "Draft", PerformedBy = userId };
        _db.Set<Stocktake>().Add(stocktake);
        await _db.SaveChangesAsync(ct);

        foreach (var b in batches)
        {
            _db.Set<StocktakeDetail>().Add(new StocktakeDetail
            {
                StocktakeId = stocktake.StocktakeId,
                BatchId = b.BatchId,
                SystemQuantity = b.RemainingQuantity
            });
        }
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return await BuildAsync(stocktake.StocktakeId, ct);
    }

    public async Task<List<StocktakeSummaryResponse>> GetAllAsync(CancellationToken ct = default)
    {
        return await _db.Set<Stocktake>().AsNoTracking()
            .OrderByDescending(s => s.StocktakeId)
            .Select(s => new StocktakeSummaryResponse(
                s.StocktakeId, s.StocktakeDate, s.Status, s.PostedAt,
                _db.Set<StocktakeDetail>().Count(d => d.StocktakeId == s.StocktakeId),
                _db.Set<StocktakeDetail>().Count(d => d.StocktakeId == s.StocktakeId && d.CountedQuantity != null)))
            .ToListAsync(ct);
    }

    public Task<StocktakeResponse> GetByIdAsync(int id, CancellationToken ct = default) => BuildAsync(id, ct);

    public async Task<StocktakeResponse> SaveCountsAsync(int id, SaveStocktakeCountsRequest request, CancellationToken ct = default)
    {
        var stocktake = await _db.Set<Stocktake>().FirstOrDefaultAsync(s => s.StocktakeId == id, ct)
            ?? throw new KeyNotFoundException($"Stocktake {id} was not found.");
        if (stocktake.Status != "Draft")
            throw new InvalidOperationException("Counts can only be changed while the stocktake is Draft.");

        var details = await _db.Set<StocktakeDetail>().Where(d => d.StocktakeId == id).ToListAsync(ct);
        foreach (var line in request.Lines)
        {
            if (line.CountedQuantity < 0)
                throw new ArgumentException("Counted quantity cannot be negative.");
            var detail = details.FirstOrDefault(d => d.StocktakeDetailId == line.StocktakeDetailId)
                ?? throw new ArgumentException($"Line {line.StocktakeDetailId} does not belong to stocktake {id}.");
            detail.CountedQuantity = line.CountedQuantity;
        }
        await _db.SaveChangesAsync(ct);
        return await BuildAsync(id, ct);
    }

    public async Task<StocktakeResponse> PostAsync(int id, CancellationToken ct = default)
    {
        var userId = RequireUser();
        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var stocktake = await _db.Set<Stocktake>().FirstOrDefaultAsync(s => s.StocktakeId == id, ct)
            ?? throw new KeyNotFoundException($"Stocktake {id} was not found.");
        if (stocktake.Status != "Draft")
            throw new InvalidOperationException("Only a Draft stocktake can be posted.");

        var details = await _db.Set<StocktakeDetail>().Where(d => d.StocktakeId == id).ToListAsync(ct);
        if (details.Count == 0)
            throw new InvalidOperationException("The stocktake has no lines.");
        if (details.Any(d => d.CountedQuantity == null))
            throw new InvalidOperationException("Every line must be counted before posting.");

        var batchIds = details.Select(d => d.BatchId).ToList();
        var batches = await _db.Set<MedicineBatch>().Where(b => batchIds.Contains(b.BatchId))
            .ToDictionaryAsync(b => b.BatchId, ct);

        var adjustment = new StockAdjustment
        {
            AdjustmentDate = AppClock.Now,
            AdjustmentType = "Stocktake",
            Reason = "Stocktake",
            PerformedBy = userId,
            StocktakeId = id
        };
        _db.Set<StockAdjustment>().Add(adjustment);
        await _db.SaveChangesAsync(ct);

        var changes = new List<(StockAdjustmentDetail Detail, int BatchId, int Change)>();
        foreach (var d in details)
        {
            var batch = batches[d.BatchId];
            var counted = d.CountedQuantity!.Value;
            var change = counted - batch.RemainingQuantity;
            if (change == 0) continue;

            var ad = new StockAdjustmentDetail
            {
                AdjustmentId = adjustment.AdjustmentId,
                BatchId = batch.BatchId,
                QuantityChange = change
            };
            _db.Set<StockAdjustmentDetail>().Add(ad);
            batch.RemainingQuantity = counted;
            changes.Add((ad, batch.BatchId, change));
        }
        await _db.SaveChangesAsync(ct); // generates the detail ids

        foreach (var c in changes)
        {
            _movements.StageMovement(c.BatchId, userId, "Adjustment", c.Change,
                null, null, null, null, c.Detail.AdjustmentDetailId, $"Stocktake #{id}");
        }

        stocktake.Status = "Posted";
        stocktake.PostedAt = AppClock.Now;

        await _audit.LogAsync(userId, "STOCK_ADJUST", "StockAdjustments",
            adjustment.AdjustmentId.ToString(), null,
            new { StocktakeId = id, AdjustedBatches = changes.Count }, ct);

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return await BuildAsync(id, ct);
    }

    private async Task<StocktakeResponse> BuildAsync(int id, CancellationToken ct)
    {
        var st = await _db.Set<Stocktake>().AsNoTracking().FirstOrDefaultAsync(s => s.StocktakeId == id, ct)
            ?? throw new KeyNotFoundException($"Stocktake {id} was not found.");

        var lines = await (
            from d in _db.Set<StocktakeDetail>().AsNoTracking()
            where d.StocktakeId == id
            join b in _db.Set<MedicineBatch>().AsNoTracking() on d.BatchId equals b.BatchId
            join m in _db.Set<Medicine>().AsNoTracking() on b.MedicineId equals m.MedicineId
            orderby m.MedicineName, b.ExpiryDate
            select new StocktakeLineResponse(
                d.StocktakeDetailId, b.BatchId, m.MedicineId, m.MedicineName, b.BatchNumber, b.ExpiryDate,
                d.SystemQuantity, d.CountedQuantity, d.CountedQuantity - d.SystemQuantity)
        ).ToListAsync(ct);

        return new StocktakeResponse(st.StocktakeId, st.StocktakeDate, st.Status, st.PostedAt,
            lines.Count, lines.Count(l => l.CountedQuantity != null), lines);
    }
}
