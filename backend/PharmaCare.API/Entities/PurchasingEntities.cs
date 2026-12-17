namespace PharmaCare.API.Entities;

public class PurchaseOrder
{
    public int PurchaseOrderId { get; set; }
    public int SupplierId { get; set; }
    public int CreatedBy { get; set; }
    public int? ApprovedBy { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public DateTime? ApprovedDate { get; set; }
    public string Status { get; set; } = "Draft";
    public string? CancellationReason { get; set; }
    public int? CancelledBy { get; set; }
    public DateTime? CancelledDate { get; set; }

    public Supplier Supplier { get; set; } = null!;
    public User CreatedByUser { get; set; } = null!;
    public User? ApprovedByUser { get; set; }
    public User? CancelledByUser { get; set; }
    public ICollection<PurchaseOrderDetail> Details { get; set; } = new List<PurchaseOrderDetail>();
    public ICollection<StockReceipt> StockReceipts { get; set; } = new List<StockReceipt>();
}

public class PurchaseOrderDetail
{
    public int PurchaseOrderDetailId { get; set; }
    public int PurchaseOrderId { get; set; }
    public int MedicineId { get; set; }
    public int QuantityOrdered { get; set; }
    public decimal? UnitCost { get; set; }

    public PurchaseOrder PurchaseOrder { get; set; } = null!;
    public Medicine Medicine { get; set; } = null!;
    public ICollection<StockReceiptDetail> StockReceiptDetails { get; set; } = new List<StockReceiptDetail>();
}

public class StockReceipt
{
    public int StockReceiptId { get; set; }
    public int SupplierId { get; set; }
    public int? PurchaseOrderId { get; set; }
    public int ReceivedBy { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public string? SupplierInvoiceNumber { get; set; }
    public DateTime ReceiptDate { get; set; }
    public string? Notes { get; set; }

    public Supplier Supplier { get; set; } = null!;
    public PurchaseOrder? PurchaseOrder { get; set; }
    public User ReceivedByUser { get; set; } = null!;
    public ICollection<StockReceiptDetail> Details { get; set; } = new List<StockReceiptDetail>();
}

public class StockReceiptDetail
{
    public int StockReceiptDetailId { get; set; }
    public int StockReceiptId { get; set; }
    public int? PurchaseOrderDetailId { get; set; }
    public int MedicineId { get; set; }
    public int QuantityReceived { get; set; }

    public StockReceipt StockReceipt { get; set; } = null!;
    public PurchaseOrderDetail? PurchaseOrderDetail { get; set; }
    public Medicine Medicine { get; set; } = null!;
    public MedicineBatch? Batch { get; set; }
}

public class MedicineBatch
{
    public int BatchId { get; set; }
    public int StockReceiptDetailId { get; set; }
    public int MedicineId { get; set; }
    public string BatchNumber { get; set; } = string.Empty;
    public DateOnly ExpiryDate { get; set; }
    public int RemainingQuantity { get; set; }
    public decimal CostPrice { get; set; }
    public DateTime CreatedAt { get; set; }

    public StockReceiptDetail StockReceiptDetail { get; set; } = null!;
    public Medicine Medicine { get; set; } = null!;
    public ICollection<SaleBatchAllocation> SaleBatchAllocations { get; set; } = new List<SaleBatchAllocation>();
    public ICollection<StockMovement> StockMovements { get; set; } = new List<StockMovement>();
}
