using PharmaCare.API.DTOs.PurchaseOrders;

namespace PharmaCare.API.Interfaces;

public interface IPurchaseOrderService
{
    Task<IReadOnlyList<PurchaseOrderSummaryDto>> GetAllAsync(
        string? status,
        int? supplierId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default);

    Task<PurchaseOrderDetailDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PurchaseOrderDetailDto>> GetReceivableAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SuggestedReorderItemDto>> GetSuggestedReorderAsync(CancellationToken cancellationToken = default);

    Task<PurchaseOrderDetailDto> CreateAsync(CreatePurchaseOrderRequest request, CancellationToken cancellationToken = default);

    Task<PurchaseOrderDetailDto> UpdateAsync(int id, UpdatePurchaseOrderRequest request, CancellationToken cancellationToken = default);

    Task DeleteAsync(int id, CancellationToken cancellationToken = default);

    Task<PurchaseOrderDetailDto> ApproveAsync(int id, CancellationToken cancellationToken = default);

    Task<PurchaseOrderDetailDto> CancelAsync(int id, CancelPurchaseOrderRequest request, CancellationToken cancellationToken = default);
}
