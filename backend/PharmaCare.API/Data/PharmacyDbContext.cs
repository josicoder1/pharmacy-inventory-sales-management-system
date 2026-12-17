using Microsoft.EntityFrameworkCore;
using PharmaCare.API.Entities;

namespace PharmaCare.API.Data;

/// <summary>
/// Entity Framework Core DbContext representing the 24-table PharmaCare logical schema (Deliverable 2 v2.0).
/// </summary>
public class PharmacyDbContext : DbContext
{
    public PharmacyDbContext(DbContextOptions<PharmacyDbContext> options) : base(options) { }

    // Security & Configuration
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<User> Users => Set<User>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    // Medicine Master Data
    public DbSet<MedicineCategory> MedicineCategories => Set<MedicineCategory>();
    public DbSet<Medicine> Medicines => Set<Medicine>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();

    // Purchasing & Receiving
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderDetail> PurchaseOrderDetails => Set<PurchaseOrderDetail>();
    public DbSet<StockReceipt> StockReceipts => Set<StockReceipt>();
    public DbSet<StockReceiptDetail> StockReceiptDetails => Set<StockReceiptDetail>();
    public DbSet<MedicineBatch> MedicineBatches => Set<MedicineBatch>();

    // Sales & Returns
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<SaleDetail> SaleDetails => Set<SaleDetail>();
    public DbSet<SaleBatchAllocation> SaleBatchAllocations => Set<SaleBatchAllocation>();
    public DbSet<SalePayment> SalePayments => Set<SalePayment>();
    public DbSet<SaleCancellation> SaleCancellations => Set<SaleCancellation>();
    public DbSet<CustomerReturn> CustomerReturns => Set<CustomerReturn>();
    public DbSet<CustomerReturnDetail> CustomerReturnDetails => Set<CustomerReturnDetail>();

    // Stock Control
    public DbSet<Stocktake> Stocktakes => Set<Stocktake>();
    public DbSet<StocktakeDetail> StocktakeDetails => Set<StocktakeDetail>();
    public DbSet<StockAdjustment> StockAdjustments => Set<StockAdjustment>();
    public DbSet<StockAdjustmentDetail> StockAdjustmentDetails => Set<StockAdjustmentDetail>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigureSecurityAndSettings(modelBuilder);
        ConfigureMasterData(modelBuilder);
        ConfigurePurchasingAndReceiving(modelBuilder);
        ConfigureSalesAndReturns(modelBuilder);
        ConfigureStockControl(modelBuilder);

