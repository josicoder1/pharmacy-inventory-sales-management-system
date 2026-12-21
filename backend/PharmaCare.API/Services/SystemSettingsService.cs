using Microsoft.EntityFrameworkCore;
using PharmaCare.API.Data;
using PharmaCare.API.DTOs.Settings;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Services;

public sealed class SystemSettingsService : ISystemSettingsService
{
    private readonly PharmacyDbContext _db;
    private readonly ISettingsService _settingsCache;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _audit;

    public SystemSettingsService(
        PharmacyDbContext db,
        ISettingsService settingsCache,
        ICurrentUserService currentUser,
        IAuditService audit)
    {
        _db = db;
        _settingsCache = settingsCache;
        _currentUser = currentUser;
        _audit = audit;
    }

    public async Task<SystemSettingsResponse> GetAsync(CancellationToken cancellationToken = default)
    {
        var setting = await _db.SystemSettings
            .AsNoTracking()
            .Include(s => s.UpdatedByUser)
            .SingleOrDefaultAsync(s => s.SettingId == 1, cancellationToken)
            ?? throw new InvalidOperationException("SystemSettings row (SettingId = 1) has not been seeded.");

        return new SystemSettingsResponse(
            setting.SettingId,
            setting.VATRate,
            setting.NearExpiryDays,
            setting.MaxCashierDiscount,
            setting.ReceiptHeader,
            setting.UpdatedBy,
            setting.UpdatedByUser?.FullName,
            setting.UpdatedAt);
    }

    public async Task<SystemSettingsResponse> UpdateAsync(
        UpdateSystemSettingsRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.VATRate is < 0m or > 100m)
            throw new ArgumentException("VATRate must be between 0 and 100.");

        if (request.NearExpiryDays is < 1 or > 365)
            throw new ArgumentException("NearExpiryDays must be between 1 and 365.");

        if (request.MaxCashierDiscount is < 0m or > 100m)
            throw new ArgumentException("MaxCashierDiscount must be between 0 and 100.");

        var receiptHeader = string.IsNullOrWhiteSpace(request.ReceiptHeader)
            ? null
            : request.ReceiptHeader.Trim();

        if (receiptHeader is not null && receiptHeader.Length > 250)
            throw new ArgumentException("ReceiptHeader cannot exceed 250 characters.");

        var setting = await _db.SystemSettings
            .SingleOrDefaultAsync(s => s.SettingId == 1, cancellationToken)
            ?? throw new InvalidOperationException("SystemSettings row (SettingId = 1) has not been seeded.");

        var oldValue = new
        {
            setting.VATRate,
            setting.NearExpiryDays,
            setting.MaxCashierDiscount,
            setting.ReceiptHeader
        };

        setting.VATRate = Math.Round(request.VATRate, 2, MidpointRounding.AwayFromZero);
        setting.NearExpiryDays = request.NearExpiryDays;
        setting.MaxCashierDiscount = Math.Round(request.MaxCashierDiscount, 2, MidpointRounding.AwayFromZero);
        setting.ReceiptHeader = receiptHeader;
        setting.UpdatedBy = _currentUser.UserId;
        setting.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
        _settingsCache.InvalidateCache();

        await _audit.LogAsync(
            _currentUser.UserId,
            "SETTINGS_CHANGE",
            "SystemSettings",
            "1",
            oldValue: oldValue,
            newValue: new
            {
                setting.VATRate,
                setting.NearExpiryDays,
                setting.MaxCashierDiscount,
                setting.ReceiptHeader
            },
            cancellationToken);

        return await GetAsync(cancellationToken);
    }
}
