using System.Data;
using Microsoft.EntityFrameworkCore;
using PharmaCare.API.Data;
using PharmaCare.API.DTOs.Returns;
using PharmaCare.API.Entities;
using PharmaCare.API.Exceptions;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Services;

public sealed class ReturnService(
    PharmacyDbContext db,
    ICurrentUserService currentUser,
    IStockMovementService stockMovements,
    IAuditService? audit = null) : IReturnService
{
    private readonly PharmacyDbContext _db = db;
    private readonly ICurrentUserService _currentUser = currentUser;
    private readonly IStockMovementService _stockMovements = stockMovements;
    private readonly IAuditService? _audit = audit;

    public async Task<ReturnableSaleResponse> GetReturnableByReceiptAsync(
        string receiptNumber,
        CancellationToken cancellationToken)
    {
        if (_currentUser.RoleName is not ("Administrator" or "Pharmacist"))
            throw new ForbiddenAccessException("Only a Pharmacist or Administrator can process returns.");

        if (string.IsNullOrWhiteSpace(receiptNumber))
            throw new ArgumentException("Receipt number is required.", nameof(receiptNumber));

        var trimmedReceipt = receiptNumber.Trim();
        var sale = await _db.Sales.AsNoTracking()
            .Include(s => s.Details)
                .ThenInclude(d => d.Medicine)
            .Include(s => s.Returns)
                .ThenInclude(r => r.Details)
            .SingleOrDefaultAsync(s => s.ReceiptNumber == trimmedReceipt, cancellationToken)
            ?? throw new KeyNotFoundException($"Sale with receipt '{trimmedReceipt}' was not found.");

        var returnedByDetail = sale.Returns
            .SelectMany(r => r.Details)
            .GroupBy(d => d.SaleDetailId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.QuantityReturned));

        var (isEligible, eligibilityReason) = EvaluateEligibility(sale);

        var items = sale.Details
            .OrderBy(d => d.SaleDetailId)
            .Select(d =>
            {
                var alreadyReturned = returnedByDetail.GetValueOrDefault(d.SaleDetailId, 0);
                var returnable = Math.Max(0, d.Quantity - alreadyReturned);
                return new ReturnableItemResponse(
                    d.SaleDetailId,
                    d.MedicineId,
                    d.Medicine.MedicineName,
                    d.Medicine.Strength,
                    d.Medicine.DosageForm,
                    d.UnitPrice,
                    d.Quantity,
                    alreadyReturned,
                    isEligible ? returnable : 0);
            })
            .ToList();

        return new ReturnableSaleResponse(
            sale.SaleId,
            sale.ReceiptNumber,
            sale.SaleDate,
            sale.Status,
            isEligible,
            eligibilityReason,
            items);
    }

    public async Task<ReturnResponse> CreateAsync(
        CreateReturnRequest request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId
            ?? throw new UnauthorizedAccessException("An authenticated user is required.");

        if (_currentUser.RoleName is not ("Administrator" or "Pharmacist"))
            throw new ForbiddenAccessException("Only a Pharmacist or Administrator can process returns.");

        if (string.IsNullOrWhiteSpace(request.ReturnReason))
            throw new ArgumentException("A return reason is required.");

        if (request.Items.Count == 0 || request.Items.Any(i => i.QuantityReturned < 1))
            throw new ArgumentException("At least one return item with a positive quantity is required.");

        if (request.Items.Any(i => !i.IsUnopenedConfirmed))
            throw new ArgumentException("All returned items must have unopened packaging confirmed (IsUnopenedConfirmed = true).");

        if (request.Items.GroupBy(i => i.SaleDetailId).Any(g => g.Count() > 1))
            throw new ArgumentException("Duplicate sale detail lines are not allowed in a single return request.");

        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var sale = await _db.Sales
            .Include(s => s.Details)
                .ThenInclude(d => d.Medicine)
            .Include(s => s.Details)
                .ThenInclude(d => d.BatchAllocations)
                    .ThenInclude(a => a.Batch)
            .Include(s => s.Returns)
                .ThenInclude(r => r.Details)
            .SingleOrDefaultAsync(s => s.SaleId == request.SaleId, cancellationToken)
            ?? throw new KeyNotFoundException("Sale was not found.");

        var (isEligible, eligibilityReason) = EvaluateEligibility(sale);
        if (!isEligible)
            throw new InvalidOperationException(eligibilityReason ?? "Sale is not eligible for return.");

        var priorReturnedByDetail = sale.Returns
            .SelectMany(r => r.Details)
            .GroupBy(d => d.SaleDetailId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.QuantityReturned));

        var priorReturnedByDetailBatch = sale.Returns
            .SelectMany(r => r.Details)
            .GroupBy(d => (d.SaleDetailId, d.BatchId))
            .ToDictionary(g => g.Key, g => g.Sum(x => x.QuantityReturned));

        var detailsById = sale.Details.ToDictionary(d => d.SaleDetailId);
        var today = DateOnly.FromDateTime(DateTime.Today);
        var returnNumber = $"RET-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..31];

        var customerReturn = new CustomerReturn
        {
            SaleId = sale.SaleId,
            ProcessedBy = userId,
            ReturnNumber = returnNumber,
            ReturnReason = request.ReturnReason.Trim(),
            ReturnDate = DateTime.UtcNow
        };

        var detailMetadata = new List<(CustomerReturnDetail Detail, int MedicineId, string MedicineName, string BatchNumber)>();

        foreach (var item in request.Items)
        {
            if (!detailsById.TryGetValue(item.SaleDetailId, out var saleDetail))
                throw new ArgumentException($"Sale detail {item.SaleDetailId} does not belong to sale {sale.SaleId}.");

            var alreadyReturned = priorReturnedByDetail.GetValueOrDefault(saleDetail.SaleDetailId, 0);
            var maxReturnable = saleDetail.Quantity - alreadyReturned;
            if (item.QuantityReturned > maxReturnable)
            {
                throw new InvalidOperationException(
                    $"Cannot return {item.QuantityReturned} of {saleDetail.Medicine.MedicineName}; only {maxReturnable} remaining returnable.");
            }

            var remainingToReturn = item.QuantityReturned;
            foreach (var allocation in saleDetail.BatchAllocations.OrderBy(a => a.AllocationId))
            {
                if (remainingToReturn == 0)
                    break;

                var returnedFromBatch = priorReturnedByDetailBatch.GetValueOrDefault((saleDetail.SaleDetailId, allocation.BatchId), 0);
                var availableInAllocation = allocation.QuantityAllocated - returnedFromBatch;
                if (availableInAllocation <= 0)
                    continue;

                var qty = Math.Min(availableInAllocation, remainingToReturn);
                remainingToReturn -= qty;

                var isUnexpired = allocation.Batch.ExpiryDate > today;
                var restockedQty = isUnexpired ? qty : 0;
                var writeOffQty = isUnexpired ? 0 : qty;

                if (isUnexpired)
                    allocation.Batch.RemainingQuantity += restockedQty;

                var refundAmount = Math.Round(qty * saleDetail.UnitPrice, 2, MidpointRounding.AwayFromZero);

                var retDetail = new CustomerReturnDetail
                {
                    SaleDetailId = saleDetail.SaleDetailId,
                    BatchId = allocation.BatchId,
                    QuantityReturned = qty,
                    UnitPrice = saleDetail.UnitPrice,
                    RefundAmount = refundAmount,
                    IsUnopenedConfirmed = true,
                    RestockedQuantity = restockedQty,
                    WriteOffQuantity = writeOffQty
                };

                customerReturn.Details.Add(retDetail);
                detailMetadata.Add((retDetail, saleDetail.MedicineId, saleDetail.Medicine.MedicineName, allocation.Batch.BatchNumber));
            }

            if (remainingToReturn > 0)
                throw new InvalidOperationException($"Unable to match return quantity to original batch allocations for sale detail {saleDetail.SaleDetailId}.");
        }

        customerReturn.TotalRefund = Math.Round(
            customerReturn.Details.Sum(d => d.RefundAmount),
            2,
            MidpointRounding.AwayFromZero);

        _db.CustomerReturns.Add(customerReturn);
        await _db.SaveChangesAsync(cancellationToken);

        foreach (var (detail, _, _, _) in detailMetadata)
        {
            if (detail.RestockedQuantity > 0)
            {
                _stockMovements.StageMovement(
                    detail.BatchId,
                    userId,
                    "Return",
                    detail.RestockedQuantity,
                    customerReturnDetailId: detail.ReturnDetailId,
                    notes: $"Customer return {customerReturn.ReturnNumber}");
            }
        }

        await _db.SaveChangesAsync(cancellationToken);

        if (_audit is not null)
        {
            await _audit.LogAsync(
                userId,
                "RETURN",
                "CustomerReturns",
                customerReturn.ReturnId.ToString(),
                null,
                new
                {
                    customerReturn.ReturnNumber,
                    customerReturn.SaleId,
                    sale.ReceiptNumber,
                    customerReturn.TotalRefund,
                    customerReturn.ReturnReason
                },
                cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);

        return new ReturnResponse(
            customerReturn.ReturnId,
            customerReturn.SaleId,
            sale.ReceiptNumber,
            customerReturn.ReturnNumber,
            customerReturn.ReturnReason,
            customerReturn.ReturnDate,
            customerReturn.ProcessedBy,
            customerReturn.TotalRefund,
            detailMetadata.ConvertAll(m => new ReturnDetailLineResponse(
                m.Detail.ReturnDetailId,
                m.Detail.SaleDetailId,
                m.MedicineId,
                m.MedicineName,
                m.Detail.BatchId,
                m.BatchNumber,
                m.Detail.QuantityReturned,
                m.Detail.UnitPrice,
                m.Detail.RefundAmount,
                m.Detail.IsUnopenedConfirmed,
                m.Detail.RestockedQuantity,
                m.Detail.WriteOffQuantity)));
    }

    private static (bool IsEligible, string? Reason) EvaluateEligibility(Sale sale)
    {
        if (sale.Status != "Completed")
            return (false, "Only completed sales can be returned.");

        if (DateTime.UtcNow.Date > sale.SaleDate.Date.AddDays(7))
            return (false, "Returns are only allowed within 7 days of the sale date.");

        return (true, null);
    }
}
