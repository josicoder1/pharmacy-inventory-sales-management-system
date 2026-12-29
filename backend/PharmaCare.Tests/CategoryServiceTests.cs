using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PharmaCare.API.Data;
using PharmaCare.API.DTOs.Categories;
using PharmaCare.API.Entities;
using PharmaCare.API.Helpers;
using PharmaCare.API.Interfaces;
using PharmaCare.API.Services;
using Xunit;

namespace PharmaCare.Tests;

public sealed class CategoryServiceTests
{
    [Fact]
    public async Task CategoryService_CrudAndConstraints_WorksCorrectly()
    {
        await using var db = await TestDatabase.CreateAsync();
        var service = db.CategoryService();

        // 1. Create Category
        var created = await service.CreateAsync(new SaveCategoryRequest
        {
            CategoryName = "Antibiotics",
            Description = "Anti-bacterial medications",
            IsActive = true
        }, default);

        Assert.Equal("Antibiotics", created.CategoryName);
        Assert.True(created.IsActive);

        // 2. Enforce Unique Category Name (BR-01)
        var dupEx = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreateAsync(new SaveCategoryRequest
            {
                CategoryName = "ANTIBIOTICS",
                Description = "Duplicate test"
            }, default));
        Assert.Equal("A category with this name already exists.", dupEx.Message);

        // 3. Update Category
        var updated = await service.UpdateAsync(created.CategoryId, new SaveCategoryRequest
        {
            CategoryName = "Antibiotics & Antimicrobials",
            Description = "Updated description",
            IsActive = true
        }, default);
        Assert.Equal("Antibiotics & Antimicrobials", updated.CategoryName);

        // 4. Delete refused when category has medicines assigned (US-03 criterion 3)
        db.Db.Medicines.Add(new Medicine
        {
            CategoryId = created.CategoryId,
            MedicineName = "Amoxicillin",
            GenericName = "Amoxicillin",
            Strength = "500mg",
            DosageForm = "Capsule",
            Unit = "Capsule",
            SellingPrice = 10m,
            ReorderLevel = 100,
            IsActive = true
        });
        await db.Db.SaveChangesAsync();

        var inUseEx = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.DeleteAsync(created.CategoryId, default));
        Assert.Equal("Category cannot be deleted because it is in use by medicines.", inUseEx.Message);

        // 5. Delete succeeds when no medicines are assigned
        var emptyCat = await service.CreateAsync(new SaveCategoryRequest
        {
            CategoryName = "Vitamins",
            Description = "Supplements"
        }, default);

        await service.DeleteAsync(emptyCat.CategoryId, default);
        var all = await service.GetAllAsync(null, default);
        Assert.DoesNotContain(all, c => c.CategoryId == emptyCat.CategoryId);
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

        public ICategoryService CategoryService() =>
            new CategoryService(Db, new AuditService(Db), new FakeCurrentUserService(AdminUserId));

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
