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
    decimal Subtotal,
    decimal DiscountPercent,
    decimal DiscountAmount,
    decimal VATRate,
    decimal VATAmount,
    decimal GrandTotal,
    string PaymentMethod,
    decimal AmountReceived,
    decimal ChangeAmount,
    bool Reprint,
    IReadOnlyList<SaleReceiptItemResponse> Items);
