using System.Data;
using Microsoft.EntityFrameworkCore;
using PharmaCare.API.Data;
using PharmaCare.API.DTOs;
using PharmaCare.API.Entities;
using PharmaCare.API.Exceptions;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Services;

public sealed class SalesService : ISalesService
{
    private readonly PharmacyDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly ISettingsService _settings;
    private readonly IStockMovementService _stockMovements;

    public SalesService(
        PharmacyDbContext db,
        ICurrentUserService currentUser,
        ISettingsService settings,
        IStockMovementService stockMovements)
    {
        _db = db;
        _currentUser = currentUser;
        _settings = settings;
        _stockMovements = stockMovements;
    }

    public async Task<SaleResponse> CreateAsync(CreateSaleRequest request, CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId
            ?? throw new UnauthorizedAccessException("An authenticated user is required.");
        var role = _currentUser.RoleName;
        ValidatePayment(request);

        var lines = request.Items
            .GroupBy(x => new { x.MedicineId, PrescriptionReferenceNumber = x.PrescriptionReferenceNumber?.Trim() })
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
        if (role == "Cashier" && request.DiscountPercent > settings.MaxCashierDiscount)
            throw new ForbiddenAccessException("The requested discount exceeds the cashier limit.");
        if (request.DiscountPercent > settings.MaxCashierDiscount)
        {
            if (role is not ("Administrator" or "Pharmacist"))
                throw new ForbiddenAccessException("Only a Pharmacist or Administrator can approve this discount.");
            if (string.IsNullOrWhiteSpace(request.DiscountReason))
                throw new ArgumentException("A reason is required for a discount above the cashier limit.");
            discountApprovedBy = userId;
            discountReason = request.DiscountReason.Trim();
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
        var query = _db.Sales.AsNoTracking()
            .Include(x => x.Details)
                .ThenInclude(x => x.Medicine)
            .Include(x => x.Payment)
            .AsQueryable();

        if (_currentUser.RoleName == "Cashier")
        {
            var userId = _currentUser.UserId
                ?? throw new UnauthorizedAccessException("Authenticated user identity is missing.");
            query = query.Where(x => x.UserId == userId);
        }

        var sale = await query.SingleOrDefaultAsync(x => x.SaleId == saleId, cancellationToken)
            ?? throw new KeyNotFoundException("Sale was not found.");
        var payment = sale.Payment
            ?? throw new InvalidOperationException("The sale has no payment record.");
        var settings = await _settings.GetSettingsAsync(cancellationToken);

        return new SaleReceiptResponse(
            sale.SaleId,
            sale.ReceiptNumber,
            sale.SaleDate,
            settings.ReceiptHeader ?? string.Empty,
            sale.Subtotal,
            sale.DiscountPercent,
            sale.DiscountAmount,
            sale.VATRate,
            sale.VATAmount,
            sale.GrandTotal,
            payment.PaymentMethod,
            payment.AmountReceived,
            payment.ChangeAmount,
            reprint,
            sale.Details
                .OrderBy(x => x.SaleDetailId)
                .Select(x => new SaleReceiptItemResponse(
                    x.Medicine.MedicineName,
                    x.Medicine.Strength,
                    x.Medicine.DosageForm,
                    x.Quantity,
                    x.UnitPrice,
                    x.LineTotal))
                .ToList());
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
