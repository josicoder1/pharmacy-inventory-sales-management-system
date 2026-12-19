using System.ComponentModel.DataAnnotations;

namespace PharmaCare.API.DTOs;

public sealed class CreateSaleRequest
{
    [Required, MinLength(1)]
    public List<SaleItemRequest> Items { get; init; } = [];

    [Range(typeof(decimal), "0", "100")]
    public decimal DiscountPercent { get; init; }

    [StringLength(250)]
    public string? DiscountReason { get; init; }

    [StringLength(50)]
    public string? ApproverUsername { get; init; }

    [StringLength(100)]
    public string? ApproverPassword { get; init; }

    [StringLength(80)]
    public string? PrescriptionReferenceNumber { get; init; }

    [Required]
    public string PaymentMethod { get; init; } = string.Empty;

    [Range(typeof(decimal), "0", "999999999")]
    public decimal AmountReceived { get; init; }

    [StringLength(100)]
    public string? PaymentReference { get; init; }
}

public sealed class SaleItemRequest
{
    [Range(1, int.MaxValue)]
    public int MedicineId { get; init; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; init; }

    [StringLength(80)]
    public string? PrescriptionReferenceNumber { get; init; }
}

public sealed record SaleResponse(
    int SaleId,
    string ReceiptNumber,
    DateTime SaleDate,
    decimal Subtotal,
    decimal DiscountPercent,
    decimal DiscountAmount,
    decimal VATRate,
    decimal VATAmount,
    decimal GrandTotal,
    string PaymentMethod,
    decimal AmountReceived,
    decimal ChangeAmount);

public sealed record SaleReceiptItemResponse(
    string MedicineName,
    string Strength,
    string DosageForm,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal);

public sealed record SaleReceiptResponse(
    int SaleId,
    string ReceiptNumber,
    DateTime SaleDate,
    string ReceiptHeader,
    int CashierUserId,
    string CashierName,
    decimal Subtotal,
    decimal DiscountPercent,
    decimal DiscountAmount,
    decimal VATRate,
    decimal VATAmount,
    decimal GrandTotal,
    string PaymentMethod,
    string? PaymentReference,
    decimal AmountReceived,
    decimal ChangeAmount,
    bool IsReprint,
    IReadOnlyList<SaleReceiptItemResponse> Items);

public sealed record SaleSummaryResponse(
    int SaleId,
    string ReceiptNumber,
    DateTime SaleDate,
    int CashierUserId,
    string CashierName,
    decimal Subtotal,
    decimal DiscountPercent,
    decimal DiscountAmount,
    decimal VATAmount,
    decimal GrandTotal,
    string Status,
    string PaymentMethod,
    int ItemCount);

public sealed record SaleBatchAllocationResponse(
    int AllocationId,
    int BatchId,
    string BatchNumber,
    DateOnly ExpiryDate,
    int QuantityAllocated);

public sealed record SaleDetailLineResponse(
    int SaleDetailId,
    int MedicineId,
    string MedicineName,
    string Strength,
    string DosageForm,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal,
    string? PrescriptionReferenceNumber,
    IReadOnlyList<SaleBatchAllocationResponse> BatchAllocations);

public sealed record SalePaymentResponse(
    int PaymentId,
    string PaymentMethod,
    decimal AmountReceived,
    decimal ChangeAmount,
    string? PaymentReference,
    DateTime PaymentDate);

public sealed record SaleCancellationResponse(
    int CancellationId,
    int CancelledBy,
    string CancelledByName,
    string CancellationReason,
    DateTime CancellationDate);

public sealed record SaleReturnSummaryResponse(
    int ReturnId,
    string ReturnNumber,
    DateTime ReturnDate,
    int ProcessedBy,
    string ProcessedByName,
    string ReturnReason,
    decimal TotalRefund);

public sealed record SaleDetailFullResponse(
    int SaleId,
    string ReceiptNumber,
    DateTime SaleDate,
    int CashierUserId,
    string CashierName,
    decimal Subtotal,
    decimal DiscountPercent,
    decimal DiscountAmount,
    int? DiscountApprovedBy,
    string? DiscountApprovedByName,
    string? DiscountReason,
    decimal VATRate,
    decimal VATAmount,
    decimal GrandTotal,
    string Status,
    SalePaymentResponse? Payment,
    SaleCancellationResponse? Cancellation,
    IReadOnlyList<SaleDetailLineResponse> Details,
    IReadOnlyList<SaleReturnSummaryResponse> Returns);

public sealed class CancelSaleRequest
{
    [Required]
    [StringLength(250, MinimumLength = 1)]
    public string CancellationReason { get; init; } = string.Empty;
}

public sealed record CancelSaleResponse(
    int SaleId,
    string ReceiptNumber,
    string Status,
    int CancellationId,
    string CancellationReason,
    DateTime CancellationDate,
    int RestoredBatchesCount,
    int RestoredTotalQuantity);
