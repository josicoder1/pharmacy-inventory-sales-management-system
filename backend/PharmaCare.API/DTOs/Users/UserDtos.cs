using System.ComponentModel.DataAnnotations;

namespace PharmaCare.API.DTOs.Users;

public sealed class CreateUserRequest
{
    [Required(ErrorMessage = "Username is required.")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Username must be between 3 and 50 characters.")]
    public string Username { get; init; } = string.Empty;

    [Required(ErrorMessage = "FullName is required.")]
    [StringLength(120, MinimumLength = 1, ErrorMessage = "FullName must be between 1 and 120 characters.")]
    public string FullName { get; init; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "A valid RoleId must be selected.")]
    public int RoleId { get; init; }

    [Required(ErrorMessage = "Password is required.")]
    [StringLength(200, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters long.")]
    public string Password { get; init; } = string.Empty;
}

public sealed class UpdateUserRequest
{
    [Required(ErrorMessage = "Username is required.")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Username must be between 3 and 50 characters.")]
    public string Username { get; init; } = string.Empty;

    [Required(ErrorMessage = "FullName is required.")]
    [StringLength(120, MinimumLength = 1, ErrorMessage = "FullName must be between 1 and 120 characters.")]
    public string FullName { get; init; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "A valid RoleId must be selected.")]
    public int RoleId { get; init; }
}

public sealed class UpdateUserStatusRequest
{
    public bool IsActive { get; init; }
}

public sealed record UserResponse(
    int UserId,
    string Username,
    string FullName,
    int RoleId,
    string RoleName,
    bool IsActive,
    DateTime CreatedAt);

public sealed record RoleResponse(
    int RoleId,
    string RoleName,
    string? Description);
