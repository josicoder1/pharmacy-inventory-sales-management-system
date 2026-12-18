using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PharmaCare.API.Data;
using PharmaCare.API.DTOs;
using PharmaCare.API.Entities;
using PharmaCare.API.Exceptions;
using PharmaCare.API.Interfaces;
using PharmaCare.API.Services;
using Xunit;

namespace PharmaCare.Tests;

public sealed class SalesServiceTests
{
    [Fact]
    public async Task CreateAsync_AllocatesFromEarliestExpiryBatchFirst()
    {
        await using var database = await TestDatabase.CreateAsync(
            ("early", DateOnly.FromDateTime(DateTime.Today.AddDays(10)), 3),
            ("late", DateOnly.FromDateTime(DateTime.Today.AddDays(20)), 5));

        var sale = await database.Service().CreateAsync(Request(quantity: 6, amountReceived: 6900m), default);

        var allocations = await database.Db.SaleBatchAllocations
            .OrderBy(x => x.BatchId)
            .Select(x => new { x.BatchId, x.QuantityAllocated })
            .ToListAsync();
        Assert.Equal(2, allocations.Count);
        Assert.Equal(3, allocations[0].QuantityAllocated);
        Assert.Equal(3, allocations[1].QuantityAllocated);

        var batches = await database.Db.MedicineBatches.OrderBy(x => x.ExpiryDate).ToListAsync();
        Assert.Equal(0, batches[0].RemainingQuantity);
        Assert.Equal(2, batches[1].RemainingQuantity);
        Assert.Equal(1, sale.SaleId);
    }

    [Fact]
    public async Task CreateAsync_ExcludesExpiredBatchesFromAvailableStock()
    {
        await using var database = await TestDatabase.CreateAsync(
            ("expired", DateOnly.FromDateTime(DateTime.Today), 10),
            ("valid", DateOnly.FromDateTime(DateTime.Today.AddDays(1)), 2));

        await database.Service().CreateAsync(Request(quantity: 2, amountReceived: 2300m), default);

        var batches = await database.Db.MedicineBatches.OrderBy(x => x.ExpiryDate).ToListAsync();
        Assert.Equal(10, batches[0].RemainingQuantity);
        Assert.Equal(0, batches[1].RemainingQuantity);
        Assert.Equal(1, await database.Db.SaleBatchAllocations.CountAsync());
    }

    [Fact]
    public async Task CreateAsync_CalculatesFifteenPercentVatOnOneThousandEtb()
    {
        await using var database = await TestDatabase.CreateAsync(
            ("batch", DateOnly.FromDateTime(DateTime.Today.AddDays(10)), 2));

        var sale = await database.Service().CreateAsync(Request(quantity: 1, amountReceived: 1150m), default);

        Assert.Equal(1000m, sale.Subtotal);
        Assert.Equal(150m, sale.VATAmount);
        Assert.Equal(1150m, sale.GrandTotal);
    }

    [Fact]
    public async Task CreateAsync_CalculatesVatAfterFivePercentDiscount()
    {
        await using var database = await TestDatabase.CreateAsync(
            ("batch", DateOnly.FromDateTime(DateTime.Today.AddDays(10)), 2));

        var sale = await database.Service().CreateAsync(
            Request(quantity: 1, amountReceived: 1092.50m, discountPercent: 5m),
            default);

        Assert.Equal(50m, sale.DiscountAmount);
        Assert.Equal(142.50m, sale.VATAmount);
        Assert.Equal(1092.50m, sale.GrandTotal);
    }

    [Fact]
    public async Task CreateAsync_RequiresPharmacistApprovalAboveCashierDiscountLimit()
    {
        await using var cashierDatabase = await TestDatabase.CreateAsync(
            "Cashier",
            ("batch", DateOnly.FromDateTime(DateTime.Today.AddDays(10)), 2));

        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            cashierDatabase.Service().CreateAsync(
                Request(quantity: 1, amountReceived: 1081.60m, discountPercent: 6m),
                default));

        await using var pharmacistDatabase = await TestDatabase.CreateAsync(
            "Pharmacist",
            ("batch", DateOnly.FromDateTime(DateTime.Today.AddDays(10)), 2));
        var approvedSale = await pharmacistDatabase.Service().CreateAsync(
            Request(quantity: 1, amountReceived: 1081.60m, discountPercent: 6m, discountReason: "Approved at counter"),
            default);

