using PharmaCare.API.DTOs.Users;

namespace PharmaCare.API.Interfaces;

public interface IUserService
{
    Task<IReadOnlyList<UserResponse>> GetAllAsync(
        int? roleId,
        bool? isActive,
        string? search,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RoleResponse>> GetRolesAsync(CancellationToken cancellationToken = default);

    Task<UserResponse> GetByIdAsync(int userId, CancellationToken cancellationToken = default);

    Task<UserResponse> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default);

    Task<UserResponse> UpdateAsync(int userId, UpdateUserRequest request, CancellationToken cancellationToken = default);

    Task<UserResponse> SetStatusAsync(int userId, bool isActive, CancellationToken cancellationToken = default);
}
