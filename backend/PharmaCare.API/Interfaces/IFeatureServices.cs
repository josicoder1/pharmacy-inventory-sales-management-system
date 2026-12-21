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

/// <summary>
/// Module 4 service contract for POS sales, FEFO allocation, receipts, history, and same-day cancellations.
/// </summary>
public interface ISalesService
{
    /// <summary>Records an atomic multi-item sale with FEFO batch deduction and payment validation.</summary>
    Task<SaleResponse> CreateAsync(CreateSaleRequest request, CancellationToken cancellationToken);

    /// <summary>Generates or reprints a sale receipt without modifying inventory.</summary>
    Task<SaleReceiptResponse> GetReceiptAsync(
        int saleId,
        bool reprint,
        CancellationToken cancellationToken);

    /// <summary>Returns filtered sales history (strictly scoped to own sales for Cashiers).</summary>
    Task<IReadOnlyList<SaleSummaryResponse>> GetAllAsync(
        DateTime? fromDate,
        DateTime? toDate,
        int? cashierUserId,
        string? status,
        string? receiptNumber,
        CancellationToken cancellationToken);

    /// <summary>Returns full sale details including allocations, payment, cancellation, and returns.</summary>
    Task<SaleDetailFullResponse> GetByIdAsync(int saleId, CancellationToken cancellationToken);

    /// <summary>Cancels a same-day completed sale and restores allocated batch quantities.</summary>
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
