using PharmaCare.API.DTOs;

namespace PharmaCare.API.Interfaces;

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<CurrentUserResponse> GetCurrentUserAsync(int userId, CancellationToken cancellationToken);
    Task ChangePasswordAsync(int userId, ChangePasswordRequest request, CancellationToken cancellationToken);
}

public interface IMedicineService
{
    Task<IReadOnlyList<MedicineResponse>> GetAsync(string? search, CancellationToken cancellationToken);
    Task<MedicineResponse> GetByIdAsync(int medicineId, CancellationToken cancellationToken);
    Task<MedicineResponse> CreateAsync(SaveMedicineRequest request, CancellationToken cancellationToken);
    Task<MedicineResponse> UpdateAsync(int medicineId, SaveMedicineRequest request, CancellationToken cancellationToken);
    Task SetActiveAsync(int medicineId, bool isActive, CancellationToken cancellationToken);
    Task<MedicineAvailabilityResponse> GetAvailabilityAsync(
        int medicineId,
        bool includeBatches,
        CancellationToken cancellationToken);
}

public interface ISalesService
{
    Task<SaleResponse> CreateAsync(CreateSaleRequest request, CancellationToken cancellationToken);
    Task<SaleReceiptResponse> GetReceiptAsync(
        int saleId,
        bool reprint,
        CancellationToken cancellationToken);
    Task<IReadOnlyList<SaleSummaryResponse>> GetAllAsync(
        DateTime? fromDate,
        DateTime? toDate,
        int? cashierUserId,
        string? status,
        string? receiptNumber,
        CancellationToken cancellationToken);
    Task<SaleDetailFullResponse> GetByIdAsync(int saleId, CancellationToken cancellationToken);
    Task<CancelSaleResponse> CancelAsync(
        int saleId,
        CancelSaleRequest request,
        CancellationToken cancellationToken);
}

public interface IStockAdjustmentService
{
    Task<StockAdjustmentResponse> CreateAsync(
        CreateStockAdjustmentRequest request,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<StockAdjustmentResponse>> GetHistoryAsync(
        CancellationToken cancellationToken);
}
