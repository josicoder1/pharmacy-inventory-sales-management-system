using System.ComponentModel.DataAnnotations;

namespace PharmaCare.API.DTOs.StockControl;

public class StocktakeCountLineRequest
{
    [Required] public int StocktakeDetailId { get; set; }
    [Range(0, int.MaxValue, ErrorMessage = "Counted quantity cannot be negative.")]
    public int CountedQuantity { get; set; }
}

public class SaveStocktakeCountsRequest
{
    [Required, MinLength(1, ErrorMessage = "At least one line is required.")]
    public List<StocktakeCountLineRequest> Lines { get; set; } = new();
}

public record StocktakeLineResponse(
    int StocktakeDetailId, int BatchId, int MedicineId, string MedicineName,
    string BatchNumber, DateOnly ExpiryDate, int SystemQuantity,
    int? CountedQuantity, int? Variance);

public record StocktakeSummaryResponse(
    int StocktakeId, DateTime StocktakeDate, string Status, DateTime? PostedAt,
    int TotalLines, int CountedLines);

public record StocktakeResponse(
    int StocktakeId, DateTime StocktakeDate, string Status, DateTime? PostedAt,
    int TotalLines, int CountedLines, List<StocktakeLineResponse> Lines);