        var persistedSale = await pharmacistDatabase.Db.Sales.SingleAsync(x => x.SaleId == approvedSale.SaleId);
        Assert.Equal(1, persistedSale.DiscountApprovedBy);
        Assert.Equal("Approved at counter", persistedSale.DiscountReason);
    }

    [Fact]
    public async Task CreateAsync_RejectsCashPaymentBelowGrandTotal()
    {
        await using var database = await TestDatabase.CreateAsync(
            ("batch", DateOnly.FromDateTime(DateTime.Today.AddDays(10)), 2));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            database.Service().CreateAsync(Request(quantity: 1, amountReceived: 1149.99m), default));

        Assert.Empty(await database.Db.Sales.ToListAsync());
        Assert.Equal(2, (await database.Db.MedicineBatches.SingleAsync()).RemainingQuantity);
    }

    [Fact]
    public async Task CreateAsync_RollsBackSaleAndStockWhenAvailableStockIsInsufficient()
    {
        await using var database = await TestDatabase.CreateAsync(
            ("batch", DateOnly.FromDateTime(DateTime.Today.AddDays(10)), 1));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            database.Service().CreateAsync(Request(quantity: 2, amountReceived: 2300m), default));

        database.Db.ChangeTracker.Clear();
        Assert.Empty(await database.Db.Sales.ToListAsync());
        Assert.Equal(1, (await database.Db.MedicineBatches.SingleAsync()).RemainingQuantity);
        Assert.Empty(await database.Db.StockMovements.ToListAsync());
    }

    private static CreateSaleRequest Request(
        int quantity,
        decimal amountReceived,
        decimal discountPercent = 0m,
        string? discountReason = null) =>
        new()
        {
            Items = [new SaleItemRequest { MedicineId = 1, Quantity = quantity }],
            DiscountPercent = discountPercent,
            DiscountReason = discountReason,
            PaymentMethod = "Cash",
            AmountReceived = amountReceived
        };

    private sealed class TestDatabase : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;

        static TestDatabase()
        {
            SQLitePCL.raw.SetProvider(new SQLitePCL.SQLite3Provider_sqlite3());
        }

        private TestDatabase(SqliteConnection connection, PharmacyDbContext db, string role)
        {
            _connection = connection;
            Db = db;
            Role = role;
        }

        public PharmacyDbContext Db { get; }
        private string Role { get; }

        public static async Task<TestDatabase> CreateAsync(
            params (string BatchNumber, DateOnly Expiry, int Quantity)[] batches)
        {
            return await CreateAsync("Administrator", batches);
        }

        public static async Task<TestDatabase> CreateAsync(
            string role,
            params (string BatchNumber, DateOnly Expiry, int Quantity)[] batches)
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();
            connection.CreateFunction<string?, int>("LEN", value => value?.Length ?? 0);

            var options = new DbContextOptionsBuilder<PharmacyDbContext>()
                .UseSqlite(connection)
                .Options;
            var db = new PharmacyDbContext(options);
            await db.Database.EnsureCreatedAsync();

            var userRole = new UserRole { RoleName = role };
            var user = new User
            {
                Username = "tester",
                FullName = "Test User",
                PasswordHash = "not-used",
                CreatedAt = DateTime.UtcNow,
                Role = userRole
            };
            var category = new MedicineCategory { CategoryName = "Test category" };
            var medicine = new Medicine
            {
                Category = category,
                MedicineName = "Test medicine",
                GenericName = "Test generic",
                Strength = "500 mg",
                DosageForm = "Tablet",
                Unit = "tablet",
                SellingPrice = 1000m,
                ReorderLevel = 0,
                CreatedAt = DateTime.UtcNow
            };
            var supplier = new Supplier
            {
                SupplierName = "Test supplier",
                PhoneNumber = "123456",
                CreatedAt = DateTime.UtcNow
            };
            var receipt = new StockReceipt
            {
                Supplier = supplier,
                ReceivedByUser = user,
                ReceiptNumber = "receipt-1",
                ReceiptDate = DateTime.UtcNow
            };
            foreach (var batch in batches)
            {
                var receiptDetail = new StockReceiptDetail
                {
                    StockReceipt = receipt,
                    Medicine = medicine,
                    QuantityReceived = batch.Quantity
                };
                receiptDetail.Batch = new MedicineBatch
                {
                    StockReceiptDetail = receiptDetail,
                    Medicine = medicine,
                    BatchNumber = batch.BatchNumber,
                    ExpiryDate = batch.Expiry,
                    RemainingQuantity = batch.Quantity,
                    CostPrice = 10m,
                    CreatedAt = DateTime.UtcNow
                };
                receipt.Details.Add(receiptDetail);
            }

            db.StockReceipts.Add(receipt);
            db.SystemSettings.Add(new SystemSetting
            {
                SettingId = 1,
                VATRate = 15m,
                NearExpiryDays = 90,
                MaxCashierDiscount = 5m,
                UpdatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            return new TestDatabase(connection, db, role);
        }

        public SalesService Service() =>
            new(
                Db,
                new TestCurrentUser(Role),
                new TestSettings(),
                new StockMovementService(Db));

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }

    private sealed class TestCurrentUser : ICurrentUserService
    {
        public TestCurrentUser(string roleName) => RoleName = roleName;

        public int? UserId => 1;
        public string? Username => "tester";
        public string? RoleName { get; }
        public string? SessionId => "session";
        public bool IsAuthenticated => true;
    }

    private sealed class TestSettings : ISettingsService
    {
        public Task<SystemSetting> GetSettingsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new SystemSetting
            {
                SettingId = 1,
                VATRate = 15m,
                NearExpiryDays = 90,
                MaxCashierDiscount = 5m,
                UpdatedAt = DateTime.UtcNow
            });

        public void InvalidateCache() { }
    }
}
