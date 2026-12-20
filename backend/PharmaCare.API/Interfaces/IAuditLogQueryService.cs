using PharmaCare.API.DTOs.AuditLogs;

namespace PharmaCare.API.Interfaces;

public interface IAuditLogQueryService
{
    Task<PagedAuditLogsResponse> GetPagedAsync(
        int? userId,
        string? actionType,
        string? tableName,
        DateTime? fromDate,
        DateTime? toDate,
        int page = 1,
        int pageSize = 25,
        CancellationToken cancellationToken = default);
}
