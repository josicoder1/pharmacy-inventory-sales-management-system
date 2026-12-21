using System.ComponentModel.DataAnnotations;

namespace PharmaCare.API.DTOs;

public sealed class LoginRequest
{
    [Required, StringLength(50, MinimumLength = 1)]
    public string Username { get; init; } = string.Empty;

    [Required, StringLength(200, MinimumLength = 1)]
    public string Password { get; init; } = string.Empty;
}

public sealed record CurrentUserResponse(
    int UserId,
    string Username,
    string FullName,
    int RoleId,
    string Role,
    bool IsActive);

public sealed record LoginResponse(
    string AccessToken,
    string TokenType,
    DateTime ExpiresAtUtc,
    int UserId,
    string Username,
    string FullName,
    string Role);

public sealed class ChangePasswordRequest
{
    [Required, StringLength(200, MinimumLength = 8)]
    public string CurrentPassword { get; init; } = string.Empty;

    [Required, StringLength(200, MinimumLength = 8)]
    public string NewPassword { get; init; } = string.Empty;
}
