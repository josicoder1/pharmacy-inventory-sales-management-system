using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PharmaCare.API.Data;
using PharmaCare.API.DTOs;
using PharmaCare.API.DTOs.PurchaseOrders;
using PharmaCare.API.DTOs.StockReceipts;
using PharmaCare.API.Entities;
using PharmaCare.API.Interfaces;
using PharmaCare.API.Services;
using Xunit;

namespace PharmaCare.Tests;

public sealed class PurchasingAndReceivingTests
{
    [Fact]
    public async Task GetSuggestedReorderAsync_ExcludesExpiredBatchesAndInactiveMedicines()
    {
        await using var database = await TestDatabase.CreateAsync();
        var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);

        await database.SeedBatchAsync(database.LowStockMedicineId, "EXP-TODAY", today, 50, 40m);
        await database.SeedBatchAsync(database.PartialStockMedicineId, "VALID-PARTIAL", today.AddDays(120), 8, 55m);
        await database.SeedBatchAsync(database.SufficientStockMedicineId, "VALID-OK", today.AddDays(180), 30, 15m);

        var suggestions = await database.PurchaseOrderService().GetSuggestedReorderAsync();

        Assert.Equal(2, suggestions.Count);

        var low = Assert.Single(suggestions, x => x.MedicineId == database.LowStockMedicineId);
        Assert.Equal(0, low.AvailableQuantity);
        Assert.Equal(40, low.SuggestedQuantity);

