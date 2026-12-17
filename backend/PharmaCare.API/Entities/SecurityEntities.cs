namespace PharmaCare.API.Entities;

public class UserRole
{
    public int RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public string? Description { get; set; }

    public ICollection<User> Users { get; set; } = new List<User>();
}

public class User
{
    public int UserId { get; set; }
    public int RoleId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }

    public UserRole Role { get; set; } = null!;
}

public class SystemSetting
{
    public byte SettingId { get; set; } = 1;
    public decimal VATRate { get; set; } = 15.00m;
    public int NearExpiryDays { get; set; } = 90;
    public decimal MaxCashierDiscount { get; set; } = 5.00m;
    public string? ReceiptHeader { get; set; }
    public int? UpdatedBy { get; set; }
    public DateTime UpdatedAt { get; set; }

    public User? UpdatedByUser { get; set; }
}

public class AuditLog
{
    public long AuditLogId { get; set; }
    public int? UserId { get; set; }
    public string ActionType { get; set; } = string.Empty;
    public string TableName { get; set; } = string.Empty;
    public string? RecordId { get; set; }
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public DateTime ActionDate { get; set; }

    public User? User { get; set; }
}
