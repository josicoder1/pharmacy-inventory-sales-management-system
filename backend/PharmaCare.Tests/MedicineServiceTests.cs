using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PharmaCare.API.Data;
using PharmaCare.API.DTOs;
using PharmaCare.API.Entities;
using PharmaCare.API.Helpers;
using PharmaCare.API.Interfaces;
using PharmaCare.API.Services;
using Xunit;

namespace PharmaCare.Tests;

public sealed class MedicineServiceTests
{
    [Fact]
    public async Task MedicineService_CrudSearchAndAudit_WorksCorrectly()
    {
        await using var db = await TestDatabase.CreateAsync();
        var service = db.MedicineService();

        // 1. Create Category first
        var category = new MedicineCategory { CategoryName = "Analgesics", IsActive = true };
        db.Db.MedicineCategories.Add(category);
        await db.Db.SaveChangesAsync();

        // 2. Create Medicine (US-04)
        var created = await service.CreateAsync(new SaveMedicineRequest
        {
            CategoryId = category.CategoryId,
            MedicineName = "Paracetamol",
            GenericName = "Paracetamol",
            Strength = "500mg",
            DosageForm = "Tablet",
            Unit = "Tablet",
            SellingPrice = 5.00m,
            ReorderLevel = 50,
            IsPrescriptionOnly = false
        }, default);

        Assert.Equal("Paracetamol", created.MedicineName);
        Assert.Equal(5.00m, created.SellingPrice);

        // 3. Enforce Unique Composite Key (MedicineName + Strength + DosageForm) (BR-01)
        var dupEx = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreateAsync(new SaveMedicineRequest
            {
                CategoryId = category.CategoryId,
                MedicineName = "PARACETAMOL",
                GenericName = "Paracetamol",
                Strength = "500MG",
                DosageForm = "TABLET",
                Unit = "Tablet",
                SellingPrice = 6.00m
            }, default));
        Assert.Contains("already exists", dupEx.Message);

        // 4. Update Price and verify PRICE_CHANGE audit log (US-04)
        await service.UpdateAsync(created.MedicineId, new SaveMedicineRequest
        {
            CategoryId = category.CategoryId,
            MedicineName = "Paracetamol",
            GenericName = "Paracetamol",
            Strength = "500mg",
            DosageForm = "Tablet",
            Unit = "Tablet",
            SellingPrice = 6.00m,
            ReorderLevel = 50
        }, default);

        var auditLog = await db.Db.AuditLogs.SingleAsync(a => a.ActionType == "PRICE_CHANGE" && a.RecordId == created.MedicineId.ToString());
        Assert.NotNull(auditLog);

        // 5. Delete refused when medicine has batches or history (US-04 criterion 4)
        db.Db.MedicineBatches.Add(new MedicineBatch
        {
            MedicineId = created.MedicineId,
            BatchNumber = "BATCH-001",
            ExpiryDate = DateOnly.FromDateTime(DateTime.Today.AddDays(180)),
            RemainingQuantity = 100,
            CostPrice = 3.00m
        });
        await db.Db.SaveChangesAsync();

        var deleteEx = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.DeleteAsync(created.MedicineId, default));
        Assert.Contains("cannot be deleted", deleteEx.Message);

        // 6. Search medicines (US-07)
        var searchResults = await service.GetAsync("Para", default);
        Assert.Single(searchResults);
        Assert.Equal("Paracetamol", searchResults[0].MedicineName);

        // 7. Role-filtered availability (US-07)
        var adminAvailability = await service.GetAvailabilityAsync(created.MedicineId, includeBatches: true, default);
        Assert.Equal(100, adminAvailability.AvailableQuantity);
        Assert.NotNull(adminAvailability.Batches);
        Assert.Single(adminAvailability.Batches!);

        var cashierAvailability = await service.GetAvailabilityAsync(created.MedicineId, includeBatches: false, default);
        Assert.Equal(100, cashierAvailability.AvailableQuantity);
        Assert.Null(cashierAvailability.Batches);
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
                IsActive = true
            };
            db.Users.Add(user);
            await db.SaveChangesAsync();

            return new TestDatabase(connection, db, user.UserId);
        }

        public IMedicineService MedicineService() =>
            new MedicineService(Db, new AuditService(Db), new FakeCurrentUserService(AdminUserId));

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
