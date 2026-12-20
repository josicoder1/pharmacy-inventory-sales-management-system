using PharmaCare.API.DTOs.StockReceipts;

namespace PharmaCare.API.Interfaces;

public interface IStockReceiptService
{
    Task<IReadOnlyList<StockReceiptSummaryDto>> GetAllAsync(
        int? supplierId,
        int? purchaseOrderId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default);

    Task<StockReceiptDetailDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<StockReceiptDetailDto> CreateAsync(CreateStockReceiptRequest request, CancellationToken cancellationToken = default);
}
