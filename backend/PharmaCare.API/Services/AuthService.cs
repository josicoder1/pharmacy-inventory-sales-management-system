using Microsoft.EntityFrameworkCore;
using PharmaCare.API.Data;
using PharmaCare.API.DTOs;
using PharmaCare.API.Helpers;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Services;

public sealed class AuthService : IAuthService
{
    private readonly PharmacyDbContext _db;
    private readonly JwtTokenHelper _tokens;
    private readonly ISessionTracker _sessions;
    private readonly IAuditService _audit;

    public AuthService(
        PharmacyDbContext db,
        JwtTokenHelper tokens,
        ISessionTracker sessions,
        IAuditService audit)
    {
        _db = db;
        _tokens = tokens;
        _sessions = sessions;
        _audit = audit;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var username = request.Username.Trim();
        var user = await _db.Users
            .Include(x => x.Role)
            .SingleOrDefaultAsync(x => x.Username == username, cancellationToken);

        if (user is null || !PasswordHasher.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Invalid username or password");

        if (!user.IsActive)
            throw new UnauthorizedAccessException("Account is inactive");

        var token = _tokens.GenerateToken(user, user.Role.RoleName);
        _sessions.StartSession(token.SessionId);
        await _audit.LogAsync(user.UserId, "LOGIN", "Users", user.UserId.ToString(), cancellationToken: cancellationToken);

        return new LoginResponse(
            token.Token,
            "Bearer",
            token.ExpiresAtUtc,
            user.UserId,
            user.Username,
            user.FullName,
            user.Role.RoleName);
    }

    public async Task<CurrentUserResponse> GetCurrentUserAsync(int userId, CancellationToken cancellationToken)
    {
        var user = await _db.Users
            .AsNoTracking()
            .Include(x => x.Role)
            .SingleOrDefaultAsync(x => x.UserId == userId, cancellationToken)
            ?? throw new KeyNotFoundException("User was not found.");

        if (!user.IsActive)
            throw new UnauthorizedAccessException("Account is inactive");

        return new CurrentUserResponse(
            user.UserId,
            user.Username,
            user.FullName,
            user.RoleId,
            user.Role.RoleName,
            user.IsActive);
    }

    public async Task ChangePasswordAsync(
        int userId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _db.Users.SingleOrDefaultAsync(x => x.UserId == userId, cancellationToken)
            ?? throw new KeyNotFoundException("User was not found.");

        if (!PasswordHasher.Verify(request.CurrentPassword, user.PasswordHash))
            throw new UnauthorizedAccessException("Current password is incorrect.");

        if (PasswordHasher.Verify(request.NewPassword, user.PasswordHash))
            throw new ArgumentException("New password must be different from the current password.");

        user.PasswordHash = PasswordHasher.Hash(request.NewPassword);
        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync(userId, "CHANGE_PASSWORD", "Users", userId.ToString(), cancellationToken: cancellationToken);
    }
}
