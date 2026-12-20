using Microsoft.EntityFrameworkCore;
using PharmaCare.API.Data;
using PharmaCare.API.DTOs.StockReceipts;
using PharmaCare.API.Entities;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Services;

public class StockReceiptService : IStockReceiptService
{
    private readonly PharmacyDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IStockMovementService _stockMovementService;
    private readonly IAuditService _auditService;

    public StockReceiptService(
        PharmacyDbContext db,
        ICurrentUserService currentUser,
        IStockMovementService stockMovementService,
        IAuditService auditService)
    {
        _db = db;
        _currentUser = currentUser;
        _stockMovementService = stockMovementService;
        _auditService = auditService;
    }

    public async Task<IReadOnlyList<StockReceiptSummaryDto>> GetAllAsync(
        int? supplierId,
        int? purchaseOrderId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default)
    {
        var query = _db.StockReceipts
            .AsNoTracking()
            .AsQueryable();

        if (supplierId.HasValue)
        {
            query = query.Where(sr => sr.SupplierId == supplierId.Value);
        }

        if (purchaseOrderId.HasValue)
        {
            query = query.Where(sr => sr.PurchaseOrderId == purchaseOrderId.Value);
        }

        if (fromDate.HasValue)
        {
            var start = fromDate.Value.Date;
            query = query.Where(sr => sr.ReceiptDate >= start);
        }

        if (toDate.HasValue)
        {
            var endExclusive = toDate.Value.Date.AddDays(1);
            query = query.Where(sr => sr.ReceiptDate < endExclusive);
        }

        var rows = await query
            .OrderByDescending(sr => sr.ReceiptDate)
            .ThenByDescending(sr => sr.StockReceiptId)
            .Select(sr => new
            {
                sr.StockReceiptId,
                sr.ReceiptNumber,
                sr.SupplierId,
                SupplierName = sr.Supplier.SupplierName,
                sr.PurchaseOrderId,
                OrderNumber = sr.PurchaseOrder != null ? sr.PurchaseOrder.OrderNumber : null,
                sr.SupplierInvoiceNumber,
                sr.ReceiptDate,
                sr.ReceivedBy,
                ReceivedByName = sr.ReceivedByUser.FullName,
                sr.Notes,
                Details = sr.Details.Select(d => new
                {
                    d.QuantityReceived,
                    CostPrice = d.Batch != null ? (decimal?)d.Batch.CostPrice : null
                }).ToList()
            })
            .ToListAsync(cancellationToken);

        return rows.Select(sr => new StockReceiptSummaryDto
        {
            StockReceiptId = sr.StockReceiptId,
            ReceiptNumber = sr.ReceiptNumber,
            SupplierId = sr.SupplierId,
            SupplierName = sr.SupplierName,
            PurchaseOrderId = sr.PurchaseOrderId,
            OrderNumber = sr.OrderNumber,
            SupplierInvoiceNumber = sr.SupplierInvoiceNumber,
            ReceiptDate = sr.ReceiptDate,
            ReceivedBy = sr.ReceivedBy,
            ReceivedByName = sr.ReceivedByName,
            Notes = sr.Notes,
            LineCount = sr.Details.Count,
            TotalQuantityReceived = sr.Details.Sum(d => d.QuantityReceived),
            TotalCost = sr.Details.Sum(d => (d.CostPrice ?? 0m) * d.QuantityReceived)
        }).ToList();
    }

