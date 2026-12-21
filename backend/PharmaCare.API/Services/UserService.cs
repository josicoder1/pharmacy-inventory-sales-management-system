using Microsoft.EntityFrameworkCore;
using PharmaCare.API.Data;
using PharmaCare.API.DTOs.Users;
using PharmaCare.API.Entities;
using PharmaCare.API.Helpers;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Services;

public sealed class UserService : IUserService
{
    private readonly PharmacyDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _audit;

    public UserService(PharmacyDbContext db, ICurrentUserService currentUser, IAuditService audit)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
    }

    public async Task<IReadOnlyList<UserResponse>> GetAllAsync(
        int? roleId,
        bool? isActive,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Users
            .AsNoTracking()
            .Include(u => u.Role)
            .AsQueryable();

        if (roleId.HasValue)
            query = query.Where(u => u.RoleId == roleId.Value);

        if (isActive.HasValue)
            query = query.Where(u => u.IsActive == isActive.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(u =>
                u.Username.Contains(term) ||
                u.FullName.Contains(term));
        }

        return await query
            .OrderBy(u => u.Username)
            .Select(u => new UserResponse(
                u.UserId,
                u.Username,
                u.FullName,
                u.RoleId,
                u.Role.RoleName,
                u.IsActive,
                u.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<RoleResponse>> GetRolesAsync(CancellationToken cancellationToken = default)
    {
        return await _db.UserRoles
            .AsNoTracking()
            .OrderBy(r => r.RoleId)
            .Select(r => new RoleResponse(r.RoleId, r.RoleName, r.Description))
            .ToListAsync(cancellationToken);
    }

    public async Task<UserResponse> GetByIdAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await _db.Users
            .AsNoTracking()
            .Include(u => u.Role)
            .SingleOrDefaultAsync(u => u.UserId == userId, cancellationToken)
            ?? throw new KeyNotFoundException($"User {userId} was not found.");

        return Map(user);
    }

    public async Task<UserResponse> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        var username = request.Username.Trim();
        var fullName = request.FullName.Trim();

        if (string.IsNullOrWhiteSpace(username))
            throw new ArgumentException("Username is required.");

        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("FullName is required.");

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
            throw new ArgumentException("Password must be at least 8 characters long.");

        await EnsureUsernameUniqueAsync(username, null, cancellationToken);
        var role = await GetRequiredRoleAsync(request.RoleId, cancellationToken);

        var user = new User
        {
            Username = username,
            FullName = fullName,
            RoleId = role.RoleId,
            PasswordHash = PasswordHasher.Hash(request.Password),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(
            _currentUser.UserId,
            "CREATE",
            "Users",
            user.UserId.ToString(),
            oldValue: null,
            newValue: new { user.Username, user.FullName, user.RoleId, RoleName = role.RoleName, user.IsActive },
            cancellationToken);

        return new UserResponse(
            user.UserId,
            user.Username,
            user.FullName,
            user.RoleId,
            role.RoleName,
            user.IsActive,
            user.CreatedAt);
    }

    public async Task<UserResponse> UpdateAsync(int userId, UpdateUserRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _db.Users
            .Include(u => u.Role)
            .SingleOrDefaultAsync(u => u.UserId == userId, cancellationToken)
            ?? throw new KeyNotFoundException($"User {userId} was not found.");

        var username = request.Username.Trim();
        var fullName = request.FullName.Trim();

        if (string.IsNullOrWhiteSpace(username))
            throw new ArgumentException("Username is required.");

        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("FullName is required.");

        await EnsureUsernameUniqueAsync(username, userId, cancellationToken);
        var role = await GetRequiredRoleAsync(request.RoleId, cancellationToken);

        var oldValue = new
        {
            user.Username,
            user.FullName,
            user.RoleId,
            RoleName = user.Role.RoleName
        };

        user.Username = username;
        user.FullName = fullName;
        user.RoleId = role.RoleId;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(
            _currentUser.UserId,
            "UPDATE",
            "Users",
            user.UserId.ToString(),
            oldValue: oldValue,
            newValue: new { user.Username, user.FullName, user.RoleId, RoleName = role.RoleName },
            cancellationToken);

        return new UserResponse(
            user.UserId,
            user.Username,
            user.FullName,
            user.RoleId,
            role.RoleName,
            user.IsActive,
            user.CreatedAt);
    }

    public async Task<UserResponse> SetStatusAsync(int userId, bool isActive, CancellationToken cancellationToken = default)
    {
        var user = await _db.Users
            .Include(u => u.Role)
            .SingleOrDefaultAsync(u => u.UserId == userId, cancellationToken)
            ?? throw new KeyNotFoundException($"User {userId} was not found.");

        if (!isActive && _currentUser.UserId == userId)
            throw new InvalidOperationException("You cannot deactivate your own account.");

        var wasActive = user.IsActive;
        user.IsActive = isActive;
        await _db.SaveChangesAsync(cancellationToken);

        if (wasActive != isActive)
        {
            await _audit.LogAsync(
                _currentUser.UserId,
                isActive ? "ACTIVATE" : "DEACTIVATE",
                "Users",
                user.UserId.ToString(),
                oldValue: new { IsActive = wasActive },
                newValue: new { IsActive = isActive },
                cancellationToken);
        }

        return Map(user);
    }

    private async Task EnsureUsernameUniqueAsync(string username, int? exceptUserId, CancellationToken cancellationToken)
    {
        var normalized = username.ToLower();
        var exists = await _db.Users.AnyAsync(
            u => u.Username.ToLower() == normalized &&
                 (!exceptUserId.HasValue || u.UserId != exceptUserId.Value),
            cancellationToken);

        if (exists)
            throw new InvalidOperationException("Username already exists");
    }

    private async Task<UserRole> GetRequiredRoleAsync(int roleId, CancellationToken cancellationToken)
    {
        return await _db.UserRoles
            .AsNoTracking()
            .SingleOrDefaultAsync(r => r.RoleId == roleId, cancellationToken)
            ?? throw new ArgumentException($"Role {roleId} does not exist.");
    }

    private static UserResponse Map(User user) => new(
        user.UserId,
        user.Username,
        user.FullName,
        user.RoleId,
        user.Role.RoleName,
        user.IsActive,
        user.CreatedAt);
}
