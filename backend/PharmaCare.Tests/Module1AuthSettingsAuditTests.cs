using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using PharmaCare.API.Data;
using PharmaCare.API.DTOs;
using PharmaCare.API.DTOs.Settings;
using PharmaCare.API.DTOs.Users;
using PharmaCare.API.Entities;
using PharmaCare.API.Helpers;
using PharmaCare.API.Interfaces;
using PharmaCare.API.Services;
using Xunit;

namespace PharmaCare.Tests;

public sealed class Module1AuthSettingsAuditTests
{
    [Fact]
    public async Task AuthService_Login_ReturnsDistinctErrorsForBadCredentialsAndInactiveAccount()
    {
        await using var db = await TestDatabase.CreateAsync();
        var auth = db.AuthService();

        var ok = await auth.LoginAsync(new LoginRequest { Username = "admin", Password = "Password@123" }, default);
        Assert.Equal("Bearer", ok.TokenType);
        Assert.Equal("Administrator", ok.Role);
        Assert.Single(db.Db.AuditLogs, a => a.ActionType == "LOGIN" && a.UserId == db.AdminUserId);

        var wrongEx = await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            auth.LoginAsync(new LoginRequest { Username = "admin", Password = "wrong" }, default));
        Assert.Equal("Invalid username or password", wrongEx.Message);

