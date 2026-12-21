using PharmaCare.API.DTOs.Returns;

namespace PharmaCare.API.Interfaces;

/// <summary>
/// Module 4 service contract for 7-day customer returns and returnable-quantity lookup.
/// </summary>
public interface IReturnService
{
    /// <summary>Looks up a sale by receipt number and returns per-line returnable quantities and eligibility.</summary>
    Task<ReturnableSaleResponse> GetReturnableByReceiptAsync(
        string receiptNumber,
        CancellationToken cancellationToken);

    /// <summary>Processes a 7-day customer return, restocking unexpired batches and writing off expired ones.</summary>
    Task<ReturnResponse> CreateAsync(
        CreateReturnRequest request,
        CancellationToken cancellationToken);
}
