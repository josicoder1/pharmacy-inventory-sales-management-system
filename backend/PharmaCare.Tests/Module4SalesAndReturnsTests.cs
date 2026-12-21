using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PharmaCare.API.Data;
using PharmaCare.API.DTOs;
using PharmaCare.API.DTOs.Returns;
using PharmaCare.API.Entities;
using PharmaCare.API.Exceptions;
using PharmaCare.API.Helpers;
using PharmaCare.API.Interfaces;
using PharmaCare.API.Services;
using Xunit;

namespace PharmaCare.Tests;

public sealed class Module4SalesAndReturnsTests
{
    [Fact]
    public async Task CreateSale_CashierExceedingDiscountLimit_WithValidPharmacistApproval_Succeeds()
    {
        await using var db = await Module4TestDb.CreateAsync("Cashier");
        var request = new CreateSaleRequest
        {
            Items = [new SaleItemRequest { MedicineId = 1, Quantity = 1 }],
            DiscountPercent = 10m,
            DiscountReason = "Senior citizen discount",
            ApproverUsername = "pharmacist1",
            ApproverPassword = "Password@123",
            PaymentMethod = "Cash",
            AmountReceived = 1100m
        };

        var sale = await db.SalesService().CreateAsync(request, default);

        Assert.Equal(1000m, sale.Subtotal);
        Assert.Equal(100m, sale.DiscountAmount);
        Assert.Equal(135m, sale.VATAmount);
        Assert.Equal(1035m, sale.GrandTotal);
        Assert.Equal(65m, sale.ChangeAmount);

        var persisted = await db.Db.Sales.SingleAsync(s => s.SaleId == sale.SaleId);
        Assert.Equal(2, persisted.DiscountApprovedBy); // pharmacist1
        Assert.Equal("Senior citizen discount", persisted.DiscountReason);
    }

