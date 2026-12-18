using System.ComponentModel.DataAnnotations;

namespace PharmaCare.API.DTOs.StockReceipts;

public class StockReceiptLineRequest
{
    public int? PurchaseOrderDetailId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "MedicineId must be a valid positive integer.")]
    public int MedicineId { get; set; }

    [Required(ErrorMessage = "BatchNumber is required.")]
    [MaxLength(80, ErrorMessage = "BatchNumber cannot exceed 80 characters.")]
    public string BatchNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "ExpiryDate is required.")]
    public DateOnly ExpiryDate { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "QuantityReceived must be at least 1.")]
    public int QuantityReceived { get; set; }

    [Range(typeof(decimal), "0.01", "99999999.99", ErrorMessage = "CostPrice must be greater than 0.")]
    public decimal CostPrice { get; set; }
}

public class CreateStockReceiptRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "SupplierId must be a valid positive integer.")]
    public int SupplierId { get; set; }

    public int? PurchaseOrderId { get; set; }

    [MaxLength(50, ErrorMessage = "SupplierInvoiceNumber cannot exceed 50 characters.")]
    public string? SupplierInvoiceNumber { get; set; }

    [MaxLength(250, ErrorMessage = "Notes cannot exceed 250 characters.")]
    public string? Notes { get; set; }

    [Required]
    [MinLength(1, ErrorMessage = "At least one receipt line is required.")]
    public List<StockReceiptLineRequest> Lines { get; set; } = new();
}

public class StockReceiptSummaryDto
{
    public int StockReceiptId { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public int SupplierId { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public int? PurchaseOrderId { get; set; }
    public string? OrderNumber { get; set; }
    public string? SupplierInvoiceNumber { get; set; }
    public DateTime ReceiptDate { get; set; }
    public int ReceivedBy { get; set; }
    public string ReceivedByName { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public int LineCount { get; set; }
    public int TotalQuantityReceived { get; set; }
    public decimal TotalCost { get; set; }
}

public class StockReceiptLineDto
{
    public int StockReceiptDetailId { get; set; }
    public int? PurchaseOrderDetailId { get; set; }
    public int MedicineId { get; set; }
    public string MedicineName { get; set; } = string.Empty;
    public string GenericName { get; set; } = string.Empty;
    public string Strength { get; set; } = string.Empty;
    public string DosageForm { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public int? BatchId { get; set; }
    public string BatchNumber { get; set; } = string.Empty;
    public DateOnly ExpiryDate { get; set; }
    public int QuantityReceived { get; set; }
    public int RemainingQuantity { get; set; }
    public decimal CostPrice { get; set; }
    public decimal LineCostTotal { get; set; }
}

public class StockReceiptDetailDto
{
    public int StockReceiptId { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public int SupplierId { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public int? PurchaseOrderId { get; set; }
    public string? OrderNumber { get; set; }
    public string? PurchaseOrderStatus { get; set; }
    public string? SupplierInvoiceNumber { get; set; }
    public DateTime ReceiptDate { get; set; }
    public int ReceivedBy { get; set; }
    public string ReceivedByName { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public int TotalQuantityReceived { get; set; }
    public decimal TotalCost { get; set; }
    public List<StockReceiptLineDto> Lines { get; set; } = new();
}