    public async Task<StockReceiptDetailDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var receipt = await _db.StockReceipts
            .AsNoTracking()
            .Include(sr => sr.Supplier)
            .Include(sr => sr.PurchaseOrder)
            .Include(sr => sr.ReceivedByUser)
            .Include(sr => sr.Details)
                .ThenInclude(d => d.Medicine)
            .Include(sr => sr.Details)
                .ThenInclude(d => d.Batch)
            .FirstOrDefaultAsync(sr => sr.StockReceiptId == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Stock receipt {id} was not found.");

        var lines = receipt.Details
            .OrderBy(d => d.StockReceiptDetailId)
            .Select(d =>
            {
                var costPrice = d.Batch?.CostPrice ?? 0m;
                return new StockReceiptLineDto
                {
                    StockReceiptDetailId = d.StockReceiptDetailId,
                    PurchaseOrderDetailId = d.PurchaseOrderDetailId,
                    MedicineId = d.MedicineId,
                    MedicineName = d.Medicine.MedicineName,
                    GenericName = d.Medicine.GenericName,
                    Strength = d.Medicine.Strength,
                    DosageForm = d.Medicine.DosageForm,
                    Unit = d.Medicine.Unit,
                    BatchId = d.Batch?.BatchId,
                    BatchNumber = d.Batch?.BatchNumber ?? string.Empty,
                    ExpiryDate = d.Batch?.ExpiryDate ?? default,
                    QuantityReceived = d.QuantityReceived,
                    RemainingQuantity = d.Batch?.RemainingQuantity ?? 0,
                    CostPrice = costPrice,
                    LineCostTotal = costPrice * d.QuantityReceived
                };
            })
            .ToList();

        return new StockReceiptDetailDto
        {
            StockReceiptId = receipt.StockReceiptId,
            ReceiptNumber = receipt.ReceiptNumber,
            SupplierId = receipt.SupplierId,
            SupplierName = receipt.Supplier.SupplierName,
            PurchaseOrderId = receipt.PurchaseOrderId,
            OrderNumber = receipt.PurchaseOrder?.OrderNumber,
            PurchaseOrderStatus = receipt.PurchaseOrder?.Status,
            SupplierInvoiceNumber = receipt.SupplierInvoiceNumber,
            ReceiptDate = receipt.ReceiptDate,
            ReceivedBy = receipt.ReceivedBy,
            ReceivedByName = receipt.ReceivedByUser.FullName,
            Notes = receipt.Notes,
            TotalQuantityReceived = lines.Sum(l => l.QuantityReceived),
            TotalCost = lines.Sum(l => l.LineCostTotal),
            Lines = lines
        };
    }