        // Enforce BR-14: prevent cascade deletes across historical/master records.
        foreach (var fk in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
        {
            fk.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }

    private static void ConfigureSecurityAndSettings(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserRole>(e =>
        {
            e.ToTable("UserRoles", t =>
                t.HasCheckConstraint("CK_UserRoles_RoleName", "[RoleName] IN ('Administrator', 'Pharmacist', 'Cashier')"));
            e.HasKey(x => x.RoleId);
            e.Property(x => x.RoleName).HasMaxLength(50).IsRequired();
            e.Property(x => x.Description).HasMaxLength(200);
            e.HasIndex(x => x.RoleName).IsUnique();
        });

        modelBuilder.Entity<User>(e =>
        {
            e.ToTable("Users");
            e.HasKey(x => x.UserId);
            e.Property(x => x.Username).HasMaxLength(50).IsRequired();
            e.Property(x => x.FullName).HasMaxLength(120).IsRequired();
            e.Property(x => x.PasswordHash).HasMaxLength(255).IsRequired();
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.Property(x => x.CreatedAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSDATETIME()");
            e.HasIndex(x => x.Username).IsUnique();
            e.HasOne(x => x.Role).WithMany(r => r.Users).HasForeignKey(x => x.RoleId);
        });

        modelBuilder.Entity<SystemSetting>(e =>
        {
            e.ToTable("SystemSettings", t =>
            {
                t.HasCheckConstraint("CK_SystemSettings_SingleRow", "[SettingId] = 1");
                t.HasCheckConstraint("CK_SystemSettings_VATRate", "[VATRate] BETWEEN 0 AND 100");
                t.HasCheckConstraint("CK_SystemSettings_NearExpiryDays", "[NearExpiryDays] BETWEEN 1 AND 365");
                t.HasCheckConstraint("CK_SystemSettings_MaxCashierDiscount", "[MaxCashierDiscount] BETWEEN 0 AND 100");
            });
            e.HasKey(x => x.SettingId);
            e.Property(x => x.SettingId).HasColumnType("tinyint").ValueGeneratedNever();
            e.Property(x => x.VATRate).HasColumnType("decimal(5,2)").HasDefaultValue(15.00m);
            e.Property(x => x.NearExpiryDays).HasDefaultValue(90);
            e.Property(x => x.MaxCashierDiscount).HasColumnType("decimal(5,2)").HasDefaultValue(5.00m);
            e.Property(x => x.ReceiptHeader).HasMaxLength(250);
            e.Property(x => x.UpdatedAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSDATETIME()");
            e.HasOne(x => x.UpdatedByUser).WithMany().HasForeignKey(x => x.UpdatedBy);
        });

        modelBuilder.Entity<AuditLog>(e =>
        {
            e.ToTable("AuditLogs");
            e.HasKey(x => x.AuditLogId);
            e.Property(x => x.ActionType).HasMaxLength(50).IsRequired();
            e.Property(x => x.TableName).HasMaxLength(100).IsRequired();
            e.Property(x => x.RecordId).HasMaxLength(50);
            e.Property(x => x.ActionDate).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSDATETIME()");
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);

            // Section 6.4 recommended indexes
            e.HasIndex(x => x.ActionDate);
            e.HasIndex(x => new { x.UserId, x.ActionDate });
            e.HasIndex(x => x.ActionType);
        });
    }

    private static void ConfigureMasterData(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MedicineCategory>(e =>
        {
            e.ToTable("MedicineCategories");
            e.HasKey(x => x.CategoryId);
            e.Property(x => x.CategoryName).HasMaxLength(100).IsRequired();
            e.Property(x => x.Description).HasMaxLength(250);
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.HasIndex(x => x.CategoryName).IsUnique();
        });

        modelBuilder.Entity<Medicine>(e =>
        {
            e.ToTable("Medicines", t =>
            {
                t.HasCheckConstraint("CK_Medicines_GenericNotEmpty", "LEN(LTRIM(RTRIM([GenericName]))) > 0");
                t.HasCheckConstraint("CK_Medicines_SellingPrice", "[SellingPrice] > 0");
                t.HasCheckConstraint("CK_Medicines_ReorderLevel", "[ReorderLevel] >= 0");
            });
            e.HasKey(x => x.MedicineId);
            e.Property(x => x.MedicineName).HasMaxLength(150).IsRequired();
            e.Property(x => x.GenericName).HasMaxLength(150).IsRequired();
            e.Property(x => x.Strength).HasMaxLength(50).IsRequired();
            e.Property(x => x.DosageForm).HasMaxLength(50).IsRequired();
            e.Property(x => x.Unit).HasMaxLength(30).IsRequired();
            e.Property(x => x.SellingPrice).HasColumnType("decimal(10,2)");
            e.Property(x => x.ReorderLevel).HasDefaultValue(0);
            e.Property(x => x.IsPrescriptionOnly).HasDefaultValue(false);
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.Property(x => x.CreatedAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSDATETIME()");

            e.HasIndex(x => new { x.MedicineName, x.Strength, x.DosageForm })
                .IsUnique()
                .HasDatabaseName("UQ_Medicines_NameStrengthForm");

            // Section 6.4 recommended indexes
            e.HasIndex(x => x.MedicineName);
            e.HasIndex(x => x.GenericName);
            e.HasIndex(x => x.CategoryId);

            e.HasOne(x => x.Category).WithMany(c => c.Medicines).HasForeignKey(x => x.CategoryId);
        });

        modelBuilder.Entity<Supplier>(e =>
        {
            e.ToTable("Suppliers", t =>
                t.HasCheckConstraint("CK_Suppliers_PhoneNotEmpty", "LEN(LTRIM(RTRIM([PhoneNumber]))) > 0"));
            e.HasKey(x => x.SupplierId);
            e.Property(x => x.SupplierName).HasMaxLength(150).IsRequired();
            e.Property(x => x.PhoneNumber).HasMaxLength(30).IsRequired();
            e.Property(x => x.Email).HasMaxLength(120);
            e.Property(x => x.Address).HasMaxLength(250);
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.Property(x => x.CreatedAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSDATETIME()");
            e.HasIndex(x => x.SupplierName).IsUnique();
        });
    }

    private static void ConfigurePurchasingAndReceiving(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PurchaseOrder>(e =>
        {
            e.ToTable("PurchaseOrders", t =>
            {
                t.HasCheckConstraint("CK_PO_Status", "[Status] IN ('Draft', 'Approved', 'Partially received', 'Received', 'Cancelled')");
                t.HasCheckConstraint("CK_PO_Approved", "[Status] NOT IN ('Approved', 'Partially received', 'Received') OR ([ApprovedBy] IS NOT NULL AND [ApprovedDate] IS NOT NULL)");
                t.HasCheckConstraint("CK_PO_Cancelled", "[Status] <> 'Cancelled' OR (LEN(LTRIM(RTRIM([CancellationReason]))) > 0 AND [CancelledBy] IS NOT NULL AND [CancelledDate] IS NOT NULL)");
            });
            e.HasKey(x => x.PurchaseOrderId);
            e.Property(x => x.OrderNumber).HasMaxLength(40).IsRequired();
            e.Property(x => x.OrderDate).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSDATETIME()");
            e.Property(x => x.ApprovedDate).HasColumnType("datetime2(0)");
            e.Property(x => x.Status).HasMaxLength(30).IsRequired();
            e.Property(x => x.CancellationReason).HasMaxLength(250);
            e.Property(x => x.CancelledDate).HasColumnType("datetime2(0)");
            e.HasIndex(x => x.OrderNumber).IsUnique();

            // Section 6.4 recommended indexes
            e.HasIndex(x => new { x.SupplierId, x.OrderDate });
            e.HasIndex(x => x.Status);

            e.HasOne(x => x.Supplier).WithMany(s => s.PurchaseOrders).HasForeignKey(x => x.SupplierId);
            e.HasOne(x => x.CreatedByUser).WithMany().HasForeignKey(x => x.CreatedBy);
            e.HasOne(x => x.ApprovedByUser).WithMany().HasForeignKey(x => x.ApprovedBy);
            e.HasOne(x => x.CancelledByUser).WithMany().HasForeignKey(x => x.CancelledBy);
        });

        modelBuilder.Entity<PurchaseOrderDetail>(e =>
        {
            e.ToTable("PurchaseOrderDetails", t =>
            {
                t.HasCheckConstraint("CK_PODetail_Quantity", "[QuantityOrdered] >= 1");
                t.HasCheckConstraint("CK_PODetail_UnitCost", "[UnitCost] IS NULL OR [UnitCost] > 0");
            });
            e.HasKey(x => x.PurchaseOrderDetailId);
            e.Property(x => x.UnitCost).HasColumnType("decimal(10,2)");
            e.HasOne(x => x.PurchaseOrder).WithMany(po => po.Details).HasForeignKey(x => x.PurchaseOrderId);
            e.HasOne(x => x.Medicine).WithMany().HasForeignKey(x => x.MedicineId);
        });

        modelBuilder.Entity<StockReceipt>(e =>
        {
            e.ToTable("StockReceipts");
            e.HasKey(x => x.StockReceiptId);
            e.Property(x => x.ReceiptNumber).HasMaxLength(50).IsRequired();
            e.Property(x => x.SupplierInvoiceNumber).HasMaxLength(50);
            e.Property(x => x.ReceiptDate).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSDATETIME()");
            e.Property(x => x.Notes).HasMaxLength(250);
            e.HasIndex(x => x.ReceiptNumber).IsUnique();

            e.HasOne(x => x.Supplier).WithMany(s => s.StockReceipts).HasForeignKey(x => x.SupplierId);
            e.HasOne(x => x.PurchaseOrder).WithMany(po => po.StockReceipts).HasForeignKey(x => x.PurchaseOrderId);
            e.HasOne(x => x.ReceivedByUser).WithMany().HasForeignKey(x => x.ReceivedBy);
        });

        modelBuilder.Entity<StockReceiptDetail>(e =>
        {
            e.ToTable("StockReceiptDetails", t =>
                t.HasCheckConstraint("CK_ReceiptDetail_Quantity", "[QuantityReceived] >= 1"));
            e.HasKey(x => x.StockReceiptDetailId);
            e.HasAlternateKey(x => new { x.StockReceiptDetailId, x.MedicineId })
                .HasName("UQ_ReceiptDetail_Medicine");

            e.HasOne(x => x.StockReceipt).WithMany(sr => sr.Details).HasForeignKey(x => x.StockReceiptId);
            e.HasOne(x => x.PurchaseOrderDetail).WithMany(pod => pod.StockReceiptDetails).HasForeignKey(x => x.PurchaseOrderDetailId);
            e.HasOne(x => x.Medicine).WithMany().HasForeignKey(x => x.MedicineId);
        });

        modelBuilder.Entity<MedicineBatch>(e =>
        {
            e.ToTable("MedicineBatches", t =>
            {
                t.HasCheckConstraint("CK_Batch_RemainingQty", "[RemainingQuantity] >= 0");
                t.HasCheckConstraint("CK_Batch_CostPrice", "[CostPrice] > 0");
            });
            e.HasKey(x => x.BatchId);
            e.Property(x => x.BatchNumber).HasMaxLength(80).IsRequired();
            e.Property(x => x.ExpiryDate).HasColumnType("date");
            e.Property(x => x.RemainingQuantity).HasDefaultValue(0);
            e.Property(x => x.CostPrice).HasColumnType("decimal(10,2)");
            e.Property(x => x.CreatedAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSDATETIME()");

            e.HasIndex(x => x.StockReceiptDetailId).IsUnique();
            e.HasIndex(x => new { x.MedicineId, x.BatchNumber })
                .IsUnique()
                .HasDatabaseName("UQ_Batch_MedicineBatchNo");

            // Section 6.4 recommended index for FEFO, availability, low-stock, expiry alerts
            e.HasIndex(x => new { x.MedicineId, x.ExpiryDate })
                .IncludeProperties(x => x.RemainingQuantity);

            e.HasOne(x => x.Medicine).WithMany(m => m.Batches).HasForeignKey(x => x.MedicineId);
            e.HasOne(x => x.StockReceiptDetail)
                .WithOne(d => d.Batch)
                .HasForeignKey<MedicineBatch>(x => new { x.StockReceiptDetailId, x.MedicineId })
                .HasPrincipalKey<StockReceiptDetail>(d => new { d.StockReceiptDetailId, d.MedicineId })
                .HasConstraintName("FK_Batch_ReceiptLine");
        });
    }

    private static void ConfigureSalesAndReturns(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Sale>(e =>
        {
            e.ToTable("Sales", t =>
            {
                t.HasCheckConstraint("CK_Sales_Subtotal", "[Subtotal] >= 0");
                t.HasCheckConstraint("CK_Sales_DiscountPercent", "[DiscountPercent] BETWEEN 0 AND 100");
                t.HasCheckConstraint("CK_Sales_DiscountAmount", "[DiscountAmount] >= 0");
                t.HasCheckConstraint("CK_Sales_VATRate", "[VATRate] BETWEEN 0 AND 100");
                t.HasCheckConstraint("CK_Sales_VATAmount", "[VATAmount] >= 0");
                t.HasCheckConstraint("CK_Sales_GrandTotal", "[GrandTotal] >= 0");
                t.HasCheckConstraint("CK_Sales_Status", "[Status] IN ('Completed', 'Cancelled')");
                t.HasCheckConstraint("CK_Sales_DiscountApproval", "([DiscountApprovedBy] IS NULL AND [DiscountReason] IS NULL) OR ([DiscountApprovedBy] IS NOT NULL AND [DiscountReason] IS NOT NULL)");
                t.HasCheckConstraint("CK_Sales_Totals", "[DiscountAmount] <= [Subtotal] AND [GrandTotal] = [Subtotal] - [DiscountAmount] + [VATAmount]");
            });
            e.HasKey(x => x.SaleId);
            e.Property(x => x.ReceiptNumber).HasMaxLength(50).IsRequired();
            e.Property(x => x.SaleDate).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSDATETIME()");
            e.Property(x => x.Subtotal).HasColumnType("decimal(12,2)");
            e.Property(x => x.DiscountPercent).HasColumnType("decimal(5,2)").HasDefaultValue(0m);
            e.Property(x => x.DiscountAmount).HasColumnType("decimal(12,2)").HasDefaultValue(0m);
            e.Property(x => x.DiscountReason).HasMaxLength(250);
            e.Property(x => x.VATRate).HasColumnType("decimal(5,2)");
            e.Property(x => x.VATAmount).HasColumnType("decimal(12,2)");
            e.Property(x => x.GrandTotal).HasColumnType("decimal(12,2)");
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();

            e.HasIndex(x => x.ReceiptNumber).IsUnique();
            // Section 6.4 recommended indexes
            e.HasIndex(x => x.SaleDate);
            e.HasIndex(x => new { x.UserId, x.SaleDate });
            e.HasIndex(x => x.Status);

            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
            e.HasOne(x => x.DiscountApprovedByUser).WithMany().HasForeignKey(x => x.DiscountApprovedBy);
        });

        modelBuilder.Entity<SaleDetail>(e =>
        {
            e.ToTable("SaleDetails", t =>
            {
                t.HasCheckConstraint("CK_SaleDetails_Quantity", "[Quantity] >= 1");
                t.HasCheckConstraint("CK_SaleDetails_UnitPrice", "[UnitPrice] > 0");
                t.HasCheckConstraint("CK_SaleDetails_LineTotal", "[LineTotal] = [Quantity] * [UnitPrice]");
            });
            e.HasKey(x => x.SaleDetailId);
            e.Property(x => x.UnitPrice).HasColumnType("decimal(10,2)");
            e.Property(x => x.LineTotal).HasColumnType("decimal(12,2)");
            e.Property(x => x.PrescriptionReferenceNumber).HasMaxLength(80);

            // Section 6.4 recommended indexes
            e.HasIndex(x => x.SaleId);
            e.HasIndex(x => x.MedicineId);

            e.HasOne(x => x.Sale).WithMany(s => s.Details).HasForeignKey(x => x.SaleId);
            e.HasOne(x => x.Medicine).WithMany().HasForeignKey(x => x.MedicineId);
        });

        modelBuilder.Entity<SaleBatchAllocation>(e =>
        {
            e.ToTable("SaleBatchAllocations", t =>
                t.HasCheckConstraint("CK_SaleBatchAllocations_Qty", "[QuantityAllocated] >= 1"));
            e.HasKey(x => x.AllocationId);
            e.HasIndex(x => new { x.SaleDetailId, x.BatchId }).IsUnique();
            // Section 6.4 recommended index
            e.HasIndex(x => x.BatchId);

            e.HasOne(x => x.SaleDetail).WithMany(d => d.BatchAllocations).HasForeignKey(x => x.SaleDetailId);
            e.HasOne(x => x.Batch).WithMany(b => b.SaleBatchAllocations).HasForeignKey(x => x.BatchId);
        });

        modelBuilder.Entity<SalePayment>(e =>
        {
            e.ToTable("SalePayments", t =>
            {
                t.HasCheckConstraint("CK_SalePayments_Method", "[PaymentMethod] IN ('Cash', 'Mobile money', 'Bank transfer')");
                t.HasCheckConstraint("CK_SalePayments_AmountReceived", "[AmountReceived] >= 0");
                t.HasCheckConstraint("CK_SalePayments_ChangeAmount", "[ChangeAmount] >= 0");
            });
            e.HasKey(x => x.PaymentId);
            e.Property(x => x.PaymentMethod).HasMaxLength(30).IsRequired();
            e.Property(x => x.AmountReceived).HasColumnType("decimal(12,2)");
            e.Property(x => x.ChangeAmount).HasColumnType("decimal(12,2)").HasDefaultValue(0m);
            e.Property(x => x.PaymentReference).HasMaxLength(100);
            e.Property(x => x.PaymentDate).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSDATETIME()");
            e.HasIndex(x => x.SaleId).IsUnique();
            e.HasOne(x => x.Sale).WithOne(s => s.Payment).HasForeignKey<SalePayment>(x => x.SaleId);
        });

        modelBuilder.Entity<SaleCancellation>(e =>
        {
            e.ToTable("SaleCancellations", t =>
                t.HasCheckConstraint("CK_SaleCancellations_Reason", "LEN(LTRIM(RTRIM([CancellationReason]))) > 0"));
            e.HasKey(x => x.CancellationId);
            e.Property(x => x.CancellationReason).HasMaxLength(250).IsRequired();
            e.Property(x => x.CancellationDate).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSDATETIME()");
            e.HasIndex(x => x.SaleId).IsUnique();
            e.HasOne(x => x.Sale).WithOne(s => s.Cancellation).HasForeignKey<SaleCancellation>(x => x.SaleId);
            e.HasOne(x => x.CancelledByUser).WithMany().HasForeignKey(x => x.CancelledBy);
        });

        modelBuilder.Entity<CustomerReturn>(e =>
        {
            e.ToTable("CustomerReturns", t =>
            {
                t.HasCheckConstraint("CK_CustomerReturns_Reason", "LEN(LTRIM(RTRIM([ReturnReason]))) > 0");
                t.HasCheckConstraint("CK_CustomerReturns_TotalRefund", "[TotalRefund] >= 0");
            });
            e.HasKey(x => x.ReturnId);
            e.Property(x => x.ReturnNumber).HasMaxLength(50).IsRequired();
            e.Property(x => x.ReturnReason).HasMaxLength(250).IsRequired();
            e.Property(x => x.ReturnDate).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSDATETIME()");
            e.Property(x => x.TotalRefund).HasColumnType("decimal(12,2)").HasDefaultValue(0m);
            e.HasIndex(x => x.ReturnNumber).IsUnique();
            // Section 6.4 recommended index
            e.HasIndex(x => x.SaleId);

            e.HasOne(x => x.Sale).WithMany(s => s.Returns).HasForeignKey(x => x.SaleId);
            e.HasOne(x => x.ProcessedByUser).WithMany().HasForeignKey(x => x.ProcessedBy);
        });

        modelBuilder.Entity<CustomerReturnDetail>(e =>
        {
            e.ToTable("CustomerReturnDetails", t =>
            {
                t.HasCheckConstraint("CK_RetDet_Qty", "[QuantityReturned] >= 1");
                t.HasCheckConstraint("CK_RetDet_UnitPrice", "[UnitPrice] > 0");
                t.HasCheckConstraint("CK_RetDet_Refund", "[RefundAmount] = [QuantityReturned] * [UnitPrice]");
                t.HasCheckConstraint("CK_RetDet_Unopened", "[IsUnopenedConfirmed] = 1");
                t.HasCheckConstraint("CK_RetDet_RestockQty", "[RestockedQuantity] >= 0");
                t.HasCheckConstraint("CK_RetDet_WriteOffQty", "[WriteOffQuantity] >= 0");
                t.HasCheckConstraint("CK_RetDet_Split", "[RestockedQuantity] + [WriteOffQuantity] = [QuantityReturned]");
            });
            e.HasKey(x => x.ReturnDetailId);
            e.Property(x => x.UnitPrice).HasColumnType("decimal(10,2)");
            e.Property(x => x.RefundAmount).HasColumnType("decimal(12,2)");
            e.Property(x => x.RestockedQuantity).HasDefaultValue(0);
            e.Property(x => x.WriteOffQuantity).HasDefaultValue(0);

            e.HasOne(x => x.CustomerReturn).WithMany(r => r.Details).HasForeignKey(x => x.ReturnId);
            e.HasOne(x => x.SaleDetail).WithMany().HasForeignKey(x => x.SaleDetailId);
            e.HasOne(x => x.Batch).WithMany().HasForeignKey(x => x.BatchId);
        });
    }

    private static void ConfigureStockControl(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Stocktake>(e =>
        {
            e.ToTable("Stocktakes", t =>
            {
                t.HasCheckConstraint("CK_Stocktakes_Status", "[Status] IN ('Draft', 'Posted')");
                t.HasCheckConstraint("CK_Stocktake_Posted", "([Status] = 'Posted' AND [PostedAt] IS NOT NULL) OR ([Status] = 'Draft' AND [PostedAt] IS NULL)");
            });
            e.HasKey(x => x.StocktakeId);
            e.Property(x => x.StocktakeDate).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSDATETIME()");
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(250);
            e.Property(x => x.PostedAt).HasColumnType("datetime2(0)");
            e.HasOne(x => x.PerformedByUser).WithMany().HasForeignKey(x => x.PerformedBy);
        });

        modelBuilder.Entity<StocktakeDetail>(e =>
        {
            e.ToTable("StocktakeDetails", t =>
            {
                t.HasCheckConstraint("CK_StocktakeDetails_SystemQty", "[SystemQuantity] >= 0");
                t.HasCheckConstraint("CK_StocktakeDetails_CountedQty", "[CountedQuantity] IS NULL OR [CountedQuantity] >= 0");
            });
            e.HasKey(x => x.StocktakeDetailId);
            e.Property(x => x.Variance)
                .HasComputedColumnSql("[CountedQuantity] - [SystemQuantity]", stored: true);
            e.HasIndex(x => new { x.StocktakeId, x.BatchId }).IsUnique();
            e.HasOne(x => x.Stocktake).WithMany(s => s.Details).HasForeignKey(x => x.StocktakeId);
            e.HasOne(x => x.Batch).WithMany().HasForeignKey(x => x.BatchId);
        });

        modelBuilder.Entity<StockAdjustment>(e =>
        {
            e.ToTable("StockAdjustments", t =>
            {
                t.HasCheckConstraint("CK_StockAdjustments_Type", "[AdjustmentType] IN ('Damage', 'Expiry', 'Loss', 'Stocktake', 'Correction')");
                t.HasCheckConstraint("CK_StockAdjustments_Reason", "LEN(LTRIM(RTRIM([Reason]))) > 0");
                t.HasCheckConstraint("CK_Adj_Stocktake", "([AdjustmentType] = 'Stocktake' AND [StocktakeId] IS NOT NULL) OR ([AdjustmentType] <> 'Stocktake' AND [StocktakeId] IS NULL)");
            });
            e.HasKey(x => x.AdjustmentId);
            e.Property(x => x.AdjustmentDate).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSDATETIME()");
            e.Property(x => x.AdjustmentType).HasMaxLength(30).IsRequired();
            e.Property(x => x.Reason).HasMaxLength(250).IsRequired();
            e.HasIndex(x => x.StocktakeId)
                .IsUnique()
                .HasFilter("[StocktakeId] IS NOT NULL");

            e.HasOne(x => x.PerformedByUser).WithMany().HasForeignKey(x => x.PerformedBy);
            e.HasOne(x => x.Stocktake).WithOne(s => s.StockAdjustment).HasForeignKey<StockAdjustment>(x => x.StocktakeId);
        });

        modelBuilder.Entity<StockAdjustmentDetail>(e =>
        {
            e.ToTable("StockAdjustmentDetails", t =>
                t.HasCheckConstraint("CK_StockAdjDetails_QtyChange", "[QuantityChange] <> 0"));
            e.HasKey(x => x.AdjustmentDetailId);
            e.HasOne(x => x.StockAdjustment).WithMany(a => a.Details).HasForeignKey(x => x.AdjustmentId);
            e.HasOne(x => x.Batch).WithMany().HasForeignKey(x => x.BatchId);
        });

        modelBuilder.Entity<StockMovement>(e =>
        {
            e.ToTable("StockMovements", t =>
            {
                t.HasCheckConstraint("CK_StockMovements_Type", "[MovementType] IN ('Receipt', 'Sale', 'Cancellation', 'Return', 'Adjustment', 'WriteOff')");
                t.HasCheckConstraint("CK_StockMovements_QtyChange", "[QuantityChange] <> 0");
                t.HasCheckConstraint("CK_Mov_Source",
                    "([MovementType] = 'Receipt' AND [StockReceiptDetailId] IS NOT NULL AND [SaleBatchAllocationId] IS NULL AND [SaleCancellationId] IS NULL AND [CustomerReturnDetailId] IS NULL AND [StockAdjustmentDetailId] IS NULL AND [QuantityChange] > 0) OR " +
                    "([MovementType] = 'Sale' AND [StockReceiptDetailId] IS NULL AND [SaleBatchAllocationId] IS NOT NULL AND [SaleCancellationId] IS NULL AND [CustomerReturnDetailId] IS NULL AND [StockAdjustmentDetailId] IS NULL AND [QuantityChange] < 0) OR " +
                    "([MovementType] = 'Cancellation' AND [StockReceiptDetailId] IS NULL AND [SaleBatchAllocationId] IS NULL AND [SaleCancellationId] IS NOT NULL AND [CustomerReturnDetailId] IS NULL AND [StockAdjustmentDetailId] IS NULL AND [QuantityChange] > 0) OR " +
                    "([MovementType] = 'Return' AND [StockReceiptDetailId] IS NULL AND [SaleBatchAllocationId] IS NULL AND [SaleCancellationId] IS NULL AND [CustomerReturnDetailId] IS NOT NULL AND [StockAdjustmentDetailId] IS NULL AND [QuantityChange] > 0) OR " +
                    "([MovementType] = 'Adjustment' AND [StockReceiptDetailId] IS NULL AND [SaleBatchAllocationId] IS NULL AND [SaleCancellationId] IS NULL AND [CustomerReturnDetailId] IS NULL AND [StockAdjustmentDetailId] IS NOT NULL AND [QuantityChange] <> 0) OR " +
                    "([MovementType] = 'WriteOff' AND [StockReceiptDetailId] IS NULL AND [SaleBatchAllocationId] IS NULL AND [SaleCancellationId] IS NULL AND [CustomerReturnDetailId] IS NULL AND [StockAdjustmentDetailId] IS NOT NULL AND [QuantityChange] < 0)");
            });
            e.HasKey(x => x.MovementId);
            e.Property(x => x.MovementType).HasMaxLength(30).IsRequired();
            e.Property(x => x.MovementDate).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSDATETIME()");
            e.Property(x => x.Notes).HasMaxLength(250);

            // Section 6.4 recommended indexes
            e.HasIndex(x => new { x.BatchId, x.MovementDate });
            e.HasIndex(x => x.MovementDate);

            e.HasOne(x => x.Batch).WithMany(b => b.StockMovements).HasForeignKey(x => x.BatchId);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
            e.HasOne(x => x.StockReceiptDetail).WithMany().HasForeignKey(x => x.StockReceiptDetailId);
            e.HasOne(x => x.SaleBatchAllocation).WithMany().HasForeignKey(x => x.SaleBatchAllocationId);
            e.HasOne(x => x.SaleCancellation).WithMany().HasForeignKey(x => x.SaleCancellationId);
            e.HasOne(x => x.CustomerReturnDetail).WithMany().HasForeignKey(x => x.CustomerReturnDetailId);
            e.HasOne(x => x.StockAdjustmentDetail).WithMany().HasForeignKey(x => x.StockAdjustmentDetailId);
        });
    }
}
