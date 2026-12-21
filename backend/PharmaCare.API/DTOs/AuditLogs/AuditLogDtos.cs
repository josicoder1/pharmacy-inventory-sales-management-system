namespace PharmaCare.API.DTOs.AuditLogs;

public sealed record AuditLogItemResponse(
    long AuditLogId,
    int? UserId,
    string? Username,
    string? UserFullName,
    string ActionType,
    string TableName,
    string? RecordId,
    string? OldValue,
    string? NewValue,
    DateTime ActionDate);

public sealed record PagedAuditLogsResponse(
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    IReadOnlyList<AuditLogItemResponse> Items);
