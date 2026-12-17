using PharmaCare.API.Entities;

namespace PharmaCare.API.Interfaces;

/// <summary>
/// Provides the authenticated staff member's identity from the current HTTP request.
/// </summary>
public interface ICurrentUserService
{
    int? UserId { get; }
    string? Username { get; }
    string? RoleName { get; }
    string? SessionId { get; }
    bool IsAuthenticated { get; }
}

/// <summary>
/// Append-only audit logging service for security, price, stock, cancellation, and return events (BR-15, US-29).
/// </summary>
public interface IAuditService
{
    Task LogAsync(
        int? userId,
        string actionType,
        string tableName,
        string? recordId = null,
        object? oldValue = null,
        object? newValue = null,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Provides the single pharmacy-wide configuration row (SettingId = 1).
/// </summary>
public interface ISettingsService
{
    Task<SystemSetting> GetSettingsAsync(CancellationToken cancellationToken = default);
    void InvalidateCache();
}

/// <summary>
/// Records append-only inventory movements inside the caller's active DbContext transaction (CK_Mov_Source).
/// </summary>
public interface IStockMovementService
{
    void StageMovement(
        int batchId,
        int userId,
        string movementType,
        int quantityChange,
        int? stockReceiptDetailId = null,
        int? saleBatchAllocationId = null,
        int? saleCancellationId = null,
        int? customerReturnDetailId = null,
        int? stockAdjustmentDetailId = null,
        string? notes = null);
}

/// <summary>
/// Tracks sliding 30-minute inactivity sessions keyed by JWT jti (US-01, NFR Security).
/// </summary>
public interface ISessionTracker
{
    void StartSession(string sessionId);
    bool ValidateAndTouch(string sessionId);
    void EndSession(string sessionId);
}
