namespace PharmaCare.API.Entities;

public class Sale
{
    public int SaleId { get; set; }
    public int UserId { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public DateTime SaleDate { get; set; }
    public decimal Subtotal { get; set; }
    public decimal DiscountPercent { get; set; }
    public decimal DiscountAmount { get; set; }
    public int? DiscountApprovedBy { get; set; }
    public string? DiscountReason { get; set; }
    public decimal VATRate { get; set; }
    public decimal VATAmount { get; set; }
    public decimal GrandTotal { get; set; }
    public string Status { get; set; } = "Completed";

    public User User { get; set; } = null!;
    public User? DiscountApprovedByUser { get; set; }
    public ICollection<SaleDetail> Details { get; set; } = new List<SaleDetail>();
    public SalePayment? Payment { get; set; }
    public SaleCancellation? Cancellation { get; set; }
    public ICollection<CustomerReturn> Returns { get; set; } = new List<CustomerReturn>();
}

public class SaleDetail
{
    public int SaleDetailId { get; set; }
    public int SaleId { get; set; }
    public int MedicineId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
    public string? PrescriptionReferenceNumber { get; set; }

    public Sale Sale { get; set; } = null!;
    public Medicine Medicine { get; set; } = null!;
    public ICollection<SaleBatchAllocation> BatchAllocations { get; set; } = new List<SaleBatchAllocation>();
}

public class SaleBatchAllocation
{
    public int AllocationId { get; set; }
    public int SaleDetailId { get; set; }
    public int BatchId { get; set; }
    public int QuantityAllocated { get; set; }

    public SaleDetail SaleDetail { get; set; } = null!;
    public MedicineBatch Batch { get; set; } = null!;
}

public class SalePayment
{
    public int PaymentId { get; set; }
    public int SaleId { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public decimal AmountReceived { get; set; }
    public decimal ChangeAmount { get; set; }
    public string? PaymentReference { get; set; }
    public DateTime PaymentDate { get; set; }

    public Sale Sale { get; set; } = null!;
}

public class SaleCancellation
{
    public int CancellationId { get; set; }
    public int SaleId { get; set; }
    public int CancelledBy { get; set; }
    public string CancellationReason { get; set; } = string.Empty;
    public DateTime CancellationDate { get; set; }

    public Sale Sale { get; set; } = null!;
    public User CancelledByUser { get; set; } = null!;
}

public class CustomerReturn
{
    public int ReturnId { get; set; }
    public int SaleId { get; set; }
    public int ProcessedBy { get; set; }
    public string ReturnNumber { get; set; } = string.Empty;
    public string ReturnReason { get; set; } = string.Empty;
    public DateTime ReturnDate { get; set; }
    public decimal TotalRefund { get; set; }

    public Sale Sale { get; set; } = null!;
    public User ProcessedByUser { get; set; } = null!;
    public ICollection<CustomerReturnDetail> Details { get; set; } = new List<CustomerReturnDetail>();
}

public class CustomerReturnDetail
{
    public int ReturnDetailId { get; set; }
    public int ReturnId { get; set; }
    public int SaleDetailId { get; set; }
    public int BatchId { get; set; }
    public int QuantityReturned { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal RefundAmount { get; set; }
    public bool IsUnopenedConfirmed { get; set; }
    public int RestockedQuantity { get; set; }
    public int WriteOffQuantity { get; set; }

    public CustomerReturn CustomerReturn { get; set; } = null!;
    public SaleDetail SaleDetail { get; set; } = null!;
    public MedicineBatch Batch { get; set; } = null!;
}
