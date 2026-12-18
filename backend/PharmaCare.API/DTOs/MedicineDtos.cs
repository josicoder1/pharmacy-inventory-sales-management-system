using System.ComponentModel.DataAnnotations;

namespace PharmaCare.API.DTOs;

public sealed class SaveMedicineRequest
{
    [Range(1, int.MaxValue)]
    public int CategoryId { get; init; }

    [Required, StringLength(150)]
    public string MedicineName { get; init; } = string.Empty;

    [Required, StringLength(150)]
    public string GenericName { get; init; } = string.Empty;

    [Required, StringLength(50)]
    public string Strength { get; init; } = string.Empty;

    [Required, StringLength(50)]
    public string DosageForm { get; init; } = string.Empty;

    [Required, StringLength(30)]
    public string Unit { get; init; } = string.Empty;

    [Range(typeof(decimal), "0.01", "99999999")]
    public decimal SellingPrice { get; init; }

    [Range(0, int.MaxValue)]
    public int ReorderLevel { get; init; }

    public bool IsPrescriptionOnly { get; init; }
}

public sealed class SetActiveRequest
{
    public bool IsActive { get; init; }
}

public sealed record MedicineResponse(
    int MedicineId,
    int CategoryId,
    string CategoryName,
    string MedicineName,
    string GenericName,
    string Strength,
    string DosageForm,
    string Unit,
    decimal SellingPrice,
    int ReorderLevel,
    bool IsPrescriptionOnly,
    bool IsActive);

public sealed record BatchAvailabilityResponse(
    int BatchId,
    string BatchNumber,
    DateOnly ExpiryDate,
    int RemainingQuantity);

public sealed record MedicineAvailabilityResponse(
    int MedicineId,
    int AvailableQuantity,
    IReadOnlyList<BatchAvailabilityResponse>? Batches);