    public async Task<StockReceiptDetailDto> CreateAsync(CreateStockReceiptRequest request, CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.UserId
            ?? throw new UnauthorizedAccessException("Authenticated user context is required.");

        if (request.Lines is null || request.Lines.Count == 0)
        {
            throw new ArgumentException("At least one receipt line is required.");
        }

        var supplierInvoiceNumber = string.IsNullOrWhiteSpace(request.SupplierInvoiceNumber)
            ? null
            : request.SupplierInvoiceNumber.Trim();
        if (supplierInvoiceNumber is not null && supplierInvoiceNumber.Length > 50)
        {
            throw new ArgumentException("SupplierInvoiceNumber cannot exceed 50 characters.");
        }

        var notes = string.IsNullOrWhiteSpace(request.Notes)
            ? null
            : request.Notes.Trim();
        if (notes is not null && notes.Length > 250)
        {
            throw new ArgumentException("Notes cannot exceed 250 characters.");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var supplier = await _db.Suppliers
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.SupplierId == request.SupplierId, cancellationToken)
            ?? throw new KeyNotFoundException($"Supplier {request.SupplierId} was not found.");

        if (!supplier.IsActive)
        {
            throw new ArgumentException($"Supplier '{supplier.SupplierName}' is inactive.");
        }

        PurchaseOrder? purchaseOrder = null;
        Dictionary<int, PurchaseOrderDetail> poDetailsById = new();
        Dictionary<int, int> cumulativeReceivedByPoDetail = new();

        if (request.PurchaseOrderId.HasValue)
        {
            purchaseOrder = await _db.PurchaseOrders
                .Include(po => po.Details)
                    .ThenInclude(d => d.StockReceiptDetails)
                .FirstOrDefaultAsync(po => po.PurchaseOrderId == request.PurchaseOrderId.Value, cancellationToken)
                ?? throw new KeyNotFoundException($"Purchase order {request.PurchaseOrderId.Value} was not found.");

            if (!string.Equals(purchaseOrder.Status, "Approved", StringComparison.Ordinal) &&
                !string.Equals(purchaseOrder.Status, "Partially received", StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"Stock can only be received against an Approved or Partially received purchase order. Current status is '{purchaseOrder.Status}'.");
            }

            if (request.SupplierId != purchaseOrder.SupplierId)
            {
                throw new ArgumentException("SupplierId must match the selected purchase order supplier.");
            }

            poDetailsById = purchaseOrder.Details.ToDictionary(d => d.PurchaseOrderDetailId);
            foreach (var poDetail in purchaseOrder.Details)
            {
                cumulativeReceivedByPoDetail[poDetail.PurchaseOrderDetailId] =
                    poDetail.StockReceiptDetails.Sum(r => r.QuantityReceived);
            }
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);
        var medicineIds = request.Lines.Select(l => l.MedicineId).Distinct().ToList();
        var medicines = await _db.Medicines
            .AsNoTracking()
            .Where(m => medicineIds.Contains(m.MedicineId))
            .Select(m => new { m.MedicineId, m.MedicineName, m.IsActive })
            .ToDictionaryAsync(m => m.MedicineId, cancellationToken);

        var requestBatchKeys = new HashSet<(int MedicineId, string BatchNumber)>();
        var normalizedLines = new List<(StockReceiptLineRequest Line, string NormalizedBatchNumber)>(request.Lines.Count);

        foreach (var line in request.Lines)
        {
            if (!medicines.TryGetValue(line.MedicineId, out var med))
            {
                throw new ArgumentException($"Medicine {line.MedicineId} was not found.");
            }

            if (!med.IsActive)
            {
                throw new ArgumentException($"Medicine '{med.MedicineName}' is inactive.");
            }

            if (line.QuantityReceived < 1)
            {
                throw new ArgumentException("QuantityReceived must be at least 1.");
            }

            if (line.CostPrice <= 0)
            {
                throw new ArgumentException("CostPrice must be greater than 0.");
            }

            var batchNumber = line.BatchNumber?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(batchNumber))
            {
                throw new ArgumentException("BatchNumber is required.");
            }

            if (batchNumber.Length > 80)
            {
                throw new ArgumentException("BatchNumber cannot exceed 80 characters.");
            }

            // BR-04: A batch that has reached its expiry date can never be received.
            if (line.ExpiryDate <= today)
            {
                throw new ArgumentException("Expired medicine cannot be received");
            }

            var upperBatchNumber = batchNumber.ToUpperInvariant();
            if (!requestBatchKeys.Add((line.MedicineId, upperBatchNumber)))
            {
                throw new InvalidOperationException(
                    $"Duplicate batch number '{batchNumber}' for medicine '{med.MedicineName}' within the same receipt.");
            }

            var batchExists = await _db.MedicineBatches
                .AsNoTracking()
                .AnyAsync(b => b.MedicineId == line.MedicineId && b.BatchNumber.ToUpper() == upperBatchNumber, cancellationToken);

            if (batchExists)
            {
                throw new InvalidOperationException(
                    $"BatchNumber '{batchNumber}' already exists for medicine '{med.MedicineName}'.");
            }

            if (purchaseOrder is not null)
            {
                if (!line.PurchaseOrderDetailId.HasValue ||
                    !poDetailsById.TryGetValue(line.PurchaseOrderDetailId.Value, out var poDetail))
                {
                    throw new ArgumentException(
                        $"PurchaseOrderDetailId is required and must belong to purchase order {purchaseOrder.OrderNumber}.");
                }

                if (line.MedicineId != poDetail.MedicineId)
                {
                    throw new ArgumentException(
                        $"MedicineId {line.MedicineId} does not match purchase order line {poDetail.PurchaseOrderDetailId}.");
                }

                var updatedTotalReceived = cumulativeReceivedByPoDetail[poDetail.PurchaseOrderDetailId] + line.QuantityReceived;
                if (updatedTotalReceived > poDetail.QuantityOrdered)
                {
                    throw new InvalidOperationException("Receiving quantity exceeds outstanding order");
                }

                cumulativeReceivedByPoDetail[poDetail.PurchaseOrderDetailId] = updatedTotalReceived;
            }
            else if (line.PurchaseOrderDetailId.HasValue)
            {
                throw new ArgumentException("PurchaseOrderDetailId cannot be specified when PurchaseOrderId is omitted.");
            }

            normalizedLines.Add((line, batchNumber));
        }

