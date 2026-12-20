using Microsoft.EntityFrameworkCore;
using PharmaCare.API.Data;
using PharmaCare.API.DTOs.PurchaseOrders;
using PharmaCare.API.Entities;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Services;

public class PurchaseOrderService : IPurchaseOrderService
{
    private readonly PharmacyDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _auditService;
    private readonly ISettingsService _settingsService;

    public PurchaseOrderService(
        PharmacyDbContext db,
        ICurrentUserService currentUser,
        IAuditService auditService,
        ISettingsService settingsService)
    {
        _db = db;
        _currentUser = currentUser;
        _auditService = auditService;
        _settingsService = settingsService;
    }

    public async Task<IReadOnlyList<PurchaseOrderSummaryDto>> GetAllAsync(
        string? status,
        int? supplierId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default)
    {
        var query = _db.PurchaseOrders
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
        {
            var statuses = status
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(NormalizeStatusFilter)
                .Distinct(StringComparer.Ordinal)
                .ToList();

            if (statuses.Count == 1)
            {
                var singleStatus = statuses[0];
                query = query.Where(po => po.Status == singleStatus);
            }
            else if (statuses.Count > 1)
            {
                query = query.Where(po => statuses.Contains(po.Status));
            }
        }

        if (supplierId.HasValue)
        {
            query = query.Where(po => po.SupplierId == supplierId.Value);
        }

        if (fromDate.HasValue)
        {
            var start = fromDate.Value.Date;
            query = query.Where(po => po.OrderDate >= start);
        }

        if (toDate.HasValue)
        {
            var endExclusive = toDate.Value.Date.AddDays(1);
            query = query.Where(po => po.OrderDate < endExclusive);
        }

        var rows = await query
            .OrderByDescending(po => po.OrderDate)
            .ThenByDescending(po => po.PurchaseOrderId)
            .Select(po => new
            {
                po.PurchaseOrderId,
                po.OrderNumber,
                po.SupplierId,
                SupplierName = po.Supplier.SupplierName,
                po.OrderDate,
                po.Status,
                po.CreatedBy,
                CreatedByName = po.CreatedByUser.FullName,
                po.ApprovedBy,
                ApprovedByName = po.ApprovedByUser != null ? po.ApprovedByUser.FullName : null,
                po.ApprovedDate,
                po.CancelledBy,
                CancelledByName = po.CancelledByUser != null ? po.CancelledByUser.FullName : null,
                po.CancelledDate,
                po.CancellationReason,
                Details = po.Details.Select(d => new
                {
                    d.QuantityOrdered,
                    d.UnitCost,
                    QuantityReceived = d.StockReceiptDetails.Sum(r => (int?)r.QuantityReceived) ?? 0
                }).ToList()
            })
            .ToListAsync(cancellationToken);

        return rows.Select(po => new PurchaseOrderSummaryDto
        {
            PurchaseOrderId = po.PurchaseOrderId,
            OrderNumber = po.OrderNumber,
            SupplierId = po.SupplierId,
            SupplierName = po.SupplierName,
            OrderDate = po.OrderDate,
            Status = po.Status,
            CreatedBy = po.CreatedBy,
            CreatedByName = po.CreatedByName,
            ApprovedBy = po.ApprovedBy,
            ApprovedByName = po.ApprovedByName,
            ApprovedDate = po.ApprovedDate,
            CancelledBy = po.CancelledBy,
            CancelledByName = po.CancelledByName,
            CancelledDate = po.CancelledDate,
            CancellationReason = po.CancellationReason,
            LineCount = po.Details.Count,
            TotalQuantityOrdered = po.Details.Sum(d => d.QuantityOrdered),
            TotalQuantityReceived = po.Details.Sum(d => d.QuantityReceived),
            EstimatedTotal = po.Details.Sum(d => (d.UnitCost ?? 0m) * d.QuantityOrdered)
        }).ToList();
    }

    public async Task<PurchaseOrderDetailDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var po = await BuildDetailQuery()
            .FirstOrDefaultAsync(p => p.PurchaseOrderId == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Purchase order {id} was not found.");

        var receiptHeader = await GetReceiptHeaderAsync(cancellationToken);
        return MapDetailDto(po, receiptHeader);
    }

