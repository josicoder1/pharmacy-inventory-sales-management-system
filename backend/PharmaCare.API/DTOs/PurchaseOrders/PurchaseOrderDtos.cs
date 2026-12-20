using System.ComponentModel.DataAnnotations;

namespace PharmaCare.API.DTOs.PurchaseOrders;

public class PurchaseOrderLineRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "MedicineId must be a valid positive integer.")]
    public int MedicineId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "QuantityOrdered must be at least 1.")]
    public int QuantityOrdered { get; set; }

    [Range(typeof(decimal), "0.01", "99999999.99", ErrorMessage = "UnitCost must be greater than 0.")]
    public decimal? UnitCost { get; set; }
}

public class CreatePurchaseOrderRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "SupplierId must be a valid positive integer.")]
    public int SupplierId { get; set; }

    [Required]
    [MinLength(1, ErrorMessage = "At least one purchase order line is required.")]
    public List<PurchaseOrderLineRequest> Lines { get; set; } = new();
}

public class UpdatePurchaseOrderRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "SupplierId must be a valid positive integer.")]
    public int SupplierId { get; set; }

    [Required]
    [MinLength(1, ErrorMessage = "At least one purchase order line is required.")]
    public List<PurchaseOrderLineRequest> Lines { get; set; } = new();
}

public class CancelPurchaseOrderRequest
{
    [Required(ErrorMessage = "CancellationReason is required.")]
    [MaxLength(250, ErrorMessage = "CancellationReason cannot exceed 250 characters.")]
    public string CancellationReason { get; set; } = string.Empty;
}

public class PurchaseOrderSummaryDto
{
    public int PurchaseOrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public int SupplierId { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public int CreatedBy { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public int? ApprovedBy { get; set; }
    public string? ApprovedByName { get; set; }
    public DateTime? ApprovedDate { get; set; }
    public int? CancelledBy { get; set; }
    public string? CancelledByName { get; set; }
    public DateTime? CancelledDate { get; set; }
    public string? CancellationReason { get; set; }
    public int LineCount { get; set; }
    public int TotalQuantityOrdered { get; set; }
    public int TotalQuantityReceived { get; set; }
    public decimal EstimatedTotal { get; set; }
}

public class PurchaseOrderLineDto
{
    public int PurchaseOrderDetailId { get; set; }
    public int MedicineId { get; set; }
    public string MedicineName { get; set; } = string.Empty;
    public string GenericName { get; set; } = string.Empty;
    public string Strength { get; set; } = string.Empty;
    public string DosageForm { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public int QuantityOrdered { get; set; }
    public int QuantityReceivedSoFar { get; set; }
    public int OutstandingQuantity { get; set; }
    public decimal? UnitCost { get; set; }
    public decimal? LineTotal { get; set; }
}

public class LinkedReceiptSummaryDto
{
    public int StockReceiptId { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public string? SupplierInvoiceNumber { get; set; }
    public DateTime ReceiptDate { get; set; }
    public int TotalQuantityReceived { get; set; }
}

public class PurchaseOrderDetailDto
{
    public int PurchaseOrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public string Status { get; set; } = string.Empty;

    // Printable header fields
    public string PharmacyHeader { get; set; } = string.Empty;
    public DateTime PrintableGeneratedAtUtc { get; set; }

    // Supplier details
    public int SupplierId { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public string SupplierPhone { get; set; } = string.Empty;
    public string? SupplierEmail { get; set; }
    public string? SupplierAddress { get; set; }

    // Audit / Workflow details
    public int CreatedBy { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public int? ApprovedBy { get; set; }
    public string? ApprovedByName { get; set; }
    public DateTime? ApprovedDate { get; set; }
    public int? CancelledBy { get; set; }
    public string? CancelledByName { get; set; }
    public DateTime? CancelledDate { get; set; }
    public string? CancellationReason { get; set; }

    // Totals
    public int TotalQuantityOrdered { get; set; }
    public int TotalQuantityReceived { get; set; }
    public int TotalOutstandingQuantity { get; set; }
    public decimal EstimatedTotal { get; set; }

    public List<PurchaseOrderLineDto> Lines { get; set; } = new();
    public List<LinkedReceiptSummaryDto> Receipts { get; set; } = new();
}

public class SuggestedReorderItemDto
{
    public int MedicineId { get; set; }
    public string MedicineName { get; set; } = string.Empty;
    public string GenericName { get; set; } = string.Empty;
    public string Strength { get; set; } = string.Empty;
    public string DosageForm { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public decimal SellingPrice { get; set; }
    public decimal? LastUnitCost { get; set; }
    public int ReorderLevel { get; set; }
    public int AvailableQuantity { get; set; }
    public int SuggestedQuantity { get; set; }
}
