using System.Data;
using Microsoft.EntityFrameworkCore;
using PharmaCare.API.Data;
using PharmaCare.API.DTOs;
using PharmaCare.API.Entities;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Services;

public sealed class StockAdjustmentService : IStockAdjustmentService
{
    private readonly PharmacyDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IStockMovementService _stockMovements;
    private readonly IAuditService _audit;

    public StockAdjustmentService(
        PharmacyDbContext db,
        ICurrentUserService currentUser,
        IStockMovementService stockMovements,
        IAuditService audit)
    {
        _db = db;
        _currentUser = currentUser;
        _stockMovements = stockMovements;
        _audit = audit;
    }

    public async Task<StockAdjustmentResponse> CreateAsync(
        CreateStockAdjustmentRequest request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId
            ?? throw new UnauthorizedAccessException(
                "An authenticated user is required.");

        if (request.Details == null || request.Details.Count == 0)
            throw new ArgumentException(
                "At least one adjustment detail is required.");

        var adjustmentType = request.AdjustmentType.Trim();
        var reason = request.Reason.Trim();

        var allowedTypes = new[]
        {
            "Damage",
            "Expiry",
            "Loss",
            "Correction"
        };

        adjustmentType = allowedTypes.FirstOrDefault(
            x => string.Equals(
                x,
                adjustmentType,
                StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException(
                "Adjustment type must be Damage, Expiry, Loss, or Correction.");

        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 250)
            throw new ArgumentException(
                "A valid adjustment reason is required (maximum 250 characters).");

        if (request.Details.Any(x => x.BatchId <= 0 || x.QuantityChange == 0))
            throw new ArgumentException(
                "Every detail must have a valid BatchId and a nonzero QuantityChange.");

        if (request.Details.GroupBy(x => x.BatchId).Any(g => g.Count() > 1))
            throw new ArgumentException(
                "A batch can only appear once in an adjustment.");

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        try
        {
            var batchIds = request.Details.Select(x => x.BatchId).ToList();

            var batches = await _db.MedicineBatches
                .Where(x => batchIds.Contains(x.BatchId))
                .ToDictionaryAsync(x => x.BatchId, cancellationToken);

            if (batches.Count != batchIds.Count)
                throw new KeyNotFoundException(
                    "One or more medicine batches were not found.");

            foreach (var line in request.Details)
            {
                var newQuantity =
                    (long)batches[line.BatchId].RemainingQuantity
                    + line.QuantityChange;

                if (newQuantity < 0)
                    throw new InvalidOperationException(
                        $"Insufficient stock for batch {batches[line.BatchId].BatchNumber}.");

                if (newQuantity > int.MaxValue)
                    throw new InvalidOperationException(
                        "The resulting stock quantity is too large.");
            }

            var adjustment = new StockAdjustment
            {
                PerformedBy = userId,
                AdjustmentDate = AppClock.Now,
                AdjustmentType = adjustmentType,
                Reason = reason
            };

            foreach (var line in request.Details)
            {
                batches[line.BatchId].RemainingQuantity += line.QuantityChange;

                adjustment.Details.Add(new StockAdjustmentDetail
                {
                    BatchId = line.BatchId,
                    QuantityChange = line.QuantityChange
                });
            }

            _db.StockAdjustments.Add(adjustment);

            await _db.SaveChangesAsync(cancellationToken);

            foreach (var detail in adjustment.Details)
            {
                var movementType =
                    detail.QuantityChange < 0 &&
                    adjustmentType is "Damage" or "Expiry" or "Loss"
                        ? "WriteOff"
                        : "Adjustment";

                _stockMovements.StageMovement(
                    batchId: detail.BatchId,
                    userId: userId,
                    movementType: movementType,
                    quantityChange: detail.QuantityChange,
                    stockAdjustmentDetailId: detail.AdjustmentDetailId,
                    notes: reason);
            }

            await _db.SaveChangesAsync(cancellationToken);

            await _audit.LogAsync(
                userId,
                "STOCK_ADJUST",
                "StockAdjustments",
                adjustment.AdjustmentId.ToString(),
                null,
                new
                {
                    adjustment.AdjustmentType,
                    adjustment.Reason,
                    Details = adjustment.Details.Select(x => new
                    {
                        x.BatchId,
                        x.QuantityChange
                    })
                },
                cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return await GetByIdAsync(
                adjustment.AdjustmentId,
                cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<IReadOnlyList<StockAdjustmentResponse>> GetHistoryAsync(
        CancellationToken cancellationToken)
    {
        var adjustments = await _db.StockAdjustments
            .AsNoTracking()
            .Include(x => x.PerformedByUser)
            .Include(x => x.Details)
                .ThenInclude(x => x.Batch)
            .OrderByDescending(x => x.AdjustmentDate)
            .ToListAsync(cancellationToken);

        return adjustments.Select(MapToResponse).ToList();
    }

    private async Task<StockAdjustmentResponse> GetByIdAsync(
        int adjustmentId,
        CancellationToken cancellationToken)
    {
        var adjustment = await _db.StockAdjustments
            .AsNoTracking()
            .Include(x => x.PerformedByUser)
            .Include(x => x.Details)
                .ThenInclude(x => x.Batch)
            .FirstOrDefaultAsync(
                x => x.AdjustmentId == adjustmentId,
                cancellationToken)
            ?? throw new KeyNotFoundException(
                "Stock adjustment was not found.");

        return MapToResponse(adjustment);
    }

    private static StockAdjustmentResponse MapToResponse(
        StockAdjustment adjustment)
    {
        return new StockAdjustmentResponse(
            adjustment.AdjustmentId,
            adjustment.PerformedBy,
            adjustment.PerformedByUser.FullName,
            adjustment.AdjustmentDate,
            adjustment.AdjustmentType,
            adjustment.Reason,
            adjustment.Details.Select(detail =>
                new StockAdjustmentDetailResponse(
                    detail.AdjustmentDetailId,
                    detail.BatchId,
                    detail.Batch.BatchNumber,
                    detail.QuantityChange))
                .ToList());
    }
}