        var partial = Assert.Single(suggestions, x => x.MedicineId == database.PartialStockMedicineId);
        Assert.Equal(8, partial.AvailableQuantity);
        Assert.Equal(22, partial.SuggestedQuantity);
        Assert.Equal(55m, partial.LastUnitCost);
        Assert.Equal(180m, partial.SellingPrice);
    }

    [Fact]
    public async Task PurchaseOrder_DraftCrudApproveCancel_EnforcesBr16AndWorkflowRules()
    {
        await using var database = await TestDatabase.CreateAsync();
        var poService = database.PurchaseOrderService();

        // Create Draft PO (US-21)
        var draft = await poService.CreateAsync(new CreatePurchaseOrderRequest
        {
            SupplierId = database.ActiveSupplierId,
            Lines =
            [
                new PurchaseOrderLineRequest { MedicineId = database.LowStockMedicineId, QuantityOrdered = 10, UnitCost = 50m }
            ]
        });

        Assert.Equal("Draft", draft.Status);
        Assert.StartsWith($"PO-{DateTime.UtcNow.Year}-", draft.OrderNumber);
        Assert.Equal(10, draft.TotalOutstandingQuantity);

        // Edit Draft PO (US-21)
        var updated = await poService.UpdateAsync(draft.PurchaseOrderId, new UpdatePurchaseOrderRequest
        {
            SupplierId = database.ActiveSupplierId,
            Lines =
            [
                new PurchaseOrderLineRequest { MedicineId = database.LowStockMedicineId, QuantityOrdered = 12, UnitCost = 52m },
                new PurchaseOrderLineRequest { MedicineId = database.PartialStockMedicineId, QuantityOrdered = 6, UnitCost = 70m }
            ]
        });

        Assert.Equal(2, updated.Lines.Count);
        Assert.Equal(18, updated.TotalQuantityOrdered);

        // Approve PO (US-22)
        var approved = await poService.ApproveAsync(draft.PurchaseOrderId);
        Assert.Equal("Approved", approved.Status);
        Assert.Equal(database.UserId, approved.ApprovedBy);
        Assert.NotNull(approved.ApprovedDate);

        // BR-16: Edit / Delete non-Draft PO must be rejected
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            poService.UpdateAsync(draft.PurchaseOrderId, new UpdatePurchaseOrderRequest
            {
                SupplierId = database.ActiveSupplierId,
                Lines = [new PurchaseOrderLineRequest { MedicineId = database.LowStockMedicineId, QuantityOrdered = 1 }]
            }));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            poService.DeleteAsync(draft.PurchaseOrderId));

        // Cancel a separate Draft PO with reason & delete another Draft PO
        var draftForCancel = await poService.CreateAsync(new CreatePurchaseOrderRequest
        {
            SupplierId = database.ActiveSupplierId,
            Lines = [new PurchaseOrderLineRequest { MedicineId = database.LowStockMedicineId, QuantityOrdered = 4 }]
        });

        await Assert.ThrowsAsync<ArgumentException>(() =>
            poService.CancelAsync(draftForCancel.PurchaseOrderId, new CancelPurchaseOrderRequest { CancellationReason = "   " }));

        var cancelled = await poService.CancelAsync(
            draftForCancel.PurchaseOrderId,
            new CancelPurchaseOrderRequest { CancellationReason = "Duplicate order" });
        Assert.Equal("Cancelled", cancelled.Status);
        Assert.Equal("Duplicate order", cancelled.CancellationReason);
        Assert.Equal(database.UserId, cancelled.CancelledBy);

        var draftForDelete = await poService.CreateAsync(new CreatePurchaseOrderRequest
        {
            SupplierId = database.ActiveSupplierId,
            Lines = [new PurchaseOrderLineRequest { MedicineId = database.LowStockMedicineId, QuantityOrdered = 2 }]
        });
        await poService.DeleteAsync(draftForDelete.PurchaseOrderId);
        await Assert.ThrowsAsync<KeyNotFoundException>(() => poService.GetByIdAsync(draftForDelete.PurchaseOrderId));
    }

    [Fact]
    public async Task StockReceipt_DirectDelivery_ValidatesExpiryDuplicatesAndWritesMovement()
    {
        await using var database = await TestDatabase.CreateAsync();
        var srService = database.StockReceiptService();
        var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);

        // Reject expiry == today or past (BR-04, US-06)
        var exToday = await Assert.ThrowsAsync<ArgumentException>(() =>
            srService.CreateAsync(new CreateStockReceiptRequest
            {
                SupplierId = database.ActiveSupplierId,
                Lines =
                [
                    new StockReceiptLineRequest
                    {
                        MedicineId = database.LowStockMedicineId,
                        BatchNumber = "BATCH-EXP-01",
                        ExpiryDate = today,
                        QuantityReceived = 5,
                        CostPrice = 10m
                    }
                ]
            }));
        Assert.Contains("Expired medicine cannot be received", exToday.Message);

        // Valid direct delivery
        var receipt = await srService.CreateAsync(new CreateStockReceiptRequest
        {
            SupplierId = database.ActiveSupplierId,
            SupplierInvoiceNumber = "INV-1001",
            Notes = "Direct urgent delivery",
            Lines =
            [
                new StockReceiptLineRequest
                {
                    MedicineId = database.LowStockMedicineId,
                    BatchNumber = "DIR-BATCH-01",
                    ExpiryDate = today.AddDays(180),
                    QuantityReceived = 15,
                    CostPrice = 45m
                }
            ]
        });

        Assert.Equal(15, receipt.TotalQuantityReceived);
        var line = Assert.Single(receipt.Lines);
        Assert.Equal(15, line.RemainingQuantity);

        var movement = await database.Db.StockMovements.SingleAsync();
        Assert.Equal("Receipt", movement.MovementType);
        Assert.Equal(15, movement.QuantityChange);
        Assert.Equal(line.StockReceiptDetailId, movement.StockReceiptDetailId);

        // Reject duplicate (MedicineId, BatchNumber)
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            srService.CreateAsync(new CreateStockReceiptRequest
            {
                SupplierId = database.ActiveSupplierId,
                Lines =
                [
                    new StockReceiptLineRequest
                    {
                        MedicineId = database.LowStockMedicineId,
                        BatchNumber = "DIR-BATCH-01",
                        ExpiryDate = today.AddDays(200),
                        QuantityReceived = 3,
                        CostPrice = 45m
                    }
                ]
            }));
    }

    [Fact]
    public async Task StockReceipt_AgainstPurchaseOrder_TransitionsPartialToReceivedAndBlocksOverReceive()
    {
        await using var database = await TestDatabase.CreateAsync();
        var poService = database.PurchaseOrderService();
        var srService = database.StockReceiptService();
        var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);

        var po = await poService.CreateAsync(new CreatePurchaseOrderRequest
        {
            SupplierId = database.ActiveSupplierId,
            Lines =
            [
                new PurchaseOrderLineRequest { MedicineId = database.LowStockMedicineId, QuantityOrdered = 10, UnitCost = 40m },
                new PurchaseOrderLineRequest { MedicineId = database.PartialStockMedicineId, QuantityOrdered = 5, UnitCost = 60m }
            ]
        });
        po = await poService.ApproveAsync(po.PurchaseOrderId);

        var poLine1 = po.Lines.Single(l => l.MedicineId == database.LowStockMedicineId);
        var poLine2 = po.Lines.Single(l => l.MedicineId == database.PartialStockMedicineId);

        // Partial delivery: 6 of 10 on line 1
        var partialReceipt = await srService.CreateAsync(new CreateStockReceiptRequest
        {
            SupplierId = database.ActiveSupplierId,
            PurchaseOrderId = po.PurchaseOrderId,
            Lines =
            [
                new StockReceiptLineRequest
                {
                    PurchaseOrderDetailId = poLine1.PurchaseOrderDetailId,
                    MedicineId = poLine1.MedicineId,
                    BatchNumber = "PO-B1",
                    ExpiryDate = today.AddDays(200),
                    QuantityReceived = 6,
                    CostPrice = 40m
                }
            ]
        });

        Assert.Equal("Partially received", partialReceipt.PurchaseOrderStatus);

        // Cancel Partially received PO must be rejected (US-22)
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            poService.CancelAsync(po.PurchaseOrderId, new CancelPurchaseOrderRequest { CancellationReason = "Too late" }));

        // Over-receiving remaining outstanding (5 > 4) must be rejected (US-23)
        var overEx = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            srService.CreateAsync(new CreateStockReceiptRequest
            {
                SupplierId = database.ActiveSupplierId,
                PurchaseOrderId = po.PurchaseOrderId,
                Lines =
                [
                    new StockReceiptLineRequest
                    {
                        PurchaseOrderDetailId = poLine1.PurchaseOrderDetailId,
                        MedicineId = poLine1.MedicineId,
                        BatchNumber = "PO-OVER",
                        ExpiryDate = today.AddDays(200),
                        QuantityReceived = 5,
                        CostPrice = 40m
                    }
                ]
            }));
        Assert.Contains("Receiving quantity exceeds outstanding order", overEx.Message);

        // Final delivery: remaining 4 of line 1 + full 5 of line 2
        var finalReceipt = await srService.CreateAsync(new CreateStockReceiptRequest
        {
            SupplierId = database.ActiveSupplierId,
            PurchaseOrderId = po.PurchaseOrderId,
            Lines =
            [
                new StockReceiptLineRequest
                {
                    PurchaseOrderDetailId = poLine1.PurchaseOrderDetailId,
                    MedicineId = poLine1.MedicineId,
                    BatchNumber = "PO-B2",
                    ExpiryDate = today.AddDays(220),
                    QuantityReceived = 4,
                    CostPrice = 40m
                },
                new StockReceiptLineRequest
                {
                    PurchaseOrderDetailId = poLine2.PurchaseOrderDetailId,
                    MedicineId = poLine2.MedicineId,
                    BatchNumber = "PO-B3",
                    ExpiryDate = today.AddDays(240),
                    QuantityReceived = 5,
                    CostPrice = 60m
                }
            ]
        });

        Assert.Equal("Received", finalReceipt.PurchaseOrderStatus);

        var poList = await poService.GetAllAsync("Received", database.ActiveSupplierId, null, null);
        var summary = Assert.Single(poList);
        Assert.Equal(15, summary.TotalQuantityOrdered);
        Assert.Equal(15, summary.TotalQuantityReceived);

        var receiptList = await srService.GetAllAsync(database.ActiveSupplierId, po.PurchaseOrderId, null, null);
        Assert.Equal(2, receiptList.Count);

        var poDetail = await poService.GetByIdAsync(po.PurchaseOrderId);
        Assert.Equal(2, poDetail.Receipts.Count);
        Assert.Equal(15, poDetail.Receipts.Sum(r => r.TotalQuantityReceived));
    }

    [Fact]
    public async Task PurchaseOrder_GetReceivableAndMultiStatusFilter_ReturnsApprovedAndPartialOnly()
    {
        await using var database = await TestDatabase.CreateAsync();
        var poService = database.PurchaseOrderService();
        var srService = database.StockReceiptService();
        var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);

        var draftPo = await poService.CreateAsync(new CreatePurchaseOrderRequest
        {
            SupplierId = database.ActiveSupplierId,
            Lines = [new PurchaseOrderLineRequest { MedicineId = database.LowStockMedicineId, QuantityOrdered = 5, UnitCost = 40m }]
        });

        var approvedPo = await poService.CreateAsync(new CreatePurchaseOrderRequest
        {
            SupplierId = database.ActiveSupplierId,
            Lines = [new PurchaseOrderLineRequest { MedicineId = database.LowStockMedicineId, QuantityOrdered = 10, UnitCost = 40m }]
        });
        approvedPo = await poService.ApproveAsync(approvedPo.PurchaseOrderId);

        var partialPo = await poService.CreateAsync(new CreatePurchaseOrderRequest
        {
            SupplierId = database.ActiveSupplierId,
            Lines = [new PurchaseOrderLineRequest { MedicineId = database.PartialStockMedicineId, QuantityOrdered = 10, UnitCost = 60m }]
        });
        partialPo = await poService.ApproveAsync(partialPo.PurchaseOrderId);
        var partialLine = Assert.Single(partialPo.Lines);

        await srService.CreateAsync(new CreateStockReceiptRequest
        {
            SupplierId = database.ActiveSupplierId,
            PurchaseOrderId = partialPo.PurchaseOrderId,
            Lines =
            [
                new StockReceiptLineRequest
                {
                    PurchaseOrderDetailId = partialLine.PurchaseOrderDetailId,
                    MedicineId = partialLine.MedicineId,
                    BatchNumber = "PART-01",
                    ExpiryDate = today.AddDays(90),
                    QuantityReceived = 4,
                    CostPrice = 60m
                }
            ]
        });

        var approvedToCancel = await poService.CreateAsync(new CreatePurchaseOrderRequest
        {
            SupplierId = database.ActiveSupplierId,
            Lines = [new PurchaseOrderLineRequest { MedicineId = database.LowStockMedicineId, QuantityOrdered = 3 }]
        });
        await poService.ApproveAsync(approvedToCancel.PurchaseOrderId);
        var cancelledApproved = await poService.CancelAsync(
            approvedToCancel.PurchaseOrderId,
            new CancelPurchaseOrderRequest { CancellationReason = "Supplier out of stock" });
        Assert.Equal("Cancelled", cancelledApproved.Status);

        var receivable = await poService.GetReceivableAsync();
        Assert.Equal(2, receivable.Count);
        Assert.Contains(receivable, p => p.PurchaseOrderId == approvedPo.PurchaseOrderId && p.TotalOutstandingQuantity == 10);
        Assert.Contains(receivable, p => p.PurchaseOrderId == partialPo.PurchaseOrderId && p.TotalOutstandingQuantity == 6);
        Assert.DoesNotContain(receivable, p => p.PurchaseOrderId == draftPo.PurchaseOrderId || p.PurchaseOrderId == approvedToCancel.PurchaseOrderId);

        var filtered = await poService.GetAllAsync("approved,partially received", null, null, null);
        Assert.Equal(2, filtered.Count);
    }

    [Fact]
    public async Task StockReceipt_CaseInsensitiveBatchCheckAndSaleFefoIntegration_WorksEndToEnd()
    {
        await using var database = await TestDatabase.CreateAsync();
        var srService = database.StockReceiptService();
        var salesService = database.SalesService();
        var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);

        // Receive two batches with different expiry dates
        await srService.CreateAsync(new CreateStockReceiptRequest
        {
            SupplierId = database.ActiveSupplierId,
            SupplierInvoiceNumber = "INV-FEFO-1",
            Lines =
            [
                new StockReceiptLineRequest
                {
                    MedicineId = database.LowStockMedicineId,
                    BatchNumber = "M3-LATE",
                    ExpiryDate = today.AddDays(300),
                    QuantityReceived = 10,
                    CostPrice = 50m
                },
                new StockReceiptLineRequest
                {
                    MedicineId = database.LowStockMedicineId,
                    BatchNumber = "M3-EARLY",
                    ExpiryDate = today.AddDays(45),
                    QuantityReceived = 4,
                    CostPrice = 50m
                }
            ]
        });

        // Case-insensitive duplicate batch check (SQLite & SQL Server consistency)
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            srService.CreateAsync(new CreateStockReceiptRequest
            {
                SupplierId = database.ActiveSupplierId,
                Lines =
                [
                    new StockReceiptLineRequest
                    {
                        MedicineId = database.LowStockMedicineId,
                        BatchNumber = "m3-early",
                        ExpiryDate = today.AddDays(60),
                        QuantityReceived = 2,
                        CostPrice = 50m
                    }
                ]
            }));

        // Sell 6 units via Module 4 SalesService: must deduct 4 from M3-EARLY first, then 2 from M3-LATE
        var sale = await salesService.CreateAsync(new CreateSaleRequest
        {
            Items = [new SaleItemRequest { MedicineId = database.LowStockMedicineId, Quantity = 6 }],
            DiscountPercent = 0m,
            PaymentMethod = "Cash",
            AmountReceived = 1000m
        }, default);

        Assert.True(sale.SaleId > 0);
        Assert.Equal(828m, sale.GrandTotal); // 6 * 120 = 720 + 15% VAT (108) = 828
        var persistedSale = await database.Db.Sales.SingleAsync(s => s.SaleId == sale.SaleId);
        Assert.Equal("Completed", persistedSale.Status);

        var batches = await database.Db.MedicineBatches
            .Where(b => b.MedicineId == database.LowStockMedicineId)
            .OrderBy(b => b.ExpiryDate)
            .ToListAsync();
        Assert.Equal("M3-EARLY", batches[0].BatchNumber);
        Assert.Equal(0, batches[0].RemainingQuantity);
        Assert.Equal("M3-LATE", batches[1].BatchNumber);
        Assert.Equal(8, batches[1].RemainingQuantity);

        var movements = await database.Db.StockMovements.ToListAsync();
        Assert.Equal(2, movements.Count(m => m.MovementType == "Receipt"));
        Assert.Equal(2, movements.Count(m => m.MovementType == "Sale"));
        Assert.Equal(8, movements.Sum(m => m.QuantityChange)); // +14 received - 6 sold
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
            int userId,
            int activeSupplierId,
            int lowStockMedicineId,
            int partialStockMedicineId,
            int sufficientStockMedicineId)
        {
            _connection = connection;
            Db = db;
            UserId = userId;
            ActiveSupplierId = activeSupplierId;
            LowStockMedicineId = lowStockMedicineId;
            PartialStockMedicineId = partialStockMedicineId;
            SufficientStockMedicineId = sufficientStockMedicineId;
        }

        public PharmacyDbContext Db { get; }
        public int UserId { get; }
        public int ActiveSupplierId { get; }
        public int LowStockMedicineId { get; }
        public int PartialStockMedicineId { get; }
        public int SufficientStockMedicineId { get; }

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

            var role = new UserRole { RoleName = "Administrator" };
            var user = new User
            {
                Username = "admin",
                FullName = "Dawit Bekele",
                PasswordHash = "not-used",
                CreatedAt = DateTime.UtcNow,
                Role = role
            };
            var category = new MedicineCategory { CategoryName = "Antibiotics" };
            var activeSupplier = new Supplier
            {
                SupplierName = "EthioPharma Supply",
                PhoneNumber = "+251911000001",
                Email = "orders@ethiopharma.et",
                CreatedAt = DateTime.UtcNow
            };
            var lowMed = new Medicine
            {
                Category = category,
                MedicineName = "Amoxicillin",
                GenericName = "Amoxicillin",
                Strength = "500mg",
                DosageForm = "Capsule",
                Unit = "Box",
                SellingPrice = 120m,
                ReorderLevel = 20,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            var partialMed = new Medicine
            {
                Category = category,
                MedicineName = "Azithromycin",
                GenericName = "Azithromycin",
                Strength = "250mg",
                DosageForm = "Tablet",
                Unit = "Pack",
                SellingPrice = 180m,
                ReorderLevel = 15,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            var okMed = new Medicine
            {
                Category = category,
                MedicineName = "Paracetamol",
                GenericName = "Acetaminophen",
                Strength = "500mg",
                DosageForm = "Tablet",
                Unit = "Box",
                SellingPrice = 45m,
                ReorderLevel = 10,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            var inactiveMed = new Medicine
            {
                Category = category,
                MedicineName = "Inactive Med",
                GenericName = "Inactive",
                Strength = "10mg",
                DosageForm = "Tablet",
                Unit = "Box",
                SellingPrice = 20m,
                ReorderLevel = 10,
                IsActive = false,
                CreatedAt = DateTime.UtcNow
            };

            db.Users.Add(user);
            db.Suppliers.Add(activeSupplier);
            db.Medicines.AddRange(lowMed, partialMed, okMed, inactiveMed);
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
                user.UserId,
                activeSupplier.SupplierId,
                lowMed.MedicineId,
                partialMed.MedicineId,
                okMed.MedicineId);
        }

        public async Task SeedBatchAsync(int medicineId, string batchNumber, DateOnly expiryDate, int quantity, decimal costPrice)
        {
            var receipt = new StockReceipt
            {
                SupplierId = ActiveSupplierId,
                ReceivedBy = UserId,
                ReceiptNumber = $"SEED-{Guid.NewGuid():N}"[..20],
                ReceiptDate = DateTime.UtcNow
            };
            var detail = new StockReceiptDetail
            {
                StockReceipt = receipt,
                MedicineId = medicineId,
                QuantityReceived = quantity
            };
            detail.Batch = new MedicineBatch
            {
                StockReceiptDetail = detail,
                MedicineId = medicineId,
                BatchNumber = batchNumber,
                ExpiryDate = expiryDate,
                RemainingQuantity = quantity,
                CostPrice = costPrice,
                CreatedAt = DateTime.UtcNow
            };
            receipt.Details.Add(detail);
            Db.StockReceipts.Add(receipt);
            await Db.SaveChangesAsync();
        }

        public PurchaseOrderService PurchaseOrderService() =>
            new(
                Db,
                new TestCurrentUser(UserId, "Administrator"),
                new AuditService(Db),
                new TestSettings());

        public StockReceiptService StockReceiptService() =>
            new(
                Db,
                new TestCurrentUser(UserId, "Pharmacist"),
                new StockMovementService(Db),
                new AuditService(Db));

        public SalesService SalesService() =>
            new(
                Db,
                new TestCurrentUser(UserId, "Pharmacist"),
                new TestSettings(),
                new StockMovementService(Db),
                new AuditService(Db));

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }

    private sealed class TestCurrentUser : ICurrentUserService
    {
        public TestCurrentUser(int userId, string roleName)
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
                ReceiptHeader = "PharmaCare Retail Pharmacy",
                UpdatedAt = DateTime.UtcNow
            });

        public void InvalidateCache() { }
    }
}
