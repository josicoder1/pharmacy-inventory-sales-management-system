using PharmaCare.API.DTOs.Reports;
using PharmaCare.API.DTOs.StockControl;

namespace PharmaCare.API.Interfaces;

public interface IStocktakeService
{
    Task<StocktakeResponse> CreateAsync(CancellationToken ct = default);
    Task<List<StocktakeSummaryResponse>> GetAllAsync(CancellationToken ct = default);
    Task<StocktakeResponse> GetByIdAsync(int id, CancellationToken ct = default);
    Task<StocktakeResponse> SaveCountsAsync(int id, SaveStocktakeCountsRequest request, CancellationToken ct = default);
    Task<StocktakeResponse> PostAsync(int id, CancellationToken ct = default);
}

public interface IMovementHistoryService
{
    Task<MovementHistoryResponse> GetByMedicineAsync(int medicineId, DateOnly? fromDate, DateOnly? toDate, CancellationToken ct = default);
}

public interface IAlertService
{
    Task<LowStockAlertResponse> GetLowStockAsync(CancellationToken ct = default);
    Task<ExpiryAlertResponse> GetExpiryAsync(CancellationToken ct = default);
}

public interface IReportService
{
    Task<DailySalesReportResponse> GetDailySalesAsync(DateOnly? date, CancellationToken ct = default);
    Task<MonthlySalesReportResponse> GetMonthlySalesAsync(int year, int month, CancellationToken ct = default);
    Task<StockValueReportResponse> GetStockValueAsync(int? categoryId, CancellationToken ct = default);
    Task<PurchaseReportResponse> GetPurchasesAsync(DateOnly fromDate, DateOnly toDate, CancellationToken ct = default);
    Task<DashboardSummaryResponse> GetDashboardSummaryAsync(CancellationToken ct = default);
    Task<ShiftSummaryResponse> GetMyShiftSummaryAsync(DateOnly? date, CancellationToken ct = default);
}
