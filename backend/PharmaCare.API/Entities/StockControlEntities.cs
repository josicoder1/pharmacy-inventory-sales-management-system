namespace PharmaCare.API.Entities;

public class Stocktake
{
    public int StocktakeId { get; set; }
    public int PerformedBy { get; set; }
    public DateTime StocktakeDate { get; set; }
    public string Status { get; set; } = "Draft";
    public string? Notes { get; set; }
    public DateTime? PostedAt { get; set; }

    public User PerformedByUser { get; set; } = null!;
    public ICollection<StocktakeDetail> Details { get; set; } = new List<StocktakeDetail>();
    public StockAdjustment? StockAdjustment { get; set; }
}

public class StocktakeDetail
{
    public int StocktakeDetailId { get; set; }
    public int StocktakeId { get; set; }
    public int BatchId { get; set; }
    public int SystemQuantity { get; set; }
    public int? CountedQuantity { get; set; }
    public int? Variance { get; private set; } // Computed persisted: CountedQuantity - SystemQuantity

    public Stocktake Stocktake { get; set; } = null!;
    public MedicineBatch Batch { get; set; } = null!;
}

public class StockAdjustment
{
    public int AdjustmentId { get; set; }
    public int PerformedBy { get; set; }
    public int? StocktakeId { get; set; }
    public DateTime AdjustmentDate { get; set; }
    public string AdjustmentType { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;

    public User PerformedByUser { get; set; } = null!;
    public Stocktake? Stocktake { get; set; }
    public ICollection<StockAdjustmentDetail> Details { get; set; } = new List<StockAdjustmentDetail>();
}

public class StockAdjustmentDetail
{
    public int AdjustmentDetailId { get; set; }
    public int AdjustmentId { get; set; }
    public int BatchId { get; set; }
    public int QuantityChange { get; set; }

    public StockAdjustment StockAdjustment { get; set; } = null!;
    public MedicineBatch Batch { get; set; } = null!;
}

public class StockMovement
{
    public long MovementId { get; set; }
    public int BatchId { get; set; }
    public int UserId { get; set; }
    public string MovementType { get; set; } = string.Empty;
    public int? StockReceiptDetailId { get; set; }
    public int? SaleBatchAllocationId { get; set; }
    public int? SaleCancellationId { get; set; }
    public int? CustomerReturnDetailId { get; set; }
    public int? StockAdjustmentDetailId { get; set; }
    public int QuantityChange { get; set; }
    public DateTime MovementDate { get; set; }
    public string? Notes { get; set; }

    public MedicineBatch Batch { get; set; } = null!;
    public User User { get; set; } = null!;
    public StockReceiptDetail? StockReceiptDetail { get; set; }
    public SaleBatchAllocation? SaleBatchAllocation { get; set; }
    public SaleCancellation? SaleCancellation { get; set; }
    public CustomerReturnDetail? CustomerReturnDetail { get; set; }
    public StockAdjustmentDetail? StockAdjustmentDetail { get; set; }
}
