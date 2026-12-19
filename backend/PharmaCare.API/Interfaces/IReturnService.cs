using PharmaCare.API.DTOs.Returns;

namespace PharmaCare.API.Interfaces;

public interface IReturnService
{
    Task<ReturnableSaleResponse> GetReturnableByReceiptAsync(
        string receiptNumber,
        CancellationToken cancellationToken);

    Task<ReturnResponse> CreateAsync(
        CreateReturnRequest request,
        CancellationToken cancellationToken);
}
