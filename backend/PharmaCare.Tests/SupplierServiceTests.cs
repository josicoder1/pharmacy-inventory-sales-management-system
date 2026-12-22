using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PharmaCare.API.Data;
using PharmaCare.API.DTOs.Suppliers;
using PharmaCare.API.Entities;
using PharmaCare.API.Helpers;
using PharmaCare.API.Interfaces;
using PharmaCare.API.Services;
using Xunit;

namespace PharmaCare.Tests;

public sealed class SupplierServiceTests
{
    [Fact]
    public async Task SupplierService_CrudAndConstraints_WorksCorrectly()
    {
        await using var db = await TestDatabase.CreateAsync();
        var service = db.SupplierService();

        // 1. Create Supplier
        var created = await service.CreateAsync(new SaveSupplierRequest
        {
            SupplierName = "Alpha Pharma PLC",
            PhoneNumber = "+251911223344",
            Email = "info@alphapharma.com",
            Address = "Addis Ababa, Ethiopia",
            IsActive = true
        }, default);

        Assert.Equal("Alpha Pharma PLC", created.SupplierName);
        Assert.Equal("+251911223344", created.PhoneNumber);
        Assert.True(created.IsActive);

        // 2. Enforce Unique Supplier Name (BR-01)
        var dupEx = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreateAsync(new SaveSupplierRequest
            {
                SupplierName = "ALPHA PHARMA PLC",
                PhoneNumber = "+251999999999"
            }, default));
        Assert.Equal("A supplier with this name already exists.", dupEx.Message);

        // 3. Update Supplier
        var updated = await service.UpdateAsync(created.SupplierId, new SaveSupplierRequest
        {
            SupplierName = "Alpha Pharmaceuticals",
            PhoneNumber = "+251911223355",
            Email = "contact@alphapharma.com",
            IsActive = true
        }, default);
        Assert.Equal("Alpha Pharmaceuticals", updated.SupplierName);

        // 4. Delete refused when supplier is linked to Purchase Orders or Stock Receipts
        db.Db.PurchaseOrders.Add(new PurchaseOrder
        {
            SupplierId = created.SupplierId,
            CreatedBy = db.AdminUserId,
            OrderNumber = "PO-001",
            Status = "Draft"
        });
        await db.Db.SaveChangesAsync();

        var linkedEx = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.DeleteAsync(created.SupplierId, default));
        Assert.Contains("Supplier cannot be deleted", linkedEx.Message);

        // 5. Delete succeeds when no transactions are linked
        var emptySupplier = await service.CreateAsync(new SaveSupplierRequest
        {
            SupplierName = "Beta Meds",
            PhoneNumber = "+251922334455"
        }, default);

        await service.DeleteAsync(emptySupplier.SupplierId, default);
        var all = await service.GetAllAsync(null, default);
        Assert.DoesNotContain(all, s => s.SupplierId == emptySupplier.SupplierId);
    }

    private sealed class TestDatabase : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;
        public PharmacyDbContext Db { get; }
        public int AdminUserId { get; }

        private TestDatabase(SqliteConnection connection, PharmacyDbContext db, int adminUserId)
        {
            _connection = connection;
            Db = db;
            AdminUserId = adminUserId;
        }

        public static async Task<TestDatabase> CreateAsync()
        {
            var connection = new SqliteConnection("DataSource=:memory:");
            await connection.OpenAsync();
            connection.CreateFunction<string?, int>("LEN", value => value?.Length ?? 0);
            connection.CreateFunction("SYSDATETIME", () => DateTime.UtcNow.ToString("O"));

            var options = new DbContextOptionsBuilder<PharmacyDbContext>()
                .UseSqlite(connection)
                .Options;

            var db = new PharmacyDbContext(options);
            await db.Database.EnsureCreatedAsync();

            var role = new UserRole { RoleName = "Administrator", Description = "Admin" };
            db.UserRoles.Add(role);
            await db.SaveChangesAsync();

            var user = new User
            {
                RoleId = role.RoleId,
                Username = "admin",
                FullName = "Admin User",
                PasswordHash = PasswordHasher.Hash("Password@123"),
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            db.Users.Add(user);
            await db.SaveChangesAsync();

            return new TestDatabase(connection, db, user.UserId);
        }

        public ISupplierService SupplierService() =>
            new SupplierService(Db, new AuditService(Db), new FakeCurrentUserService(AdminUserId));

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }

    private sealed class FakeCurrentUserService : ICurrentUserService
    {
        public FakeCurrentUserService(int userId) => UserId = userId;
        public bool IsAuthenticated => true;
        public int? UserId { get; }
        public string? Username => "admin";
        public string? RoleName => "Administrator";
        public string? SessionId => "test-session";
    }
}
