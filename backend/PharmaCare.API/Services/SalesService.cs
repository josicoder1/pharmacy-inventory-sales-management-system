using System.Data;
using Microsoft.EntityFrameworkCore;
using PharmaCare.API.Data;
using PharmaCare.API.DTOs;
using PharmaCare.API.Entities;
using PharmaCare.API.Exceptions;
using PharmaCare.API.Helpers;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Services;

public sealed class SalesService(
    PharmacyDbContext db,
    ICurrentUserService currentUser,
    ISettingsService settings,
    IStockMovementService stockMovements,
    IAuditService? audit = null) : ISalesService
{
    private readonly PharmacyDbContext _db = db;
    private readonly ICurrentUserService _currentUser = currentUser;
    private readonly ISettingsService _settings = settings;
    private readonly IStockMovementService _stockMovements = stockMovements;
    private readonly IAuditService? _audit = audit;

    public async Task<SaleResponse> CreateAsync(CreateSaleRequest request, CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId
            ?? throw new UnauthorizedAccessException("An authenticated user is required.");
        var role = _currentUser.RoleName;
        ValidatePayment(request);

        if (request.DiscountPercent is < 0m or > 100m)
            throw new ArgumentException("Discount percent must be between 0 and 100.");

        var cartPrescriptionRef = string.IsNullOrWhiteSpace(request.PrescriptionReferenceNumber)
            ? null
            : request.PrescriptionReferenceNumber.Trim();

        var lines = request.Items
            .GroupBy(x => new
            {
                x.MedicineId,
                PrescriptionReferenceNumber = string.IsNullOrWhiteSpace(x.PrescriptionReferenceNumber)
                    ? cartPrescriptionRef
                    : x.PrescriptionReferenceNumber.Trim()
            })
            .Select(x => new { x.Key.MedicineId, x.Key.PrescriptionReferenceNumber, Quantity = x.Sum(y => y.Quantity) })
            .ToList();

        if (lines.GroupBy(x => x.MedicineId).Any(x => x.Select(y => y.PrescriptionReferenceNumber).Distinct().Count() > 1))
            throw new ArgumentException("Use one prescription reference per medicine in a sale.");

        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var medicineIds = lines.Select(x => x.MedicineId).Distinct().ToList();
        var medicines = await _db.Medicines
            .Where(x => medicineIds.Contains(x.MedicineId) && x.IsActive)
            .ToDictionaryAsync(x => x.MedicineId, cancellationToken);
        if (medicines.Count != medicineIds.Count)
            throw new ArgumentException("One or more medicines do not exist or are inactive.");

        foreach (var line in lines)
        {
            if (medicines[line.MedicineId].IsPrescriptionOnly &&
                string.IsNullOrWhiteSpace(line.PrescriptionReferenceNumber))
            {
                throw new ArgumentException($"A prescription reference is required for {medicines[line.MedicineId].MedicineName}.");
            }
        }

        var settings = await _settings.GetSettingsAsync(cancellationToken);
        var subtotal = lines.Sum(line => RoundMoney(medicines[line.MedicineId].SellingPrice * line.Quantity));
        var discountAmount = RoundMoney(subtotal * request.DiscountPercent / 100m);
        var discountedSubtotal = subtotal - discountAmount;
        var vatAmount = RoundMoney(discountedSubtotal * settings.VATRate / 100m);
        var grandTotal = discountedSubtotal + vatAmount;

        int? discountApprovedBy = null;
        string? discountReason = null;
        if (request.DiscountPercent > settings.MaxCashierDiscount)
        {
            if (role == "Cashier")
            {
                if (string.IsNullOrWhiteSpace(request.ApproverUsername) || string.IsNullOrWhiteSpace(request.ApproverPassword))
                    throw new ForbiddenAccessException("The requested discount exceeds the cashier limit and requires Pharmacist or Administrator approval.");

                if (string.IsNullOrWhiteSpace(request.DiscountReason))
                    throw new ArgumentException("A reason is required for a discount above the cashier limit.");

                var approverUsername = request.ApproverUsername.Trim();
                var approver = await _db.Users
                    .Include(u => u.Role)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(u => u.Username == approverUsername, cancellationToken);

                if (approver is null || !PasswordHasher.Verify(request.ApproverPassword, approver.PasswordHash))
                    throw new UnauthorizedAccessException("Invalid approver username or password.");

                if (!approver.IsActive)
                    throw new ForbiddenAccessException("Approver account is inactive.");

                if (approver.Role.RoleName is not ("Administrator" or "Pharmacist"))
                    throw new ForbiddenAccessException("Only a Pharmacist or Administrator can approve this discount.");

                discountApprovedBy = approver.UserId;
                discountReason = request.DiscountReason.Trim();
            }
            else if (role is "Administrator" or "Pharmacist")
            {
                if (string.IsNullOrWhiteSpace(request.DiscountReason))
                    throw new ArgumentException("A reason is required for a discount above the cashier limit.");

                discountApprovedBy = userId;
                discountReason = request.DiscountReason.Trim();
            }
            else
            {
                throw new ForbiddenAccessException("Only a Pharmacist or Administrator can approve this discount.");
            }
        }

        if (request.AmountReceived < grandTotal)
            throw new ArgumentException("Amount received must be at least the sale total.");

        var sale = new Sale
        {
            UserId = userId,
            ReceiptNumber = $"PC-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}",
            SaleDate = DateTime.UtcNow,
            Subtotal = subtotal,
            DiscountPercent = request.DiscountPercent,
            DiscountAmount = discountAmount,
            DiscountApprovedBy = discountApprovedBy,
            DiscountReason = discountReason,
            VATRate = settings.VATRate,
            VATAmount = vatAmount,
            GrandTotal = grandTotal,
            Status = "Completed"
        };

        foreach (var line in lines)
        {
            var medicine = medicines[line.MedicineId];
            sale.Details.Add(new SaleDetail
            {
                MedicineId = line.MedicineId,
                Quantity = line.Quantity,
                UnitPrice = medicine.SellingPrice,
                LineTotal = RoundMoney(medicine.SellingPrice * line.Quantity),
                PrescriptionReferenceNumber = line.PrescriptionReferenceNumber
            });
        }

        var change = request.PaymentMethod == "Cash"
            ? RoundMoney(request.AmountReceived - grandTotal)
            : 0m;
        sale.Payment = new SalePayment
        {
            PaymentMethod = request.PaymentMethod,
            AmountReceived = request.AmountReceived,
            ChangeAmount = change,
            PaymentReference = request.PaymentReference?.Trim(),
            PaymentDate = DateTime.UtcNow
        };
        _db.Sales.Add(sale);
        await _db.SaveChangesAsync(cancellationToken);

        var today = DateOnly.FromDateTime(DateTime.Today);
        foreach (var detail in sale.Details)
        {
            var remainingToAllocate = detail.Quantity;
            var batches = await _db.MedicineBatches
                .Where(x => x.MedicineId == detail.MedicineId &&
                            x.ExpiryDate > today &&
                            x.RemainingQuantity > 0)
                .OrderBy(x => x.ExpiryDate)
                .ThenBy(x => x.BatchId)
                .ToListAsync(cancellationToken);

            foreach (var batch in batches)
            {
                if (remainingToAllocate == 0)
                    break;

                var allocated = Math.Min(batch.RemainingQuantity, remainingToAllocate);
                batch.RemainingQuantity -= allocated;
                remainingToAllocate -= allocated;

                var allocation = new SaleBatchAllocation
                {
                    SaleDetailId = detail.SaleDetailId,
                    BatchId = batch.BatchId,
                    QuantityAllocated = allocated
                };
                _db.SaleBatchAllocations.Add(allocation);
                await _db.SaveChangesAsync(cancellationToken);
                _stockMovements.StageMovement(
                    batch.BatchId,
                    userId,
                    "Sale",
                    -allocated,
                    saleBatchAllocationId: allocation.AllocationId);
            }

            if (remainingToAllocate > 0)
                throw new InvalidOperationException($"Insufficient unexpired stock for medicine {detail.MedicineId}.");
        }

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        var payment = sale.Payment
            ?? throw new InvalidOperationException("The sale has no payment record.");

        return new SaleResponse(
            sale.SaleId,
            sale.ReceiptNumber,
            sale.SaleDate,
            sale.Subtotal,
            sale.DiscountPercent,
            sale.DiscountAmount,
            sale.VATRate,
            sale.VATAmount,
            sale.GrandTotal,
            payment.PaymentMethod,
            payment.AmountReceived,
            payment.ChangeAmount);
    }

    public async Task<SaleReceiptResponse> GetReceiptAsync(
        int saleId,
        bool reprint,
        CancellationToken cancellationToken)
    {
        var sale = await _db.Sales.AsNoTracking()
            .Include(x => x.User)
            .Include(x => x.Details)
                .ThenInclude(x => x.Medicine)
            .Include(x => x.Payment)
            .SingleOrDefaultAsync(x => x.SaleId == saleId, cancellationToken)
            ?? throw new KeyNotFoundException("Sale was not found.");

        if (_currentUser.RoleName == "Cashier")
        {
            var userId = _currentUser.UserId
                ?? throw new UnauthorizedAccessException("Authenticated user identity is missing.");
            if (sale.UserId != userId)
                throw new ForbiddenAccessException("Cashiers can only access their own receipts.");
        }

        var payment = sale.Payment
            ?? throw new InvalidOperationException("The sale has no payment record.");
        var settings = await _settings.GetSettingsAsync(cancellationToken);

        return new SaleReceiptResponse(
            sale.SaleId,
            sale.ReceiptNumber,
            sale.SaleDate,
            settings.ReceiptHeader ?? string.Empty,
            sale.UserId,
            sale.User.FullName,
            sale.Subtotal,
            sale.DiscountPercent,
            sale.DiscountAmount,
            sale.VATRate,
            sale.VATAmount,
            sale.GrandTotal,
            payment.PaymentMethod,
            payment.PaymentReference,
            payment.AmountReceived,
            payment.ChangeAmount,
            reprint,
            [.. sale.Details
                .OrderBy(x => x.SaleDetailId)
                .Select(x => new SaleReceiptItemResponse(
                    x.Medicine.MedicineName,
                    x.Medicine.Strength,
                    x.Medicine.DosageForm,
                    x.Quantity,
                    x.UnitPrice,
                    x.LineTotal))]);
    }

    public async Task<IReadOnlyList<SaleSummaryResponse>> GetAllAsync(
        DateTime? fromDate,
        DateTime? toDate,
        int? cashierUserId,
        string? status,
        string? receiptNumber,
        CancellationToken cancellationToken)
    {
        var query = _db.Sales.AsNoTracking().AsQueryable();

        if (_currentUser.RoleName == "Cashier")
        {
            var userId = _currentUser.UserId
                ?? throw new UnauthorizedAccessException("Authenticated user identity is missing.");
            query = query.Where(x => x.UserId == userId);
        }
        else if (cashierUserId.HasValue)
        {
            query = query.Where(x => x.UserId == cashierUserId.Value);
        }

        if (fromDate.HasValue)
        {
            var start = fromDate.Value.Date;
            query = query.Where(x => x.SaleDate >= start);
        }

        if (toDate.HasValue)
        {
            var endExclusive = toDate.Value.Date.AddDays(1);
            query = query.Where(x => x.SaleDate < endExclusive);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            var trimmedStatus = status.Trim();
            query = query.Where(x => x.Status == trimmedStatus);
        }

        if (!string.IsNullOrWhiteSpace(receiptNumber))
        {
            var trimmedReceipt = receiptNumber.Trim();
            query = query.Where(x => x.ReceiptNumber.Contains(trimmedReceipt));
        }

        return await query
            .OrderByDescending(x => x.SaleDate)
            .ThenByDescending(x => x.SaleId)
            .Select(x => new SaleSummaryResponse(
                x.SaleId,
                x.ReceiptNumber,
                x.SaleDate,
                x.UserId,
                x.User.FullName,
                x.Subtotal,
                x.DiscountPercent,
                x.DiscountAmount,
                x.VATAmount,
                x.GrandTotal,
                x.Status,
                x.Payment != null ? x.Payment.PaymentMethod : string.Empty,
                x.Details.Count))
            .ToListAsync(cancellationToken);
    }

    public async Task<SaleDetailFullResponse> GetByIdAsync(int saleId, CancellationToken cancellationToken)
    {
        var sale = await _db.Sales.AsNoTracking()
            .Include(x => x.User)
            .Include(x => x.DiscountApprovedByUser)
            .Include(x => x.Payment)
            .Include(x => x.Cancellation)
                .ThenInclude(c => c!.CancelledByUser)
            .Include(x => x.Details)
                .ThenInclude(d => d.Medicine)
            .Include(x => x.Details)
                .ThenInclude(d => d.BatchAllocations)
                    .ThenInclude(a => a.Batch)
            .Include(x => x.Returns)
                .ThenInclude(r => r.ProcessedByUser)
            .SingleOrDefaultAsync(x => x.SaleId == saleId, cancellationToken)
            ?? throw new KeyNotFoundException("Sale was not found.");

        if (_currentUser.RoleName == "Cashier")
        {
            var userId = _currentUser.UserId
                ?? throw new UnauthorizedAccessException("Authenticated user identity is missing.");
            if (sale.UserId != userId)
                throw new ForbiddenAccessException("Cashiers can only access their own sales.");
        }

        return new SaleDetailFullResponse(
            sale.SaleId,
            sale.ReceiptNumber,
            sale.SaleDate,
            sale.UserId,
            sale.User.FullName,
            sale.Subtotal,
            sale.DiscountPercent,
            sale.DiscountAmount,
            sale.DiscountApprovedBy,
            sale.DiscountApprovedByUser?.FullName,
            sale.DiscountReason,
            sale.VATRate,
            sale.VATAmount,
            sale.GrandTotal,
            sale.Status,
            sale.Payment is null
                ? null
                : new SalePaymentResponse(
                    sale.Payment.PaymentId,
                    sale.Payment.PaymentMethod,
                    sale.Payment.AmountReceived,
                    sale.Payment.ChangeAmount,
                    sale.Payment.PaymentReference,
                    sale.Payment.PaymentDate),
            sale.Cancellation is null
                ? null
                : new SaleCancellationResponse(
                    sale.Cancellation.CancellationId,
                    sale.Cancellation.CancelledBy,
                    sale.Cancellation.CancelledByUser.FullName,
                    sale.Cancellation.CancellationReason,
                    sale.Cancellation.CancellationDate),
            [.. sale.Details
                .OrderBy(d => d.SaleDetailId)
                .Select(d => new SaleDetailLineResponse(
                    d.SaleDetailId,
                    d.MedicineId,
                    d.Medicine.MedicineName,
                    d.Medicine.Strength,
                    d.Medicine.DosageForm,
                    d.Quantity,
                    d.UnitPrice,
                    d.LineTotal,
                    d.PrescriptionReferenceNumber,
                    [.. d.BatchAllocations
                        .OrderBy(a => a.AllocationId)
                        .Select(a => new SaleBatchAllocationResponse(
                            a.AllocationId,
                            a.BatchId,
                            a.Batch.BatchNumber,
                            a.Batch.ExpiryDate,
                            a.QuantityAllocated))]))],
            [.. sale.Returns
                .OrderBy(r => r.ReturnDate)
                .Select(r => new SaleReturnSummaryResponse(
                    r.ReturnId,
                    r.ReturnNumber,
                    r.ReturnDate,
                    r.ProcessedBy,
                    r.ProcessedByUser.FullName,
                    r.ReturnReason,
                    r.TotalRefund))]);
    }

    public async Task<CancelSaleResponse> CancelAsync(
        int saleId,
        CancelSaleRequest request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId
            ?? throw new UnauthorizedAccessException("An authenticated user is required.");
        if (_currentUser.RoleName is not ("Administrator" or "Pharmacist"))
            throw new ForbiddenAccessException("Only a Pharmacist or Administrator can cancel a sale.");

        if (string.IsNullOrWhiteSpace(request.CancellationReason))
            throw new ArgumentException("A cancellation reason is required.");

        var reason = request.CancellationReason.Trim();

        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var sale = await _db.Sales
            .Include(x => x.Details)
                .ThenInclude(d => d.BatchAllocations)
                    .ThenInclude(a => a.Batch)
            .Include(x => x.Returns)
            .SingleOrDefaultAsync(x => x.SaleId == saleId, cancellationToken)
            ?? throw new KeyNotFoundException("Sale was not found.");

        if (sale.Status == "Cancelled")
            throw new InvalidOperationException("This sale has already been cancelled.");

        if (sale.Returns.Count > 0)
            throw new InvalidOperationException("Cannot cancel a sale that already has customer returns.");

        if (sale.SaleDate.Date != DateTime.UtcNow.Date)
            throw new InvalidOperationException("Sales can only be cancelled on the same day they were recorded.");

        var oldStatus = sale.Status;
        sale.Status = "Cancelled";

        var cancellation = new SaleCancellation
        {
            SaleId = sale.SaleId,
            CancelledBy = userId,
            CancellationReason = reason,
            CancellationDate = DateTime.UtcNow
        };
        _db.SaleCancellations.Add(cancellation);
        await _db.SaveChangesAsync(cancellationToken);

        var restoredBatchesCount = 0;
        var restoredTotalQuantity = 0;
        foreach (var detail in sale.Details)
        {
            foreach (var allocation in detail.BatchAllocations)
            {
                allocation.Batch.RemainingQuantity += allocation.QuantityAllocated;
                restoredBatchesCount++;
                restoredTotalQuantity += allocation.QuantityAllocated;

                _stockMovements.StageMovement(
                    allocation.BatchId,
                    userId,
                    "Cancellation",
                    allocation.QuantityAllocated,
                    saleCancellationId: cancellation.CancellationId,
                    notes: $"Restored from cancelled sale {sale.ReceiptNumber}");
            }
        }

        await _db.SaveChangesAsync(cancellationToken);

        if (_audit is not null)
        {
            await _audit.LogAsync(
                userId,
                "CANCEL",
                "Sales",
                sale.SaleId.ToString(),
                new { Status = oldStatus, sale.ReceiptNumber },
                new { sale.Status, CancellationReason = reason, RestoredTotalQuantity = restoredTotalQuantity },
                cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);

        return new CancelSaleResponse(
            sale.SaleId,
            sale.ReceiptNumber,
            sale.Status,
            cancellation.CancellationId,
            cancellation.CancellationReason,
            cancellation.CancellationDate,
            restoredBatchesCount,
            restoredTotalQuantity);
    }

    private static void ValidatePayment(CreateSaleRequest request)
    {
        if (request.PaymentMethod is not ("Cash" or "Mobile money" or "Bank transfer"))
            throw new ArgumentException("Payment method must be Cash, Mobile money, or Bank transfer.");

        if (request.PaymentMethod != "Cash" && string.IsNullOrWhiteSpace(request.PaymentReference))
            throw new ArgumentException("A payment reference is required for mobile money and bank transfer.");

        if (request.Items.Count == 0 || request.Items.Any(x => x.Quantity < 1))
            throw new ArgumentException("At least one sale item with a positive quantity is required.");
    }

    private static decimal RoundMoney(decimal amount) =>
        Math.Round(amount, 2, MidpointRounding.AwayFromZero);
}
