using System.ComponentModel.DataAnnotations;

namespace PharmaCare.API.DTOs.Settings;

public sealed class UpdateSystemSettingsRequest
{
    [Range(typeof(decimal), "0", "100", ErrorMessage = "VATRate must be between 0 and 100.")]
    public decimal VATRate { get; init; }

    [Range(1, 365, ErrorMessage = "NearExpiryDays must be between 1 and 365.")]
    public int NearExpiryDays { get; init; }

    [Range(typeof(decimal), "0", "100", ErrorMessage = "MaxCashierDiscount must be between 0 and 100.")]
    public decimal MaxCashierDiscount { get; init; }

    [MaxLength(250, ErrorMessage = "ReceiptHeader cannot exceed 250 characters.")]
    public string? ReceiptHeader { get; init; }
}

public sealed record SystemSettingsResponse(
    byte SettingId,
    decimal VATRate,
    int NearExpiryDays,
    decimal MaxCashierDiscount,
    string? ReceiptHeader,
    int? UpdatedBy,
    string? UpdatedByName,
    DateTime UpdatedAt);