        var now = DateTime.UtcNow;
        var receiptNumber = await GenerateNextReceiptNumberAsync(now.Year, cancellationToken);

        var receipt = new StockReceipt
        {
            SupplierId = request.SupplierId,
            PurchaseOrderId = request.PurchaseOrderId,
            ReceivedBy = userId,
            ReceiptNumber = receiptNumber,
            SupplierInvoiceNumber = supplierInvoiceNumber,
            ReceiptDate = now,
            Notes = notes
        };

        var detailPairs = new List<(StockReceiptDetail Detail, StockReceiptLineRequest Line, string BatchNumber)>(normalizedLines.Count);
        foreach (var (line, batchNumber) in normalizedLines)
        {
            var detail = new StockReceiptDetail
            {
                PurchaseOrderDetailId = line.PurchaseOrderDetailId,
                MedicineId = line.MedicineId,
                QuantityReceived = line.QuantityReceived
            };
            receipt.Details.Add(detail);
            detailPairs.Add((detail, line, batchNumber));
        }

        // 1. Persist StockReceipt and StockReceiptDetails first so StockReceiptDetailId values are generated.
        _db.StockReceipts.Add(receipt);
        await _db.SaveChangesAsync(cancellationToken);

        // 2. Create MedicineBatches linked via (StockReceiptDetailId, MedicineId).
        var batchPairs = new List<(StockReceiptDetail Detail, MedicineBatch Batch)>(detailPairs.Count);
        foreach (var (detail, line, batchNumber) in detailPairs)
        {
            var batch = new MedicineBatch
            {
                StockReceiptDetailId = detail.StockReceiptDetailId,
                MedicineId = detail.MedicineId,
                BatchNumber = batchNumber,
                ExpiryDate = line.ExpiryDate,
                RemainingQuantity = detail.QuantityReceived,
                CostPrice = line.CostPrice,
                CreatedAt = now
            };
            _db.MedicineBatches.Add(batch);
            batchPairs.Add((detail, batch));
        }

        await _db.SaveChangesAsync(cancellationToken);

        // 3. Stage StockMovements with generated BatchId and StockReceiptDetailId.
        foreach (var (detail, batch) in batchPairs)
        {
            _stockMovementService.StageMovement(
                batchId: batch.BatchId,
                userId: userId,
                movementType: "Receipt",
                quantityChange: detail.QuantityReceived,
                stockReceiptDetailId: detail.StockReceiptDetailId,
                notes: $"Stock receipt {receipt.ReceiptNumber}");
        }

        // 4. Recalculate linked PO status across all ordered lines.
        if (purchaseOrder is not null)
        {
            var allLinesFulfilled = purchaseOrder.Details.All(d =>
                cumulativeReceivedByPoDetail[d.PurchaseOrderDetailId] == d.QuantityOrdered);

            purchaseOrder.Status = allLinesFulfilled ? "Received" : "Partially received";
        }

        await _db.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(
            userId,
            "STOCK_RECEIPT",
            "StockReceipts",
            receipt.StockReceiptId.ToString(),
            null,
            new
            {
                receipt.ReceiptNumber,
                receipt.SupplierId,
                receipt.PurchaseOrderId,
                PurchaseOrderStatus = purchaseOrder?.Status,
                LineCount = detailPairs.Count,
                TotalQuantityReceived = detailPairs.Sum(p => p.Detail.QuantityReceived)
            },
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return await GetByIdAsync(receipt.StockReceiptId, cancellationToken);
    }

    private async Task<string> GenerateNextReceiptNumberAsync(int year, CancellationToken cancellationToken)
    {
        var prefix = $"SR-{year}-";
        var existingNumbers = await _db.StockReceipts
            .AsNoTracking()
            .Where(sr => sr.ReceiptNumber.StartsWith(prefix))
            .Select(sr => sr.ReceiptNumber)
            .ToListAsync(cancellationToken);

        var maxSeq = 0;
        foreach (var num in existingNumbers)
        {
            var suffix = num[prefix.Length..];
            if (int.TryParse(suffix, out var parsed) && parsed > maxSeq)
            {
                maxSeq = parsed;
            }
        }

        return $"{prefix}{(maxSeq + 1):D4}";
    }
}