    public async Task<IReadOnlyList<PurchaseOrderDetailDto>> GetReceivableAsync(CancellationToken cancellationToken = default)
    {
        var receivableStatuses = new[] { "Approved", "Partially received" };

        var pos = await BuildDetailQuery()
            .Where(p => receivableStatuses.Contains(p.Status))
            .OrderByDescending(p => p.OrderDate)
            .ThenByDescending(p => p.PurchaseOrderId)
            .ToListAsync(cancellationToken);

        var receiptHeader = await GetReceiptHeaderAsync(cancellationToken);
        return pos.Select(po => MapDetailDto(po, receiptHeader)).ToList();
    }

    private IQueryable<PurchaseOrder> BuildDetailQuery() =>
        _db.PurchaseOrders
            .AsNoTracking()
            .Include(p => p.Supplier)
            .Include(p => p.CreatedByUser)
            .Include(p => p.ApprovedByUser)
            .Include(p => p.CancelledByUser)
            .Include(p => p.Details)
                .ThenInclude(d => d.Medicine)
            .Include(p => p.Details)
                .ThenInclude(d => d.StockReceiptDetails)
            .Include(p => p.StockReceipts)
                .ThenInclude(sr => sr.Details);

    private static PurchaseOrderDetailDto MapDetailDto(PurchaseOrder po, string receiptHeader)
    {
        var lines = po.Details
            .OrderBy(d => d.PurchaseOrderDetailId)
            .Select(d =>
            {
                var receivedSoFar = d.StockReceiptDetails.Sum(r => r.QuantityReceived);
                return new PurchaseOrderLineDto
                {
                    PurchaseOrderDetailId = d.PurchaseOrderDetailId,
                    MedicineId = d.MedicineId,
                    MedicineName = d.Medicine.MedicineName,
                    GenericName = d.Medicine.GenericName,
                    Strength = d.Medicine.Strength,
                    DosageForm = d.Medicine.DosageForm,
                    Unit = d.Medicine.Unit,
                    QuantityOrdered = d.QuantityOrdered,
                    QuantityReceivedSoFar = receivedSoFar,
                    OutstandingQuantity = Math.Max(0, d.QuantityOrdered - receivedSoFar),
                    UnitCost = d.UnitCost,
                    LineTotal = d.UnitCost.HasValue ? d.UnitCost.Value * d.QuantityOrdered : null
                };
            })
            .ToList();

        var totalOrdered = lines.Sum(l => l.QuantityOrdered);
        var totalReceived = lines.Sum(l => l.QuantityReceivedSoFar);

        return new PurchaseOrderDetailDto
        {
            PurchaseOrderId = po.PurchaseOrderId,
            OrderNumber = po.OrderNumber,
            OrderDate = po.OrderDate,
            Status = po.Status,
            PharmacyHeader = receiptHeader,
            PrintableGeneratedAtUtc = DateTime.UtcNow,
            SupplierId = po.SupplierId,
            SupplierName = po.Supplier.SupplierName,
            SupplierPhone = po.Supplier.PhoneNumber,
            SupplierEmail = po.Supplier.Email,
            SupplierAddress = po.Supplier.Address,
            CreatedBy = po.CreatedBy,
            CreatedByName = po.CreatedByUser.FullName,
            ApprovedBy = po.ApprovedBy,
            ApprovedByName = po.ApprovedByUser?.FullName,
            ApprovedDate = po.ApprovedDate,
            CancelledBy = po.CancelledBy,
            CancelledByName = po.CancelledByUser?.FullName,
            CancelledDate = po.CancelledDate,
            CancellationReason = po.CancellationReason,
            TotalQuantityOrdered = totalOrdered,
            TotalQuantityReceived = totalReceived,
            TotalOutstandingQuantity = Math.Max(0, totalOrdered - totalReceived),
            EstimatedTotal = lines.Sum(l => l.LineTotal ?? 0m),
            Lines = lines,
            Receipts = po.StockReceipts
                .OrderByDescending(sr => sr.ReceiptDate)
                .ThenByDescending(sr => sr.StockReceiptId)
                .Select(sr => new LinkedReceiptSummaryDto
                {
                    StockReceiptId = sr.StockReceiptId,
                    ReceiptNumber = sr.ReceiptNumber,
                    SupplierInvoiceNumber = sr.SupplierInvoiceNumber,
                    ReceiptDate = sr.ReceiptDate,
                    TotalQuantityReceived = sr.Details.Sum(d => d.QuantityReceived)
                })
                .ToList()
        };
    }

