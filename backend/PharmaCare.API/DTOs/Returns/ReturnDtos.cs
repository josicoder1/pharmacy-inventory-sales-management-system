using System.ComponentModel.DataAnnotations;

namespace PharmaCare.API.DTOs.Returns;

public sealed record ReturnableItemResponse(
    int SaleDetailId,
    int MedicineId,
    string MedicineName,
    string Strength,
    string DosageForm,
    decimal UnitPrice,
    int SoldQty,
    int AlreadyReturnedQty,
    int ReturnableQty);

public sealed record ReturnableSaleResponse(
    int SaleId,
    string ReceiptNumber,
    DateTime SaleDate,
    string Status,
    bool IsEligible,
    string? EligibilityReason,
    IReadOnlyList<ReturnableItemResponse> Items);

public sealed class CreateReturnRequest
{
    [Range(1, int.MaxValue)]
    public int SaleId { get; init; }

    [Required]
    [StringLength(250, MinimumLength = 1)]
    public string ReturnReason { get; init; } = string.Empty;

    [Required, MinLength(1)]
    public List<ReturnItemRequest> Items { get; init; } = [];
}

public sealed class ReturnItemRequest
{
    [Range(1, int.MaxValue)]
    public int SaleDetailId { get; init; }

    [Range(1, int.MaxValue)]
    public int QuantityReturned { get; init; }

    public bool IsUnopenedConfirmed { get; init; }
}

public sealed record ReturnDetailLineResponse(
    int ReturnDetailId,
    int SaleDetailId,
    int MedicineId,
    string MedicineName,
    int BatchId,
    string BatchNumber,
    int QuantityReturned,
    decimal UnitPrice,
    decimal RefundAmount,
    bool IsUnopenedConfirmed,
    int RestockedQuantity,
    int WriteOffQuantity);

public sealed record ReturnResponse(
    int ReturnId,
    int SaleId,
    string ReceiptNumber,
    string ReturnNumber,
    string ReturnReason,
    DateTime ReturnDate,
    int ProcessedBy,
    decimal TotalRefund,
    IReadOnlyList<ReturnDetailLineResponse> Details);
