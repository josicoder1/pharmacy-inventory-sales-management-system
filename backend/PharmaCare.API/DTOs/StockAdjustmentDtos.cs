using System.ComponentModel.DataAnnotations;

namespace PharmaCare.API.DTOs;

public sealed class CreateStockAdjustmentRequest
{
    [Required, StringLength(30)]
    public string AdjustmentType { get; init; } = string.Empty;

    [Required, StringLength(250, MinimumLength = 1)]
    public string Reason { get; init; } = string.Empty;

    [Required, MinLength(1)]
    public List<StockAdjustmentLineRequest> Details { get; init; } = [];
}

public sealed class StockAdjustmentLineRequest
{
    [Range(1, int.MaxValue)]
    public int BatchId { get; init; }

    public int QuantityChange { get; init; }
}

public sealed record StockAdjustmentDetailResponse(
    int AdjustmentDetailId,
    int BatchId,
    string BatchNumber,
    int QuantityChange);

public sealed record StockAdjustmentResponse(
    int AdjustmentId,
    int PerformedBy,
    string PerformedByName,
    DateTime AdjustmentDate,
    string AdjustmentType,
    string Reason,
    IReadOnlyList<StockAdjustmentDetailResponse> Details);