    [Fact]
    public async Task CreateSale_CashierExceedingDiscountLimit_WithInvalidPassword_ThrowsUnauthorized()
    {
        await using var db = await Module4TestDb.CreateAsync("Cashier");
        var request = new CreateSaleRequest
        {
            Items = [new SaleItemRequest { MedicineId = 1, Quantity = 1 }],
            DiscountPercent = 10m,
            DiscountReason = "Test",
            ApproverUsername = "pharmacist1",
            ApproverPassword = "WrongPassword!",
            PaymentMethod = "Cash",
            AmountReceived = 1100m
        };

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            db.SalesService().CreateAsync(request, default));
    }

    [Fact]
    public async Task CreateSale_MobileMoney_RequiresPaymentReference_AndZeroChange()
    {
        await using var db = await Module4TestDb.CreateAsync("Cashier");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            db.SalesService().CreateAsync(new CreateSaleRequest
            {
                Items = [new SaleItemRequest { MedicineId = 1, Quantity = 1 }],
                PaymentMethod = "Mobile money",
                AmountReceived = 1150m,
                PaymentReference = null
            }, default));

        var sale = await db.SalesService().CreateAsync(new CreateSaleRequest
        {
            Items = [new SaleItemRequest { MedicineId = 1, Quantity = 1 }],
            PaymentMethod = "Mobile money",
            AmountReceived = 1150m,
            PaymentReference = "TXN-998877"
        }, default);

        Assert.Equal("Mobile money", sale.PaymentMethod);
        Assert.Equal(0m, sale.ChangeAmount);
    }

    [Fact]
    public async Task CreateSale_PrescriptionOnly_AllowsCartLevelOrItemLevelReference_AndRejectsMissing()
    {
        await using var db = await Module4TestDb.CreateAsync("Pharmacist");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            db.SalesService().CreateAsync(new CreateSaleRequest
            {
                Items = [new SaleItemRequest { MedicineId = 2, Quantity = 1 }],
                PaymentMethod = "Cash",
                AmountReceived = 600m
            }, default));

        var sale = await db.SalesService().CreateAsync(new CreateSaleRequest
        {
            Items = [new SaleItemRequest { MedicineId = 2, Quantity = 1 }],
            PrescriptionReferenceNumber = "RX-CART-2026",
            PaymentMethod = "Bank transfer",
            AmountReceived = 575m,
            PaymentReference = "BANK-001"
        }, default);

        var detail = await db.Db.SaleDetails.SingleAsync(d => d.SaleId == sale.SaleId);
        Assert.Equal("RX-CART-2026", detail.PrescriptionReferenceNumber);
    }

    [Fact]
    public async Task ReceiptAndHistory_CashierCannotAccessOtherCashierSale_AndReprintDoesNotDeductStock()
    {
        await using var db = await Module4TestDb.CreateAsync("Pharmacist", userId: 2);
        var sale = await db.SalesService().CreateAsync(new CreateSaleRequest
        {
            Items = [new SaleItemRequest { MedicineId = 1, Quantity = 2 }],
            PaymentMethod = "Cash",
            AmountReceived = 2300m
        }, default);

        var stockAfterSale = (await db.Db.MedicineBatches.Where(b => b.MedicineId == 1).SumAsync(b => b.RemainingQuantity));

        var receipt = await db.SalesService().GetReceiptAsync(sale.SaleId, reprint: true, default);
        Assert.True(receipt.IsReprint);
        Assert.Equal("PharmaCare Pharmacy", receipt.ReceiptHeader);
        Assert.Equal(stockAfterSale, await db.Db.MedicineBatches.Where(b => b.MedicineId == 1).SumAsync(b => b.RemainingQuantity));

        // Switch to Cashier (userId: 3)
        var cashierSalesService = db.SalesService(role: "Cashier", userId: 3);
        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            cashierSalesService.GetReceiptAsync(sale.SaleId, reprint: false, default));
        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            cashierSalesService.GetByIdAsync(sale.SaleId, default));

        var cashierList = await cashierSalesService.GetAllAsync(null, null, 2, null, null, default);
        Assert.Empty(cashierList);
    }

    [Fact]
    public async Task CancelSale_SameDay_RestoresOriginalBatches_WritesMovementAndAudit_AndBlocksCashier()
    {
        await using var db = await Module4TestDb.CreateAsync("Cashier", userId: 3);
        var sale = await db.SalesService().CreateAsync(new CreateSaleRequest
        {
            Items = [new SaleItemRequest { MedicineId = 1, Quantity = 6 }],
            PaymentMethod = "Cash",
            AmountReceived = 6900m
        }, default);

        // Cashier cannot cancel
        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            db.SalesService().CancelAsync(sale.SaleId, new CancelSaleRequest { CancellationReason = "Mistake" }, default));

        // Pharmacist cancels same-day
        var pharmacistSales = db.SalesService(role: "Pharmacist", userId: 2);
        var cancelResult = await pharmacistSales.CancelAsync(
            sale.SaleId,
            new CancelSaleRequest { CancellationReason = "Customer changed mind" },
            default);

        Assert.Equal("Cancelled", cancelResult.Status);
        Assert.Equal(6, cancelResult.RestoredTotalQuantity);

        var batches = await db.Db.MedicineBatches.Where(b => b.MedicineId == 1).OrderBy(b => b.ExpiryDate).ToListAsync();
        Assert.Equal(3, batches[0].RemainingQuantity);
        Assert.Equal(5, batches[1].RemainingQuantity);

        Assert.Equal(2, await db.Db.StockMovements.CountAsync(m => m.MovementType == "Cancellation" && m.QuantityChange > 0));
        Assert.Equal(1, await db.Db.AuditLogs.CountAsync(a => a.ActionType == "CANCEL" && a.TableName == "Sales"));

        // Re-cancel rejected
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            pharmacistSales.CancelAsync(sale.SaleId, new CancelSaleRequest { CancellationReason = "Again" }, default));
    }

    [Fact]
    public async Task CancelSale_DifferentDay_ThrowsInvalidOperation()
    {
        await using var db = await Module4TestDb.CreateAsync("Pharmacist", userId: 2);
        var sale = await db.SalesService().CreateAsync(new CreateSaleRequest
        {
            Items = [new SaleItemRequest { MedicineId = 1, Quantity = 1 }],
            PaymentMethod = "Cash",
            AmountReceived = 1150m
        }, default);

        var persisted = await db.Db.Sales.SingleAsync(s => s.SaleId == sale.SaleId);
        persisted.SaleDate = DateTime.UtcNow.AddDays(-1);
        await db.Db.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            db.SalesService().CancelAsync(sale.SaleId, new CancelSaleRequest { CancellationReason = "Too late" }, default));
    }

    [Fact]
    public async Task Returns_UnexpiredRestocksAndExpiredWritesOff_AndEnforcesSevenDaysAndCumulativeQty()
    {
        await using var db = await Module4TestDb.CreateAsync("Pharmacist", userId: 2);
        var sale = await db.SalesService().CreateAsync(new CreateSaleRequest
        {
            Items = [new SaleItemRequest { MedicineId = 1, Quantity = 5 }],
            PaymentMethod = "Cash",
            AmountReceived = 5750m
        }, default);

        var returnable = await db.ReturnService().GetReturnableByReceiptAsync(sale.ReceiptNumber, default);
        Assert.True(returnable.IsEligible);
        Assert.Single(returnable.Items);
        Assert.Equal(5, returnable.Items[0].ReturnableQty);

        var saleDetailId = returnable.Items[0].SaleDetailId;

        // Expire the first batch (batchId 1, which had 3 allocated) to test expired write-off vs unexpired restock
        var firstBatch = await db.Db.MedicineBatches.OrderBy(b => b.ExpiryDate).FirstAsync(b => b.MedicineId == 1);
        firstBatch.ExpiryDate = DateOnly.FromDateTime(DateTime.Today);
        await db.Db.SaveChangesAsync();

        // Return 4 units: 3 from expired batch (WriteOff=3, Restock=0), 1 from unexpired batch (Restock=1, WriteOff=0)
        var ret = await db.ReturnService().CreateAsync(new CreateReturnRequest
        {
            SaleId = sale.SaleId,
            ReturnReason = "Wrong strength",
            Items = [new ReturnItemRequest { SaleDetailId = saleDetailId, QuantityReturned = 4, IsUnopenedConfirmed = true }]
        }, default);

        Assert.Equal(4000m, ret.TotalRefund);
        Assert.Equal(2, ret.Details.Count);
        Assert.Equal(0, ret.Details[0].RestockedQuantity);
        Assert.Equal(3, ret.Details[0].WriteOffQuantity);
        Assert.Equal(1, ret.Details[1].RestockedQuantity);
        Assert.Equal(0, ret.Details[1].WriteOffQuantity);

        // Only 1 Return StockMovement (for unexpired batch)
        var returnMovements = await db.Db.StockMovements.Where(m => m.MovementType == "Return").ToListAsync();
        Assert.Single(returnMovements);
        Assert.Equal(1, returnMovements[0].QuantityChange);

        // Cumulative return exceeding sold qty (5 - 4 = 1 remaining, try 2)
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            db.ReturnService().CreateAsync(new CreateReturnRequest
            {
                SaleId = sale.SaleId,
                ReturnReason = "Too many",
                Items = [new ReturnItemRequest { SaleDetailId = saleDetailId, QuantityReturned = 2, IsUnopenedConfirmed = true }]
            }, default));

        // Cashier cannot process returns
        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            db.ReturnService(role: "Cashier", userId: 3).CreateAsync(new CreateReturnRequest
            {
                SaleId = sale.SaleId,
                ReturnReason = "Cashier attempt",
                Items = [new ReturnItemRequest { SaleDetailId = saleDetailId, QuantityReturned = 1, IsUnopenedConfirmed = true }]
            }, default));
    }

    [Fact]
    public async Task CreateSale_InactiveMedicine_AndInactiveApprover_AreRejected()
    {
        await using var db = await Module4TestDb.CreateAsync("Cashier");

        // Deactivate medicine 1
        var med = await db.Db.Medicines.SingleAsync(m => m.MedicineId == 1);
        med.IsActive = false;
        await db.Db.SaveChangesAsync();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            db.SalesService().CreateAsync(new CreateSaleRequest
            {
                Items = [new SaleItemRequest { MedicineId = 1, Quantity = 1 }],
                PaymentMethod = "Cash",
                AmountReceived = 1150m
            }, default));

        // Re-activate medicine 1, deactivate pharmacist1
        med.IsActive = true;
        var pharm = await db.Db.Users.SingleAsync(u => u.Username == "pharmacist1");
        pharm.IsActive = false;
        await db.Db.SaveChangesAsync();

        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            db.SalesService().CreateAsync(new CreateSaleRequest
            {
                Items = [new SaleItemRequest { MedicineId = 1, Quantity = 1 }],
                DiscountPercent = 10m,
                DiscountReason = "Promo",
                ApproverUsername = "pharmacist1",
                ApproverPassword = "Password@123",
                PaymentMethod = "Cash",
                AmountReceived = 1100m
            }, default));
    }

    [Fact]
    public async Task CancelSale_WithExistingReturns_ThrowsInvalidOperation()
    {
        await using var db = await Module4TestDb.CreateAsync("Pharmacist", userId: 2);
        var sale = await db.SalesService().CreateAsync(new CreateSaleRequest
        {
            Items = [new SaleItemRequest { MedicineId = 1, Quantity = 2 }],
            PaymentMethod = "Cash",
            AmountReceived = 2300m
        }, default);

        var detailId = (await db.Db.SaleDetails.SingleAsync(d => d.SaleId == sale.SaleId)).SaleDetailId;
        await db.ReturnService().CreateAsync(new CreateReturnRequest
        {
            SaleId = sale.SaleId,
            ReturnReason = "Partial return",
            Items = [new ReturnItemRequest { SaleDetailId = detailId, QuantityReturned = 1, IsUnopenedConfirmed = true }]
        }, default);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            db.SalesService().CancelAsync(sale.SaleId, new CancelSaleRequest { CancellationReason = "Cancel after return" }, default));
    }

    [Fact]
    public async Task Returns_AfterSevenDays_AndWithoutUnopenedConfirmation_AreRejected()
    {
        await using var db = await Module4TestDb.CreateAsync("Pharmacist", userId: 2);
        var sale = await db.SalesService().CreateAsync(new CreateSaleRequest
        {
            Items = [new SaleItemRequest { MedicineId = 1, Quantity = 2 }],
            PaymentMethod = "Cash",
            AmountReceived = 2300m
        }, default);

        var detailId = (await db.Db.SaleDetails.SingleAsync(d => d.SaleId == sale.SaleId)).SaleDetailId;

        await Assert.ThrowsAsync<ArgumentException>(() =>
            db.ReturnService().CreateAsync(new CreateReturnRequest
            {
                SaleId = sale.SaleId,
                ReturnReason = "Opened box",
                Items = [new ReturnItemRequest { SaleDetailId = detailId, QuantityReturned = 1, IsUnopenedConfirmed = false }]
            }, default));

        var persisted = await db.Db.Sales.SingleAsync(s => s.SaleId == sale.SaleId);
        persisted.SaleDate = DateTime.UtcNow.AddDays(-8);
        await db.Db.SaveChangesAsync();

        var returnable = await db.ReturnService().GetReturnableByReceiptAsync(sale.ReceiptNumber, default);
        Assert.False(returnable.IsEligible);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            db.ReturnService().CreateAsync(new CreateReturnRequest
            {
                SaleId = sale.SaleId,
                ReturnReason = "Expired window",
                Items = [new ReturnItemRequest { SaleDetailId = detailId, QuantityReturned = 1, IsUnopenedConfirmed = true }]
            }, default));
    }

    [Fact]
    public async Task SalesHistory_PharmacistFiltersByStatusAndReceiptNumber()
    {
        await using var db = await Module4TestDb.CreateAsync("Pharmacist", userId: 2);
        var s1 = await db.SalesService().CreateAsync(new CreateSaleRequest
        {
            Items = [new SaleItemRequest { MedicineId = 1, Quantity = 1 }],
            PaymentMethod = "Cash",
            AmountReceived = 1150m
        }, default);
        var s2 = await db.SalesService().CreateAsync(new CreateSaleRequest
        {
            Items = [new SaleItemRequest { MedicineId = 1, Quantity = 1 }],
            PaymentMethod = "Bank transfer",
            AmountReceived = 1150m,
            PaymentReference = "BNK-123"
        }, default);

        await db.SalesService().CancelAsync(s2.SaleId, new CancelSaleRequest { CancellationReason = "Test" }, default);

        var completed = await db.SalesService().GetAllAsync(null, null, null, "Completed", null, default);
        Assert.Single(completed);
        Assert.Equal(s1.SaleId, completed[0].SaleId);

        var byReceipt = await db.SalesService().GetAllAsync(null, null, null, null, s2.ReceiptNumber, default);
        Assert.Single(byReceipt);
        Assert.Equal("Cancelled", byReceipt[0].Status);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsFullSaleDetails_IncludingAllocationsPaymentAndReturns()
    {
        await using var db = await Module4TestDb.CreateAsync("Cashier", userId: 3);
        var sale = await db.SalesService().CreateAsync(new CreateSaleRequest
        {
            Items = [new SaleItemRequest { MedicineId = 1, Quantity = 5 }],
            DiscountPercent = 10m,
            DiscountReason = "Loyalty discount",
            ApproverUsername = "pharmacist1",
            ApproverPassword = "Password@123",
            PaymentMethod = "Cash",
            AmountReceived = 5500m
        }, default);

        var detailId = (await db.Db.SaleDetails.SingleAsync(d => d.SaleId == sale.SaleId)).SaleDetailId;
        await db.ReturnService(role: "Pharmacist", userId: 2).CreateAsync(new CreateReturnRequest
        {
            SaleId = sale.SaleId,
            ReturnReason = "Partial return",
            Items = [new ReturnItemRequest { SaleDetailId = detailId, QuantityReturned = 2, IsUnopenedConfirmed = true }]
        }, default);

        var full = await db.SalesService().GetByIdAsync(sale.SaleId, default);

        Assert.Equal(sale.SaleId, full.SaleId);
        Assert.Equal("Pharm One", full.DiscountApprovedByName);
        Assert.Equal("Loyalty discount", full.DiscountReason);
        Assert.NotNull(full.Payment);
        Assert.Equal("Cash", full.Payment!.PaymentMethod);
        Assert.Single(full.Details);
        Assert.Equal(2, full.Details[0].BatchAllocations.Count);
        Assert.Single(full.Returns);
        Assert.Equal(2000m, full.Returns[0].TotalRefund);
    }

    [Fact]
    public async Task CreateSale_BankTransferWithoutReference_ThrowsArgumentException()
    {
        await using var db = await Module4TestDb.CreateAsync("Cashier");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            db.SalesService().CreateAsync(new CreateSaleRequest
            {
                Items = [new SaleItemRequest { MedicineId = 1, Quantity = 1 }],
                PaymentMethod = "Bank transfer",
                AmountReceived = 1150m,
                PaymentReference = "   "
            }, default));
    }

    private sealed class Module4TestDb : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;

        static Module4TestDb()
        {
            SQLitePCL.raw.SetProvider(new SQLitePCL.SQLite3Provider_sqlite3());
        }

        private Module4TestDb(SqliteConnection connection, PharmacyDbContext db, string role, int userId)
        {
            _connection = connection;
            Db = db;
            _role = role;
            _userId = userId;
        }

        public PharmacyDbContext Db { get; }
        private readonly string _role;
        private readonly int _userId;

        public static async Task<Module4TestDb> CreateAsync(string role, int userId = 3)
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();
            connection.CreateFunction<string?, int>("LEN", value => value?.Length ?? 0);

            var options = new DbContextOptionsBuilder<PharmacyDbContext>()
                .UseSqlite(connection)
                .Options;
            var db = new PharmacyDbContext(options);
            await db.Database.EnsureCreatedAsync();

            var adminRole = new UserRole { RoleId = 1, RoleName = "Administrator" };
            var pharmRole = new UserRole { RoleId = 2, RoleName = "Pharmacist" };
            var cashierRole = new UserRole { RoleId = 3, RoleName = "Cashier" };
            db.UserRoles.AddRange(adminRole, pharmRole, cashierRole);

            var hash = PasswordHasher.Hash("Password@123");
            var admin = new User { UserId = 1, RoleId = 1, Username = "admin1", FullName = "Admin One", PasswordHash = hash, IsActive = true, CreatedAt = DateTime.UtcNow };
            var pharm = new User { UserId = 2, RoleId = 2, Username = "pharmacist1", FullName = "Pharm One", PasswordHash = hash, IsActive = true, CreatedAt = DateTime.UtcNow };
            var cashier = new User { UserId = 3, RoleId = 3, Username = "cashier1", FullName = "Cashier One", PasswordHash = hash, IsActive = true, CreatedAt = DateTime.UtcNow };
            db.Users.AddRange(admin, pharm, cashier);

            var category = new MedicineCategory { CategoryName = "General" };
            var otc = new Medicine
            {
                MedicineId = 1,
                Category = category,
                MedicineName = "Paracetamol",
                GenericName = "Acetaminophen",
                Strength = "500mg",
                DosageForm = "Tablet",
                Unit = "pack",
                SellingPrice = 1000m,
                ReorderLevel = 5,
                IsPrescriptionOnly = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            var rx = new Medicine
            {
                MedicineId = 2,
                Category = category,
                MedicineName = "Amoxicillin",
                GenericName = "Amoxicillin",
                Strength = "500mg",
                DosageForm = "Capsule",
                Unit = "pack",
                SellingPrice = 500m,
                ReorderLevel = 5,
                IsPrescriptionOnly = true,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            db.Medicines.AddRange(otc, rx);

            var supplier = new Supplier { SupplierName = "Main Supplier", PhoneNumber = "0911000000", CreatedAt = DateTime.UtcNow };
            var receipt = new StockReceipt { Supplier = supplier, ReceivedBy = 1, ReceiptNumber = "SR-1", ReceiptDate = DateTime.UtcNow };

            var d1 = new StockReceiptDetail { StockReceipt = receipt, Medicine = otc, QuantityReceived = 3 };
            d1.Batch = new MedicineBatch { StockReceiptDetail = d1, Medicine = otc, BatchNumber = "B-EARLY", ExpiryDate = DateOnly.FromDateTime(DateTime.Today.AddDays(10)), RemainingQuantity = 3, CostPrice = 500m, CreatedAt = DateTime.UtcNow };
            var d2 = new StockReceiptDetail { StockReceipt = receipt, Medicine = otc, QuantityReceived = 5 };
            d2.Batch = new MedicineBatch { StockReceiptDetail = d2, Medicine = otc, BatchNumber = "B-LATE", ExpiryDate = DateOnly.FromDateTime(DateTime.Today.AddDays(30)), RemainingQuantity = 5, CostPrice = 500m, CreatedAt = DateTime.UtcNow };
            var d3 = new StockReceiptDetail { StockReceipt = receipt, Medicine = rx, QuantityReceived = 10 };
            d3.Batch = new MedicineBatch { StockReceiptDetail = d3, Medicine = rx, BatchNumber = "B-RX", ExpiryDate = DateOnly.FromDateTime(DateTime.Today.AddDays(60)), RemainingQuantity = 10, CostPrice = 250m, CreatedAt = DateTime.UtcNow };

            receipt.Details.Add(d1);
            receipt.Details.Add(d2);
            receipt.Details.Add(d3);
            db.StockReceipts.Add(receipt);

            db.SystemSettings.Add(new SystemSetting
            {
                SettingId = 1,
                VATRate = 15m,
                NearExpiryDays = 90,
                MaxCashierDiscount = 5m,
                ReceiptHeader = "PharmaCare Pharmacy",
                UpdatedAt = DateTime.UtcNow
            });

            await db.SaveChangesAsync();
            return new Module4TestDb(connection, db, role, userId);
        }

        public SalesService SalesService(string? role = null, int? userId = null) =>
            new(
                Db,
                new TestUser(userId ?? _userId, role ?? _role),
                new TestSettings(),
                new StockMovementService(Db),
                new AuditService(Db));

        public ReturnService ReturnService(string? role = null, int? userId = null) =>
            new(
                Db,
                new TestUser(userId ?? _userId, role ?? _role),
                new StockMovementService(Db),
                new AuditService(Db));

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }

    private sealed class TestUser : ICurrentUserService
    {
        public TestUser(int userId, string roleName)
        {
            UserId = userId;
            RoleName = roleName;
        }

        public int? UserId { get; }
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
                ReceiptHeader = "PharmaCare Pharmacy",
                UpdatedAt = DateTime.UtcNow
            });

        public void InvalidateCache() { }
    }
}
