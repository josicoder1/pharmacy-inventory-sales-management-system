using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PharmaCare.API.Data;
using PharmaCare.API.Entities;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated ?? false;

    public int? UserId
    {
        get
        {
            var raw = Principal?.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub);
            return int.TryParse(raw, out var id) ? id : null;
        }
    }

    public string? Username => Principal?.FindFirstValue(ClaimTypes.Name);
    public string? RoleName => Principal?.FindFirstValue(ClaimTypes.Role);
    public string? SessionId => Principal?.FindFirstValue(JwtRegisteredClaimNames.Jti);
}

public class AuditService : IAuditService
{
    private readonly PharmacyDbContext _db;

    public AuditService(PharmacyDbContext db)
    {
        _db = db;
    }

    public async Task LogAsync(
        int? userId,
        string actionType,
        string tableName,
        string? recordId = null,
        object? oldValue = null,
        object? newValue = null,
        CancellationToken cancellationToken = default)
    {
        var entry = new AuditLog
        {
            UserId = userId,
            ActionType = actionType,
            TableName = tableName,
            RecordId = recordId,
            OldValue = oldValue is null ? null : JsonSerializer.Serialize(oldValue),
            NewValue = newValue is null ? null : JsonSerializer.Serialize(newValue),
            ActionDate = DateTime.UtcNow
        };

        _db.AuditLogs.Add(entry);
        await _db.SaveChangesAsync(cancellationToken);
    }
}

public class SettingsService : ISettingsService
{
    private const string CacheKey = "SystemSettings_SingleRow";
    private readonly PharmacyDbContext _db;
    private readonly IMemoryCache _cache;

    public SettingsService(PharmacyDbContext db, IMemoryCache cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<SystemSetting> GetSettingsAsync(CancellationToken cancellationToken = default)
    {
        if (_cache.TryGetValue(CacheKey, out SystemSetting? cached) && cached is not null)
            return cached;

        var settings = await _db.SystemSettings.AsNoTracking().FirstOrDefaultAsync(s => s.SettingId == 1, cancellationToken)
            ?? throw new InvalidOperationException("SystemSettings row (SettingId = 1) has not been seeded.");

        _cache.Set(CacheKey, settings, TimeSpan.FromMinutes(10));
        return settings;
    }

    public void InvalidateCache() => _cache.Remove(CacheKey);
}

public class StockMovementService : IStockMovementService
{
    private readonly PharmacyDbContext _db;

    public StockMovementService(PharmacyDbContext db)
    {
        _db = db;
    }

    public void StageMovement(
        int batchId,
        int userId,
        string movementType,
        int quantityChange,
        int? stockReceiptDetailId = null,
        int? saleBatchAllocationId = null,
        int? saleCancellationId = null,
        int? customerReturnDetailId = null,
        int? stockAdjustmentDetailId = null,
        string? notes = null)
    {
        if (quantityChange == 0)
            throw new ArgumentException("QuantityChange cannot be zero.", nameof(quantityChange));

        ValidateSourceMatchesMovementType(
            movementType,
            quantityChange,
            stockReceiptDetailId,
            saleBatchAllocationId,
            saleCancellationId,
            customerReturnDetailId,
            stockAdjustmentDetailId);

        _db.StockMovements.Add(new StockMovement
        {
            BatchId = batchId,
            UserId = userId,
            MovementType = movementType,
            QuantityChange = quantityChange,
            StockReceiptDetailId = stockReceiptDetailId,
            SaleBatchAllocationId = saleBatchAllocationId,
            SaleCancellationId = saleCancellationId,
            CustomerReturnDetailId = customerReturnDetailId,
            StockAdjustmentDetailId = stockAdjustmentDetailId,
            MovementDate = DateTime.UtcNow,
            Notes = notes
        });
    }

    private static void ValidateSourceMatchesMovementType(
        string movementType,
        int quantityChange,
        int? stockReceiptDetailId,
        int? saleBatchAllocationId,
        int? saleCancellationId,
        int? customerReturnDetailId,
        int? stockAdjustmentDetailId)
    {
        int populatedSources =
            (stockReceiptDetailId.HasValue ? 1 : 0) +
            (saleBatchAllocationId.HasValue ? 1 : 0) +
            (saleCancellationId.HasValue ? 1 : 0) +
            (customerReturnDetailId.HasValue ? 1 : 0) +
            (stockAdjustmentDetailId.HasValue ? 1 : 0);

        if (populatedSources != 1)
            throw new InvalidOperationException("Exactly one source foreign key must be set on StockMovement.");

        bool valid = movementType switch
        {
            "Receipt" => stockReceiptDetailId.HasValue && quantityChange > 0,
            "Sale" => saleBatchAllocationId.HasValue && quantityChange < 0,
            "Cancellation" => saleCancellationId.HasValue && quantityChange > 0,
            "Return" => customerReturnDetailId.HasValue && quantityChange > 0,
            "Adjustment" => stockAdjustmentDetailId.HasValue && quantityChange != 0,
            "WriteOff" => stockAdjustmentDetailId.HasValue && quantityChange < 0,
            _ => false
        };

        if (!valid)
            throw new InvalidOperationException($"Invalid StockMovement combination for type '{movementType}' and quantity {quantityChange}.");
    }
}

public class InMemorySessionTracker : ISessionTracker
{
    private static readonly TimeSpan InactivityTimeout = TimeSpan.FromMinutes(30);
    private readonly IMemoryCache _cache;

    public InMemorySessionTracker(IMemoryCache cache)
    {
        _cache = cache;
    }

    private static string Key(string sessionId) => $"AuthSession:{sessionId}";

    public void StartSession(string sessionId)
    {
        _cache.Set(Key(sessionId), DateTime.UtcNow, new MemoryCacheEntryOptions
        {
            SlidingExpiration = InactivityTimeout
        });
    }

    public bool ValidateAndTouch(string sessionId)
    {
        if (!_cache.TryGetValue(Key(sessionId), out DateTime lastActivity))
            return false;

        if (DateTime.UtcNow - lastActivity > InactivityTimeout)
        {
            _cache.Remove(Key(sessionId));
            return false;
        }

        _cache.Set(Key(sessionId), DateTime.UtcNow, new MemoryCacheEntryOptions
        {
            SlidingExpiration = InactivityTimeout
        });
        return true;
    }

    public void EndSession(string sessionId) => _cache.Remove(Key(sessionId));
}
