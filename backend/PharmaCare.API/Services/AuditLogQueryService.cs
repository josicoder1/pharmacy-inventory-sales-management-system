using Microsoft.EntityFrameworkCore;
using PharmaCare.API.Data;
using PharmaCare.API.DTOs.AuditLogs;
using PharmaCare.API.Interfaces;

namespace PharmaCare.API.Services;

public sealed class AuditLogQueryService : IAuditLogQueryService
{
    private const int MaxPageSize = 200;
    private readonly PharmacyDbContext _db;

    public AuditLogQueryService(PharmacyDbContext db)
    {
        _db = db;
    }

    public async Task<PagedAuditLogsResponse> GetPagedAsync(
        int? userId,
        string? actionType,
        string? tableName,
        DateTime? fromDate,
        DateTime? toDate,
        int page = 1,
        int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        if (page < 1)
            throw new ArgumentException("Page must be at least 1.");

        if (pageSize is < 1 or > MaxPageSize)
            throw new ArgumentException($"PageSize must be between 1 and {MaxPageSize}.");

        if (fromDate.HasValue && toDate.HasValue && fromDate.Value.Date > toDate.Value.Date)
            throw new ArgumentException("fromDate cannot be later than toDate.");

        var query = _db.AuditLogs
            .AsNoTracking()
            .AsQueryable();

        if (userId.HasValue)
            query = query.Where(a => a.UserId == userId.Value);

        if (!string.IsNullOrWhiteSpace(actionType))
        {
            var normalizedAction = actionType.Trim();
            query = query.Where(a => a.ActionType == normalizedAction);
        }

        if (!string.IsNullOrWhiteSpace(tableName))
        {
            var normalizedTable = tableName.Trim();
            query = query.Where(a => a.TableName == normalizedTable);
        }

        if (fromDate.HasValue)
        {
            var start = fromDate.Value.Date;
            query = query.Where(a => a.ActionDate >= start);
        }

        if (toDate.HasValue)
        {
            var endExclusive = toDate.Value.Date.AddDays(1);
            query = query.Where(a => a.ActionDate < endExclusive);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);

        var items = await query
            .OrderByDescending(a => a.ActionDate)
            .ThenByDescending(a => a.AuditLogId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AuditLogItemResponse(
                a.AuditLogId,
                a.UserId,
                a.User != null ? a.User.Username : null,
                a.User != null ? a.User.FullName : null,
                a.ActionType,
                a.TableName,
                a.RecordId,
                a.OldValue,
                a.NewValue,
                a.ActionDate))
            .ToListAsync(cancellationToken);

        return new PagedAuditLogsResponse(page, pageSize, totalCount, totalPages, items);
    }
}