    public async Task<IReadOnlyList<SuggestedReorderItemDto>> GetSuggestedReorderAsync(CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);

        var lowStockItems = await _db.Medicines
            .AsNoTracking()
            .Where(m => m.IsActive)
            .Select(m => new
            {
                m.MedicineId,
                m.MedicineName,
                m.GenericName,
                m.Strength,
                m.DosageForm,
                m.Unit,
                CategoryName = m.Category.CategoryName,
                m.SellingPrice,
                LastUnitCost = m.Batches
                    .OrderByDescending(b => b.BatchId)
                    .Select(b => (decimal?)b.CostPrice)
                    .FirstOrDefault(),
                m.ReorderLevel,
                AvailableQuantity = m.Batches
                    .Where(b => b.ExpiryDate > today && b.RemainingQuantity > 0)
                    .Sum(b => (int?)b.RemainingQuantity) ?? 0
            })
            .Where(x => x.AvailableQuantity <= x.ReorderLevel)
            .OrderBy(x => x.AvailableQuantity - x.ReorderLevel)
            .ThenBy(x => x.MedicineName)
            .ToListAsync(cancellationToken);

        return lowStockItems
            .Select(x => new SuggestedReorderItemDto
            {
                MedicineId = x.MedicineId,
                MedicineName = x.MedicineName,
                GenericName = x.GenericName,
                Strength = x.Strength,
                DosageForm = x.DosageForm,
                Unit = x.Unit,
                CategoryName = x.CategoryName,
                SellingPrice = x.SellingPrice,
                LastUnitCost = x.LastUnitCost,
                ReorderLevel = x.ReorderLevel,
                AvailableQuantity = x.AvailableQuantity,
                SuggestedQuantity = Math.Max(1, (x.ReorderLevel * 2) - x.AvailableQuantity)
            })
            .ToList();
    }

    public async Task<PurchaseOrderDetailDto> CreateAsync(CreatePurchaseOrderRequest request, CancellationToken cancellationToken = default)
    {
        var userId = RequireCurrentUserId();
        await ValidateSupplierAndLinesAsync(request.SupplierId, request.Lines, cancellationToken);

        var now = DateTime.UtcNow;
        var orderNumber = await GenerateNextOrderNumberAsync(now.Year, cancellationToken);

        var po = new PurchaseOrder
        {
            SupplierId = request.SupplierId,
            CreatedBy = userId,
            OrderNumber = orderNumber,
            OrderDate = now,
            Status = "Draft",
            Details = request.Lines.Select(l => new PurchaseOrderDetail
            {
                MedicineId = l.MedicineId,
                QuantityOrdered = l.QuantityOrdered,
                UnitCost = l.UnitCost
            }).ToList()
        };

        _db.PurchaseOrders.Add(po);
        await _db.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(
            userId,
            "CREATE",
            "PurchaseOrders",
            po.PurchaseOrderId.ToString(),
            null,
            new { po.OrderNumber, po.SupplierId, po.Status, LineCount = po.Details.Count },
            cancellationToken);

        return await GetByIdAsync(po.PurchaseOrderId, cancellationToken);
    }

    public async Task<PurchaseOrderDetailDto> UpdateAsync(int id, UpdatePurchaseOrderRequest request, CancellationToken cancellationToken = default)
    {
        var userId = RequireCurrentUserId();

        var po = await _db.PurchaseOrders
            .Include(p => p.Details)
            .FirstOrDefaultAsync(p => p.PurchaseOrderId == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Purchase order {id} was not found.");

        if (!string.Equals(po.Status, "Draft", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Only Draft purchase orders can be edited. Current status is '{po.Status}'.");
        }

        await ValidateSupplierAndLinesAsync(request.SupplierId, request.Lines, cancellationToken);

        var oldSnapshot = new
        {
            po.SupplierId,
            Lines = po.Details.Select(d => new { d.MedicineId, d.QuantityOrdered, d.UnitCost }).ToList()
        };

        po.SupplierId = request.SupplierId;
        _db.PurchaseOrderDetails.RemoveRange(po.Details);
        po.Details = request.Lines.Select(l => new PurchaseOrderDetail
        {
            PurchaseOrderId = po.PurchaseOrderId,
            MedicineId = l.MedicineId,
            QuantityOrdered = l.QuantityOrdered,
            UnitCost = l.UnitCost
        }).ToList();

        await _db.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(
            userId,
            "UPDATE",
            "PurchaseOrders",
            po.PurchaseOrderId.ToString(),
            oldSnapshot,
            new { po.SupplierId, Lines = request.Lines },
            cancellationToken);

        return await GetByIdAsync(po.PurchaseOrderId, cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var userId = RequireCurrentUserId();

        var po = await _db.PurchaseOrders
            .Include(p => p.Details)
            .Include(p => p.StockReceipts)
            .FirstOrDefaultAsync(p => p.PurchaseOrderId == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Purchase order {id} was not found.");

        if (!string.Equals(po.Status, "Draft", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Only Draft purchase orders can be deleted. Current status is '{po.Status}'.");
        }

        if (po.StockReceipts.Count > 0)
        {
            throw new InvalidOperationException("Cannot delete a purchase order that has linked stock receipts.");
        }

        var snapshot = new { po.OrderNumber, po.SupplierId, po.Status };

        // DeleteBehavior.Restrict is configured globally, so remove child lines explicitly first.
        _db.PurchaseOrderDetails.RemoveRange(po.Details);
        _db.PurchaseOrders.Remove(po);
        await _db.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(
            userId,
            "DELETE",
            "PurchaseOrders",
            id.ToString(),
            snapshot,
            null,
            cancellationToken);
    }

    public async Task<PurchaseOrderDetailDto> ApproveAsync(int id, CancellationToken cancellationToken = default)
    {
        var userId = RequireCurrentUserId();

        var po = await _db.PurchaseOrders
            .Include(p => p.Details)
            .FirstOrDefaultAsync(p => p.PurchaseOrderId == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Purchase order {id} was not found.");

        if (!string.Equals(po.Status, "Draft", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Only Draft purchase orders can be approved. Current status is '{po.Status}'.");
        }

        if (po.Details.Count == 0)
        {
            throw new InvalidOperationException("Cannot approve a purchase order with no lines.");
        }

        var previousStatus = po.Status;
        po.Status = "Approved";
        po.ApprovedBy = userId;
        po.ApprovedDate = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(
            userId,
            "APPROVE",
            "PurchaseOrders",
            po.PurchaseOrderId.ToString(),
            new { Status = previousStatus },
            new { po.Status, po.ApprovedBy, po.ApprovedDate },
            cancellationToken);

        return await GetByIdAsync(po.PurchaseOrderId, cancellationToken);
    }

    public async Task<PurchaseOrderDetailDto> CancelAsync(int id, CancelPurchaseOrderRequest request, CancellationToken cancellationToken = default)
    {
        var userId = RequireCurrentUserId();

        if (string.IsNullOrWhiteSpace(request.CancellationReason))
        {
            throw new ArgumentException("CancellationReason is required.", nameof(request));
        }

        var reason = request.CancellationReason.Trim();
        if (reason.Length > 250)
        {
            throw new ArgumentException("CancellationReason cannot exceed 250 characters.", nameof(request));
        }

        var po = await _db.PurchaseOrders
            .Include(p => p.StockReceipts)
            .FirstOrDefaultAsync(p => p.PurchaseOrderId == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Purchase order {id} was not found.");

        if (string.Equals(po.Status, "Cancelled", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Purchase order is already cancelled.");
        }

        if (string.Equals(po.Status, "Partially received", StringComparison.Ordinal) ||
            string.Equals(po.Status, "Received", StringComparison.Ordinal) ||
            po.StockReceipts.Count > 0)
        {
            throw new InvalidOperationException("Cannot cancel a purchase order that has received stock.");
        }

        var previousStatus = po.Status;
        po.Status = "Cancelled";
        po.CancellationReason = reason;
        po.CancelledBy = userId;
        po.CancelledDate = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(
            userId,
            "CANCEL",
            "PurchaseOrders",
            po.PurchaseOrderId.ToString(),
            new { Status = previousStatus },
            new { po.Status, po.CancellationReason, po.CancelledBy, po.CancelledDate },
            cancellationToken);

        return await GetByIdAsync(po.PurchaseOrderId, cancellationToken);
    }

    private int RequireCurrentUserId() =>
        _currentUser.UserId ?? throw new UnauthorizedAccessException("Authenticated user context is required.");

    private static string NormalizeStatusFilter(string value) => value.ToLowerInvariant() switch
    {
        "draft" => "Draft",
        "approved" => "Approved",
        "partially received" => "Partially received",
        "received" => "Received",
        "cancelled" => "Cancelled",
        _ => value
    };

    private async Task<string> GetReceiptHeaderAsync(CancellationToken cancellationToken)
    {
        try
        {
            var settings = await _settingsService.GetSettingsAsync(cancellationToken);
            return string.IsNullOrWhiteSpace(settings.ReceiptHeader)
                ? "PharmaCare Retail Pharmacy"
                : settings.ReceiptHeader;
        }
        catch (InvalidOperationException)
        {
            return "PharmaCare Retail Pharmacy";
        }
    }

    private async Task ValidateSupplierAndLinesAsync(
        int supplierId,
        List<PurchaseOrderLineRequest> lines,
        CancellationToken cancellationToken)
    {
        var supplier = await _db.Suppliers
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.SupplierId == supplierId, cancellationToken)
            ?? throw new KeyNotFoundException($"Supplier {supplierId} was not found.");

        if (!supplier.IsActive)
        {
            throw new ArgumentException($"Supplier '{supplier.SupplierName}' is inactive.");
        }

        if (lines is null || lines.Count == 0)
        {
            throw new ArgumentException("At least one purchase order line is required.");
        }

        if (lines.GroupBy(l => l.MedicineId).Any(g => g.Count() > 1))
        {
            throw new ArgumentException("Duplicate medicines are not allowed within the same purchase order.");
        }

        foreach (var line in lines)
        {
            if (line.QuantityOrdered < 1)
            {
                throw new ArgumentException("QuantityOrdered must be at least 1.");
            }

            if (line.UnitCost.HasValue && line.UnitCost.Value <= 0)
            {
                throw new ArgumentException("UnitCost must be greater than 0.");
            }
        }

        var medicineIds = lines.Select(l => l.MedicineId).Distinct().ToList();
        var medicines = await _db.Medicines
            .AsNoTracking()
            .Where(m => medicineIds.Contains(m.MedicineId))
            .Select(m => new { m.MedicineId, m.MedicineName, m.IsActive })
            .ToDictionaryAsync(m => m.MedicineId, cancellationToken);

        foreach (var medicineId in medicineIds)
        {
            if (!medicines.TryGetValue(medicineId, out var med))
            {
                throw new ArgumentException($"Medicine {medicineId} was not found.");
            }

            if (!med.IsActive)
            {
                throw new ArgumentException($"Medicine '{med.MedicineName}' is inactive and cannot be ordered.");
            }
        }
    }

    private async Task<string> GenerateNextOrderNumberAsync(int year, CancellationToken cancellationToken)
    {
        var prefix = $"PO-{year}-";
        var existingNumbers = await _db.PurchaseOrders
            .AsNoTracking()
            .Where(po => po.OrderNumber.StartsWith(prefix))
            .Select(po => po.OrderNumber)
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
