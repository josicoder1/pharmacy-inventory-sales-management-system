namespace PharmaCare.API.DTOs.StockControl;

public record StockMovementLineResponse(
    long MovementId, DateTime MovementDate, string MovementType, string Label,
    int QuantityChange, int BatchId, string BatchNumber,
    int? UserId, string? Username, string? Notes);

public record MovementHistoryResponse(
    int MedicineId, string MedicineName, DateOnly? FromDate, DateOnly? ToDate,
    int CurrentStock, List<StockMovementLineResponse> Movements);

public record LowStockItemResponse(
    int MedicineId, string MedicineName, int AvailableQuantity,
    int ReorderLevel, int SuggestedOrderQuantity);

public record LowStockAlertResponse(
    DateTime GeneratedAt, int Count, List<LowStockItemResponse> Items, string? Message);

public record ExpiryAlertItemResponse(
    int BatchId, int MedicineId, string MedicineName, string BatchNumber,
    DateOnly ExpiryDate, int RemainingQuantity, int DaysToExpiry, string Status);

public record ExpiryAlertResponse(
    DateTime GeneratedAt, int NearExpiryDays, int ExpiredCount, int NearExpiryCount,
    List<ExpiryAlertItemResponse> Items, string? Message);