        var inactiveEx = await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            auth.LoginAsync(new LoginRequest { Username = "inactive", Password = "Password@123" }, default));
        Assert.Equal("Account is inactive", inactiveEx.Message);

        var me = await auth.GetCurrentUserAsync(db.AdminUserId, default);
        Assert.Equal("admin", me.Username);
        Assert.Equal("Administrator", me.Role);
    }

    [Fact]
    public async Task AuthService_ChangePassword_EnforcesCurrentPasswordAndUniqueness()
    {
        await using var db = await TestDatabase.CreateAsync();
        var auth = db.AuthService();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            auth.ChangePasswordAsync(db.AdminUserId, new ChangePasswordRequest
            {
                CurrentPassword = "WrongPassword@1",
                NewPassword = "NewPassword@123"
            }, default));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            auth.ChangePasswordAsync(db.AdminUserId, new ChangePasswordRequest
            {
                CurrentPassword = "Password@123",
                NewPassword = "Password@123"
            }, default));

        await auth.ChangePasswordAsync(db.AdminUserId, new ChangePasswordRequest
        {
            CurrentPassword = "Password@123",
            NewPassword = "NewPassword@123"
        }, default);

        var updated = await db.Db.Users.SingleAsync(u => u.UserId == db.AdminUserId);
        Assert.True(PasswordHasher.Verify("NewPassword@123", updated.PasswordHash));
        Assert.Contains(db.Db.AuditLogs, a => a.ActionType == "CHANGE_PASSWORD" && a.UserId == db.AdminUserId);
    }

    [Fact]
    public async Task UserService_CreateUpdateDeactivate_EnforcesUniquenessHashingAndSelfLockoutGuard()
    {
        await using var db = await TestDatabase.CreateAsync();
        var users = db.UserService();

        var created = await users.CreateAsync(new CreateUserRequest
        {
            Username = "cashier2",
            FullName = "Selam Bekele",
            RoleId = db.CashierRoleId,
            Password = "CashierPassword@1"
        });

        Assert.Equal("Cashier", created.RoleName);
        Assert.True(created.IsActive);

        var persisted = await db.Db.Users.SingleAsync(u => u.UserId == created.UserId);
        Assert.NotEqual("CashierPassword@1", persisted.PasswordHash);
        Assert.True(PasswordHasher.Verify("CashierPassword@1", persisted.PasswordHash));

        var createAudit = await db.Db.AuditLogs.SingleAsync(a => a.ActionType == "CREATE" && a.RecordId == created.UserId.ToString());
        Assert.DoesNotContain("PasswordHash", createAudit.NewValue ?? string.Empty);
        Assert.DoesNotContain("CashierPassword@1", createAudit.NewValue ?? string.Empty);

        var dupEx = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            users.CreateAsync(new CreateUserRequest
            {
                Username = "CASHIER2",
                FullName = "Duplicate",
                RoleId = db.CashierRoleId,
                Password = "AnotherPassword@1"
            }));
        Assert.Equal("Username already exists", dupEx.Message);

        var updated = await users.UpdateAsync(created.UserId, new UpdateUserRequest
        {
            Username = "pharma2",
            FullName = "Selam Promoted",
            RoleId = db.PharmacistRoleId
        });
        Assert.Equal("Pharmacist", updated.RoleName);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            users.SetStatusAsync(db.AdminUserId, false));

        var deactivated = await users.SetStatusAsync(created.UserId, false);
        Assert.False(deactivated.IsActive);

        var loginAfterDeactivate = await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            db.AuthService().LoginAsync(new LoginRequest { Username = "pharma2", Password = "CashierPassword@1" }, default));
        Assert.Equal("Account is inactive", loginAfterDeactivate.Message);
    }

    [Fact]
    public async Task SystemSettingsService_ValidatesBoundsUpdatesRowAndInvalidatesCache()
    {
        await using var db = await TestDatabase.CreateAsync();
        var cache = new SpySettingsCache();
        var service = db.SystemSettingsService(cache);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.UpdateAsync(new UpdateSystemSettingsRequest
            {
                VATRate = 101m,
                NearExpiryDays = 90,
                MaxCashierDiscount = 5m,
                ReceiptHeader = "Header"
            }));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.UpdateAsync(new UpdateSystemSettingsRequest
            {
                VATRate = 15m,
                NearExpiryDays = 0,
                MaxCashierDiscount = 5m,
                ReceiptHeader = "Header"
            }));

        var updated = await service.UpdateAsync(new UpdateSystemSettingsRequest
        {
            VATRate = 18.5m,
            NearExpiryDays = 60,
            MaxCashierDiscount = 10m,
            ReceiptHeader = "Updated Pharmacy Header"
        });

        Assert.Equal(18.5m, updated.VATRate);
        Assert.Equal(60, updated.NearExpiryDays);
        Assert.Equal(10m, updated.MaxCashierDiscount);
        Assert.Equal("Updated Pharmacy Header", updated.ReceiptHeader);
        Assert.Equal(db.AdminUserId, updated.UpdatedBy);
        Assert.Equal(1, cache.InvalidationCount);

        var audit = await db.Db.AuditLogs.SingleAsync(a => a.ActionType == "SETTINGS_CHANGE");
        Assert.NotNull(audit.OldValue);
        Assert.NotNull(audit.NewValue);
    }

    [Fact]
    public async Task AuditLogQueryService_FiltersAndPaginatesNewestFirst()
    {
        await using var db = await TestDatabase.CreateAsync();
        var service = new AuditLogQueryService(db.Db);

        db.Db.AuditLogs.AddRange(
            new AuditLog
            {
                UserId = db.AdminUserId,
                ActionType = "LOGIN",
                TableName = "Users",
                RecordId = db.AdminUserId.ToString(),
                ActionDate = new DateTime(2026, 12, 18, 9, 0, 0, DateTimeKind.Utc)
            },
            new AuditLog
            {
                UserId = db.AdminUserId,
                ActionType = "PRICE_CHANGE",
                TableName = "Medicines",
                RecordId = "5",
                OldValue = "{\"SellingPrice\":10}",
                NewValue = "{\"SellingPrice\":12}",
                ActionDate = new DateTime(2026, 12, 19, 10, 0, 0, DateTimeKind.Utc)
            },
            new AuditLog
            {
                UserId = db.InactiveUserId,
                ActionType = "LOGIN",
                TableName = "Users",
                RecordId = db.InactiveUserId.ToString(),
                ActionDate = new DateTime(2026, 12, 20, 11, 0, 0, DateTimeKind.Utc)
            });
        await db.Db.SaveChangesAsync();

        var filtered = await service.GetPagedAsync(
            userId: db.AdminUserId,
            actionType: "PRICE_CHANGE",
            tableName: "Medicines",
            fromDate: new DateTime(2026, 12, 19),
            toDate: new DateTime(2026, 12, 19),
            page: 1,
            pageSize: 10);

        Assert.Equal(1, filtered.TotalCount);
        Assert.Equal("PRICE_CHANGE", Assert.Single(filtered.Items).ActionType);
        Assert.Equal("admin", filtered.Items[0].Username);

        var paged = await service.GetPagedAsync(null, null, null, null, null, page: 1, pageSize: 2);
        Assert.Equal(3, paged.TotalCount);
        Assert.Equal(2, paged.TotalPages);
        Assert.Equal(2, paged.Items.Count);
        Assert.True(paged.Items[0].ActionDate >= paged.Items[1].ActionDate);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.GetPagedAsync(null, null, null, new DateTime(2026, 12, 20), new DateTime(2026, 12, 19)));
    }

    private sealed class TestDatabase : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;

        static TestDatabase()
        {
            SQLitePCL.raw.SetProvider(new SQLitePCL.SQLite3Provider_sqlite3());
        }

        private TestDatabase(
            SqliteConnection connection,
            PharmacyDbContext db,
            int adminUserId,
            int inactiveUserId,
            int pharmacistRoleId,
            int cashierRoleId)
        {
            _connection = connection;
            Db = db;
            AdminUserId = adminUserId;
            InactiveUserId = inactiveUserId;
            PharmacistRoleId = pharmacistRoleId;
            CashierRoleId = cashierRoleId;
        }

        public PharmacyDbContext Db { get; }
        public int AdminUserId { get; }
        public int InactiveUserId { get; }
        public int PharmacistRoleId { get; }
        public int CashierRoleId { get; }

        public static async Task<TestDatabase> CreateAsync()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();
            connection.CreateFunction<string?, int>("LEN", value => value?.Length ?? 0);

            var options = new DbContextOptionsBuilder<PharmacyDbContext>()
                .UseSqlite(connection)
                .Options;
            var db = new PharmacyDbContext(options);
            await db.Database.EnsureCreatedAsync();

            var adminRole = new UserRole { RoleName = "Administrator" };
            var pharmacistRole = new UserRole { RoleName = "Pharmacist" };
            var cashierRole = new UserRole { RoleName = "Cashier" };
            db.UserRoles.AddRange(adminRole, pharmacistRole, cashierRole);
            await db.SaveChangesAsync();

            var admin = new User
            {
                RoleId = adminRole.RoleId,
                Username = "admin",
                FullName = "Yoseph Admin",
                PasswordHash = PasswordHasher.Hash("Password@123"),
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            var inactive = new User
            {
                RoleId = cashierRole.RoleId,
                Username = "inactive",
                FullName = "Inactive Cashier",
                PasswordHash = PasswordHasher.Hash("Password@123"),
                IsActive = false,
                CreatedAt = DateTime.UtcNow
            };
            db.Users.AddRange(admin, inactive);
            db.SystemSettings.Add(new SystemSetting
            {
                SettingId = 1,
                VATRate = 15m,
                NearExpiryDays = 90,
                MaxCashierDiscount = 5m,
                ReceiptHeader = "PharmaCare Retail Pharmacy",
                UpdatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            return new TestDatabase(
                connection,
                db,
                admin.UserId,
                inactive.UserId,
                pharmacistRole.RoleId,
                cashierRole.RoleId);
        }

        public AuthService AuthService()
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Jwt:Key"] = "unit-test-secret-key-at-least-32-characters-long!",
                    ["Jwt:Issuer"] = "PharmaCare.API",
                    ["Jwt:Audience"] = "PharmaCare.Client",
                    ["Jwt:AbsoluteLifetimeHours"] = "12"
                })
                .Build();
            var tracker = new InMemorySessionTracker(new MemoryCache(new MemoryCacheOptions()));
            return new AuthService(Db, new JwtTokenHelper(config), tracker, new AuditService(Db));
        }

        public UserService UserService() =>
            new(Db, new TestCurrentUser(AdminUserId, "Administrator"), new AuditService(Db));

        public SystemSettingsService SystemSettingsService(ISettingsService cache) =>
            new(Db, cache, new TestCurrentUser(AdminUserId, "Administrator"), new AuditService(Db));

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }

    private sealed class TestCurrentUser(int userId, string roleName) : ICurrentUserService
    {
        public int? UserId => userId;
        public string? Username => "admin";
        public string? RoleName => roleName;
        public string? SessionId => "session";
        public bool IsAuthenticated => true;
    }

    private sealed class SpySettingsCache : ISettingsService
    {
        public int InvalidationCount { get; private set; }

        public Task<SystemSetting> GetSettingsAsync(CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public void InvalidateCache() => InvalidationCount++;
    }
}
