using System.ComponentModel.DataAnnotations;

namespace PharmaCare.API.DTOs.Suppliers;

public sealed class SaveSupplierRequest
{
    [Required(ErrorMessage = "Supplier name is required.")]
    [StringLength(150, MinimumLength = 1, ErrorMessage = "Supplier name must be between 1 and 150 characters.")]
    public string SupplierName { get; init; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required.")]
    [StringLength(30, MinimumLength = 1, ErrorMessage = "Phone number must be between 1 and 30 characters.")]
    public string PhoneNumber { get; init; } = string.Empty;

    [EmailAddress(ErrorMessage = "Invalid email address format.")]
    [StringLength(120, ErrorMessage = "Email cannot exceed 120 characters.")]
    public string? Email { get; init; }

    [StringLength(250, ErrorMessage = "Address cannot exceed 250 characters.")]
    public string? Address { get; init; }

    public bool IsActive { get; init; } = true;
}

public sealed class UpdateSupplierStatusRequest
{
    public bool IsActive { get; init; }
}

public sealed record SupplierResponse(
    int SupplierId,
    string SupplierName,
    string PhoneNumber,
    string? Email,
    string? Address,
    bool IsActive,
    DateTime CreatedAt);
