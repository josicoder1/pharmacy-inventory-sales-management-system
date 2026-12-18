using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmaCare.API.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MedicineCategories",
                columns: table => new
                {
                    CategoryId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CategoryName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicineCategories", x => x.CategoryId);
                });

            migrationBuilder.CreateTable(
                name: "Suppliers",
                columns: table => new
                {
                    SupplierId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SupplierName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    PhoneNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Suppliers", x => x.SupplierId);
                    table.CheckConstraint("CK_Suppliers_PhoneNotEmpty", "LEN(LTRIM(RTRIM([PhoneNumber]))) > 0");
                });

            migrationBuilder.CreateTable(
                name: "UserRoles",
                columns: table => new
                {
                    RoleId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserRoles", x => x.RoleId);
                    table.CheckConstraint("CK_UserRoles_RoleName", "[RoleName] IN ('Administrator', 'Pharmacist', 'Cashier')");
                });

            migrationBuilder.CreateTable(
                name: "Medicines",
                columns: table => new
                {
                    MedicineId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    MedicineName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    GenericName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Strength = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    DosageForm = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SellingPrice = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    ReorderLevel = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    IsPrescriptionOnly = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Medicines", x => x.MedicineId);
                    table.CheckConstraint("CK_Medicines_GenericNotEmpty", "LEN(LTRIM(RTRIM([GenericName]))) > 0");
                    table.CheckConstraint("CK_Medicines_ReorderLevel", "[ReorderLevel] >= 0");
                    table.CheckConstraint("CK_Medicines_SellingPrice", "[SellingPrice] > 0");
                    table.ForeignKey(
                        name: "FK_Medicines_MedicineCategories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "MedicineCategories",
                        principalColumn: "CategoryId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<int>(type: "int", nullable: false),
                    Username = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_Users_UserRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "UserRoles",
                        principalColumn: "RoleId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    AuditLogId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: true),
                    ActionType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TableName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RecordId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    OldValue = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NewValue = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ActionDate = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.AuditLogId);
                    table.ForeignKey(
                        name: "FK_AuditLogs_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PurchaseOrders",
                columns: table => new
                {
                    PurchaseOrderId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SupplierId = table.Column<int>(type: "int", nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: false),
                    ApprovedBy = table.Column<int>(type: "int", nullable: true),
                    OrderNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    OrderDate = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    ApprovedDate = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CancellationReason = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    CancelledBy = table.Column<int>(type: "int", nullable: true),
                    CancelledDate = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchaseOrders", x => x.PurchaseOrderId);
                    table.CheckConstraint("CK_PO_Approved", "[Status] NOT IN ('Approved', 'Partially received', 'Received') OR ([ApprovedBy] IS NOT NULL AND [ApprovedDate] IS NOT NULL)");
                    table.CheckConstraint("CK_PO_Cancelled", "[Status] <> 'Cancelled' OR (LEN(LTRIM(RTRIM([CancellationReason]))) > 0 AND [CancelledBy] IS NOT NULL AND [CancelledDate] IS NOT NULL)");
                    table.CheckConstraint("CK_PO_Status", "[Status] IN ('Draft', 'Approved', 'Partially received', 'Received', 'Cancelled')");
                    table.ForeignKey(
                        name: "FK_PurchaseOrders_Suppliers_SupplierId",
                        column: x => x.SupplierId,
                        principalTable: "Suppliers",
                        principalColumn: "SupplierId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PurchaseOrders_Users_ApprovedBy",
                        column: x => x.ApprovedBy,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PurchaseOrders_Users_CancelledBy",
                        column: x => x.CancelledBy,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PurchaseOrders_Users_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Sales",
                columns: table => new
                {
                    SaleId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    ReceiptNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SaleDate = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    Subtotal = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    DiscountPercent = table.Column<decimal>(type: "decimal(5,2)", nullable: false, defaultValue: 0m),
                    DiscountAmount = table.Column<decimal>(type: "decimal(12,2)", nullable: false, defaultValue: 0m),
                    DiscountApprovedBy = table.Column<int>(type: "int", nullable: true),
                    DiscountReason = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    VATRate = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    VATAmount = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    GrandTotal = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sales", x => x.SaleId);
                    table.CheckConstraint("CK_Sales_DiscountAmount", "[DiscountAmount] >= 0");
                    table.CheckConstraint("CK_Sales_DiscountApproval", "([DiscountApprovedBy] IS NULL AND [DiscountReason] IS NULL) OR ([DiscountApprovedBy] IS NOT NULL AND [DiscountReason] IS NOT NULL)");
                    table.CheckConstraint("CK_Sales_DiscountPercent", "[DiscountPercent] BETWEEN 0 AND 100");
                    table.CheckConstraint("CK_Sales_GrandTotal", "[GrandTotal] >= 0");
                    table.CheckConstraint("CK_Sales_Status", "[Status] IN ('Completed', 'Cancelled')");
                    table.CheckConstraint("CK_Sales_Subtotal", "[Subtotal] >= 0");
                    table.CheckConstraint("CK_Sales_Totals", "[DiscountAmount] <= [Subtotal] AND [GrandTotal] = [Subtotal] - [DiscountAmount] + [VATAmount]");
                    table.CheckConstraint("CK_Sales_VATAmount", "[VATAmount] >= 0");
                    table.CheckConstraint("CK_Sales_VATRate", "[VATRate] BETWEEN 0 AND 100");
                    table.ForeignKey(
                        name: "FK_Sales_Users_DiscountApprovedBy",
                        column: x => x.DiscountApprovedBy,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Sales_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Stocktakes",
                columns: table => new
                {
                    StocktakeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PerformedBy = table.Column<int>(type: "int", nullable: false),
                    StocktakeDate = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    PostedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Stocktakes", x => x.StocktakeId);
                    table.CheckConstraint("CK_Stocktake_Posted", "([Status] = 'Posted' AND [PostedAt] IS NOT NULL) OR ([Status] = 'Draft' AND [PostedAt] IS NULL)");
                    table.CheckConstraint("CK_Stocktakes_Status", "[Status] IN ('Draft', 'Posted')");
                    table.ForeignKey(
                        name: "FK_Stocktakes_Users_PerformedBy",
                        column: x => x.PerformedBy,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SystemSettings",
                columns: table => new
                {
                    SettingId = table.Column<byte>(type: "tinyint", nullable: false),
                    VATRate = table.Column<decimal>(type: "decimal(5,2)", nullable: false, defaultValue: 15.00m),
                    NearExpiryDays = table.Column<int>(type: "int", nullable: false, defaultValue: 90),
                    MaxCashierDiscount = table.Column<decimal>(type: "decimal(5,2)", nullable: false, defaultValue: 5.00m),
                    ReceiptHeader = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SystemSettings", x => x.SettingId);
                    table.CheckConstraint("CK_SystemSettings_MaxCashierDiscount", "[MaxCashierDiscount] BETWEEN 0 AND 100");
                    table.CheckConstraint("CK_SystemSettings_NearExpiryDays", "[NearExpiryDays] BETWEEN 1 AND 365");
                    table.CheckConstraint("CK_SystemSettings_SingleRow", "[SettingId] = 1");
                    table.CheckConstraint("CK_SystemSettings_VATRate", "[VATRate] BETWEEN 0 AND 100");
                    table.ForeignKey(
                        name: "FK_SystemSettings_Users_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PurchaseOrderDetails",
                columns: table => new
                {
                    PurchaseOrderDetailId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PurchaseOrderId = table.Column<int>(type: "int", nullable: false),
                    MedicineId = table.Column<int>(type: "int", nullable: false),
                    QuantityOrdered = table.Column<int>(type: "int", nullable: false),
                    UnitCost = table.Column<decimal>(type: "decimal(10,2)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchaseOrderDetails", x => x.PurchaseOrderDetailId);
                    table.CheckConstraint("CK_PODetail_Quantity", "[QuantityOrdered] >= 1");
                    table.CheckConstraint("CK_PODetail_UnitCost", "[UnitCost] IS NULL OR [UnitCost] > 0");
                    table.ForeignKey(
                        name: "FK_PurchaseOrderDetails_Medicines_MedicineId",
                        column: x => x.MedicineId,
                        principalTable: "Medicines",
                        principalColumn: "MedicineId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PurchaseOrderDetails_PurchaseOrders_PurchaseOrderId",
                        column: x => x.PurchaseOrderId,
                        principalTable: "PurchaseOrders",
                        principalColumn: "PurchaseOrderId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockReceipts",
                columns: table => new
                {
                    StockReceiptId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SupplierId = table.Column<int>(type: "int", nullable: false),
                    PurchaseOrderId = table.Column<int>(type: "int", nullable: true),
                    ReceivedBy = table.Column<int>(type: "int", nullable: false),
                    ReceiptNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SupplierInvoiceNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ReceiptDate = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    Notes = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockReceipts", x => x.StockReceiptId);
                    table.ForeignKey(
                        name: "FK_StockReceipts_PurchaseOrders_PurchaseOrderId",
                        column: x => x.PurchaseOrderId,
                        principalTable: "PurchaseOrders",
                        principalColumn: "PurchaseOrderId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockReceipts_Suppliers_SupplierId",
                        column: x => x.SupplierId,
                        principalTable: "Suppliers",
                        principalColumn: "SupplierId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockReceipts_Users_ReceivedBy",
                        column: x => x.ReceivedBy,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CustomerReturns",
                columns: table => new
                {
                    ReturnId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SaleId = table.Column<int>(type: "int", nullable: false),
                    ProcessedBy = table.Column<int>(type: "int", nullable: false),
                    ReturnNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ReturnReason = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    ReturnDate = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    TotalRefund = table.Column<decimal>(type: "decimal(12,2)", nullable: false, defaultValue: 0m)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerReturns", x => x.ReturnId);
                    table.CheckConstraint("CK_CustomerReturns_Reason", "LEN(LTRIM(RTRIM([ReturnReason]))) > 0");
                    table.CheckConstraint("CK_CustomerReturns_TotalRefund", "[TotalRefund] >= 0");
                    table.ForeignKey(
                        name: "FK_CustomerReturns_Sales_SaleId",
                        column: x => x.SaleId,
                        principalTable: "Sales",
                        principalColumn: "SaleId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CustomerReturns_Users_ProcessedBy",
                        column: x => x.ProcessedBy,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SaleCancellations",
                columns: table => new
                {
                    CancellationId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SaleId = table.Column<int>(type: "int", nullable: false),
                    CancelledBy = table.Column<int>(type: "int", nullable: false),
                    CancellationReason = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    CancellationDate = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SaleCancellations", x => x.CancellationId);
                    table.CheckConstraint("CK_SaleCancellations_Reason", "LEN(LTRIM(RTRIM([CancellationReason]))) > 0");
                    table.ForeignKey(
                        name: "FK_SaleCancellations_Sales_SaleId",
                        column: x => x.SaleId,
                        principalTable: "Sales",
                        principalColumn: "SaleId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SaleCancellations_Users_CancelledBy",
                        column: x => x.CancelledBy,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SaleDetails",
                columns: table => new
                {
                    SaleDetailId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SaleId = table.Column<int>(type: "int", nullable: false),
                    MedicineId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    LineTotal = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    PrescriptionReferenceNumber = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SaleDetails", x => x.SaleDetailId);
                    table.CheckConstraint("CK_SaleDetails_LineTotal", "[LineTotal] = [Quantity] * [UnitPrice]");
                    table.CheckConstraint("CK_SaleDetails_Quantity", "[Quantity] >= 1");
                    table.CheckConstraint("CK_SaleDetails_UnitPrice", "[UnitPrice] > 0");
                    table.ForeignKey(
                        name: "FK_SaleDetails_Medicines_MedicineId",
                        column: x => x.MedicineId,
                        principalTable: "Medicines",
                        principalColumn: "MedicineId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SaleDetails_Sales_SaleId",
                        column: x => x.SaleId,
                        principalTable: "Sales",
                        principalColumn: "SaleId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SalePayments",
                columns: table => new
                {
                    PaymentId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SaleId = table.Column<int>(type: "int", nullable: false),
                    PaymentMethod = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    AmountReceived = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    ChangeAmount = table.Column<decimal>(type: "decimal(12,2)", nullable: false, defaultValue: 0m),
                    PaymentReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PaymentDate = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalePayments", x => x.PaymentId);
                    table.CheckConstraint("CK_SalePayments_AmountReceived", "[AmountReceived] >= 0");
                    table.CheckConstraint("CK_SalePayments_ChangeAmount", "[ChangeAmount] >= 0");
                    table.CheckConstraint("CK_SalePayments_Method", "[PaymentMethod] IN ('Cash', 'Mobile money', 'Bank transfer')");
                    table.ForeignKey(
                        name: "FK_SalePayments_Sales_SaleId",
                        column: x => x.SaleId,
                        principalTable: "Sales",
                        principalColumn: "SaleId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockAdjustments",
                columns: table => new
                {
                    AdjustmentId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PerformedBy = table.Column<int>(type: "int", nullable: false),
                    StocktakeId = table.Column<int>(type: "int", nullable: true),
                    AdjustmentDate = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    AdjustmentType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockAdjustments", x => x.AdjustmentId);
                    table.CheckConstraint("CK_Adj_Stocktake", "([AdjustmentType] = 'Stocktake' AND [StocktakeId] IS NOT NULL) OR ([AdjustmentType] <> 'Stocktake' AND [StocktakeId] IS NULL)");
                    table.CheckConstraint("CK_StockAdjustments_Reason", "LEN(LTRIM(RTRIM([Reason]))) > 0");
                    table.CheckConstraint("CK_StockAdjustments_Type", "[AdjustmentType] IN ('Damage', 'Expiry', 'Loss', 'Stocktake', 'Correction')");
                    table.ForeignKey(
                        name: "FK_StockAdjustments_Stocktakes_StocktakeId",
                        column: x => x.StocktakeId,
                        principalTable: "Stocktakes",
                        principalColumn: "StocktakeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockAdjustments_Users_PerformedBy",
                        column: x => x.PerformedBy,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockReceiptDetails",
                columns: table => new
                {
                    StockReceiptDetailId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StockReceiptId = table.Column<int>(type: "int", nullable: false),
                    PurchaseOrderDetailId = table.Column<int>(type: "int", nullable: true),
                    MedicineId = table.Column<int>(type: "int", nullable: false),
                    QuantityReceived = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockReceiptDetails", x => x.StockReceiptDetailId);
                    table.UniqueConstraint("UQ_ReceiptDetail_Medicine", x => new { x.StockReceiptDetailId, x.MedicineId });
                    table.CheckConstraint("CK_ReceiptDetail_Quantity", "[QuantityReceived] >= 1");
                    table.ForeignKey(
                        name: "FK_StockReceiptDetails_Medicines_MedicineId",
                        column: x => x.MedicineId,
                        principalTable: "Medicines",
                        principalColumn: "MedicineId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockReceiptDetails_PurchaseOrderDetails_PurchaseOrderDetailId",
                        column: x => x.PurchaseOrderDetailId,
                        principalTable: "PurchaseOrderDetails",
                        principalColumn: "PurchaseOrderDetailId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockReceiptDetails_StockReceipts_StockReceiptId",
                        column: x => x.StockReceiptId,
                        principalTable: "StockReceipts",
                        principalColumn: "StockReceiptId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MedicineBatches",
                columns: table => new
                {
                    BatchId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StockReceiptDetailId = table.Column<int>(type: "int", nullable: false),
                    MedicineId = table.Column<int>(type: "int", nullable: false),
                    BatchNumber = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    ExpiryDate = table.Column<DateOnly>(type: "date", nullable: false),
                    RemainingQuantity = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    CostPrice = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicineBatches", x => x.BatchId);
                    table.CheckConstraint("CK_Batch_CostPrice", "[CostPrice] > 0");
                    table.CheckConstraint("CK_Batch_RemainingQty", "[RemainingQuantity] >= 0");
                    table.ForeignKey(
                        name: "FK_Batch_ReceiptLine",
                        columns: x => new { x.StockReceiptDetailId, x.MedicineId },
                        principalTable: "StockReceiptDetails",
                        principalColumns: new[] { "StockReceiptDetailId", "MedicineId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MedicineBatches_Medicines_MedicineId",
                        column: x => x.MedicineId,
                        principalTable: "Medicines",
                        principalColumn: "MedicineId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CustomerReturnDetails",
                columns: table => new
                {
                    ReturnDetailId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReturnId = table.Column<int>(type: "int", nullable: false),
                    SaleDetailId = table.Column<int>(type: "int", nullable: false),
                    BatchId = table.Column<int>(type: "int", nullable: false),
                    QuantityReturned = table.Column<int>(type: "int", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    RefundAmount = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    IsUnopenedConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    RestockedQuantity = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    WriteOffQuantity = table.Column<int>(type: "int", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerReturnDetails", x => x.ReturnDetailId);
                    table.CheckConstraint("CK_RetDet_Qty", "[QuantityReturned] >= 1");
                    table.CheckConstraint("CK_RetDet_Refund", "[RefundAmount] = [QuantityReturned] * [UnitPrice]");
                    table.CheckConstraint("CK_RetDet_RestockQty", "[RestockedQuantity] >= 0");
                    table.CheckConstraint("CK_RetDet_Split", "[RestockedQuantity] + [WriteOffQuantity] = [QuantityReturned]");
                    table.CheckConstraint("CK_RetDet_UnitPrice", "[UnitPrice] > 0");
                    table.CheckConstraint("CK_RetDet_Unopened", "[IsUnopenedConfirmed] = 1");
                    table.CheckConstraint("CK_RetDet_WriteOffQty", "[WriteOffQuantity] >= 0");
                    table.ForeignKey(
                        name: "FK_CustomerReturnDetails_CustomerReturns_ReturnId",
                        column: x => x.ReturnId,
                        principalTable: "CustomerReturns",
                        principalColumn: "ReturnId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CustomerReturnDetails_MedicineBatches_BatchId",
                        column: x => x.BatchId,
                        principalTable: "MedicineBatches",
                        principalColumn: "BatchId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CustomerReturnDetails_SaleDetails_SaleDetailId",
                        column: x => x.SaleDetailId,
                        principalTable: "SaleDetails",
                        principalColumn: "SaleDetailId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SaleBatchAllocations",
                columns: table => new
                {
                    AllocationId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SaleDetailId = table.Column<int>(type: "int", nullable: false),
                    BatchId = table.Column<int>(type: "int", nullable: false),
                    QuantityAllocated = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SaleBatchAllocations", x => x.AllocationId);
                    table.CheckConstraint("CK_SaleBatchAllocations_Qty", "[QuantityAllocated] >= 1");
                    table.ForeignKey(
                        name: "FK_SaleBatchAllocations_MedicineBatches_BatchId",
                        column: x => x.BatchId,
                        principalTable: "MedicineBatches",
                        principalColumn: "BatchId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SaleBatchAllocations_SaleDetails_SaleDetailId",
                        column: x => x.SaleDetailId,
                        principalTable: "SaleDetails",
                        principalColumn: "SaleDetailId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockAdjustmentDetails",
                columns: table => new
                {
                    AdjustmentDetailId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AdjustmentId = table.Column<int>(type: "int", nullable: false),
                    BatchId = table.Column<int>(type: "int", nullable: false),
                    QuantityChange = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockAdjustmentDetails", x => x.AdjustmentDetailId);
                    table.CheckConstraint("CK_StockAdjDetails_QtyChange", "[QuantityChange] <> 0");
                    table.ForeignKey(
                        name: "FK_StockAdjustmentDetails_MedicineBatches_BatchId",
                        column: x => x.BatchId,
                        principalTable: "MedicineBatches",
                        principalColumn: "BatchId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockAdjustmentDetails_StockAdjustments_AdjustmentId",
                        column: x => x.AdjustmentId,
                        principalTable: "StockAdjustments",
                        principalColumn: "AdjustmentId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StocktakeDetails",
                columns: table => new
                {
                    StocktakeDetailId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StocktakeId = table.Column<int>(type: "int", nullable: false),
                    BatchId = table.Column<int>(type: "int", nullable: false),
                    SystemQuantity = table.Column<int>(type: "int", nullable: false),
                    CountedQuantity = table.Column<int>(type: "int", nullable: true),
                    Variance = table.Column<int>(type: "int", nullable: true, computedColumnSql: "[CountedQuantity] - [SystemQuantity]", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StocktakeDetails", x => x.StocktakeDetailId);
                    table.CheckConstraint("CK_StocktakeDetails_CountedQty", "[CountedQuantity] IS NULL OR [CountedQuantity] >= 0");
                    table.CheckConstraint("CK_StocktakeDetails_SystemQty", "[SystemQuantity] >= 0");
                    table.ForeignKey(
                        name: "FK_StocktakeDetails_MedicineBatches_BatchId",
                        column: x => x.BatchId,
                        principalTable: "MedicineBatches",
                        principalColumn: "BatchId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StocktakeDetails_Stocktakes_StocktakeId",
                        column: x => x.StocktakeId,
                        principalTable: "Stocktakes",
                        principalColumn: "StocktakeId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockMovements",
                columns: table => new
                {
                    MovementId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BatchId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    MovementType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    StockReceiptDetailId = table.Column<int>(type: "int", nullable: true),
                    SaleBatchAllocationId = table.Column<int>(type: "int", nullable: true),
                    SaleCancellationId = table.Column<int>(type: "int", nullable: true),
                    CustomerReturnDetailId = table.Column<int>(type: "int", nullable: true),
                    StockAdjustmentDetailId = table.Column<int>(type: "int", nullable: true),
                    QuantityChange = table.Column<int>(type: "int", nullable: false),
                    MovementDate = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    Notes = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockMovements", x => x.MovementId);
                    table.CheckConstraint("CK_Mov_Source", "([MovementType] = 'Receipt' AND [StockReceiptDetailId] IS NOT NULL AND [SaleBatchAllocationId] IS NULL AND [SaleCancellationId] IS NULL AND [CustomerReturnDetailId] IS NULL AND [StockAdjustmentDetailId] IS NULL AND [QuantityChange] > 0) OR ([MovementType] = 'Sale' AND [StockReceiptDetailId] IS NULL AND [SaleBatchAllocationId] IS NOT NULL AND [SaleCancellationId] IS NULL AND [CustomerReturnDetailId] IS NULL AND [StockAdjustmentDetailId] IS NULL AND [QuantityChange] < 0) OR ([MovementType] = 'Cancellation' AND [StockReceiptDetailId] IS NULL AND [SaleBatchAllocationId] IS NULL AND [SaleCancellationId] IS NOT NULL AND [CustomerReturnDetailId] IS NULL AND [StockAdjustmentDetailId] IS NULL AND [QuantityChange] > 0) OR ([MovementType] = 'Return' AND [StockReceiptDetailId] IS NULL AND [SaleBatchAllocationId] IS NULL AND [SaleCancellationId] IS NULL AND [CustomerReturnDetailId] IS NOT NULL AND [StockAdjustmentDetailId] IS NULL AND [QuantityChange] > 0) OR ([MovementType] = 'Adjustment' AND [StockReceiptDetailId] IS NULL AND [SaleBatchAllocationId] IS NULL AND [SaleCancellationId] IS NULL AND [CustomerReturnDetailId] IS NULL AND [StockAdjustmentDetailId] IS NOT NULL AND [QuantityChange] <> 0) OR ([MovementType] = 'WriteOff' AND [StockReceiptDetailId] IS NULL AND [SaleBatchAllocationId] IS NULL AND [SaleCancellationId] IS NULL AND [CustomerReturnDetailId] IS NULL AND [StockAdjustmentDetailId] IS NOT NULL AND [QuantityChange] < 0)");
                    table.CheckConstraint("CK_StockMovements_QtyChange", "[QuantityChange] <> 0");
                    table.CheckConstraint("CK_StockMovements_Type", "[MovementType] IN ('Receipt', 'Sale', 'Cancellation', 'Return', 'Adjustment', 'WriteOff')");
                    table.ForeignKey(
                        name: "FK_StockMovements_CustomerReturnDetails_CustomerReturnDetailId",
                        column: x => x.CustomerReturnDetailId,
                        principalTable: "CustomerReturnDetails",
                        principalColumn: "ReturnDetailId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockMovements_MedicineBatches_BatchId",
                        column: x => x.BatchId,
                        principalTable: "MedicineBatches",
                        principalColumn: "BatchId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockMovements_SaleBatchAllocations_SaleBatchAllocationId",
                        column: x => x.SaleBatchAllocationId,
                        principalTable: "SaleBatchAllocations",
                        principalColumn: "AllocationId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockMovements_SaleCancellations_SaleCancellationId",
                        column: x => x.SaleCancellationId,
                        principalTable: "SaleCancellations",
                        principalColumn: "CancellationId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockMovements_StockAdjustmentDetails_StockAdjustmentDetailId",
                        column: x => x.StockAdjustmentDetailId,
                        principalTable: "StockAdjustmentDetails",
                        principalColumn: "AdjustmentDetailId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockMovements_StockReceiptDetails_StockReceiptDetailId",
                        column: x => x.StockReceiptDetailId,
                        principalTable: "StockReceiptDetails",
                        principalColumn: "StockReceiptDetailId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockMovements_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_ActionDate",
                table: "AuditLogs",
                column: "ActionDate");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_ActionType",
                table: "AuditLogs",
                column: "ActionType");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_UserId_ActionDate",
                table: "AuditLogs",
                columns: new[] { "UserId", "ActionDate" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerReturnDetails_BatchId",
                table: "CustomerReturnDetails",
                column: "BatchId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerReturnDetails_ReturnId",
                table: "CustomerReturnDetails",
                column: "ReturnId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerReturnDetails_SaleDetailId",
                table: "CustomerReturnDetails",
                column: "SaleDetailId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerReturns_ProcessedBy",
                table: "CustomerReturns",
                column: "ProcessedBy");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerReturns_ReturnNumber",
                table: "CustomerReturns",
                column: "ReturnNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CustomerReturns_SaleId",
                table: "CustomerReturns",
                column: "SaleId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicineBatches_MedicineId_ExpiryDate",
                table: "MedicineBatches",
                columns: new[] { "MedicineId", "ExpiryDate" })
                .Annotation("SqlServer:Include", new[] { "RemainingQuantity" });

            migrationBuilder.CreateIndex(
                name: "IX_MedicineBatches_StockReceiptDetailId",
                table: "MedicineBatches",
                column: "StockReceiptDetailId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MedicineBatches_StockReceiptDetailId_MedicineId",
                table: "MedicineBatches",
                columns: new[] { "StockReceiptDetailId", "MedicineId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_Batch_MedicineBatchNo",
                table: "MedicineBatches",
                columns: new[] { "MedicineId", "BatchNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MedicineCategories_CategoryName",
                table: "MedicineCategories",
                column: "CategoryName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Medicines_CategoryId",
                table: "Medicines",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Medicines_GenericName",
                table: "Medicines",
                column: "GenericName");

            migrationBuilder.CreateIndex(
                name: "IX_Medicines_MedicineName",
                table: "Medicines",
                column: "MedicineName");

            migrationBuilder.CreateIndex(
                name: "UQ_Medicines_NameStrengthForm",
                table: "Medicines",
                columns: new[] { "MedicineName", "Strength", "DosageForm" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseOrderDetails_MedicineId",
                table: "PurchaseOrderDetails",
                column: "MedicineId");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseOrderDetails_PurchaseOrderId",
                table: "PurchaseOrderDetails",
                column: "PurchaseOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseOrders_ApprovedBy",
                table: "PurchaseOrders",
                column: "ApprovedBy");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseOrders_CancelledBy",
                table: "PurchaseOrders",
                column: "CancelledBy");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseOrders_CreatedBy",
                table: "PurchaseOrders",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseOrders_OrderNumber",
                table: "PurchaseOrders",
                column: "OrderNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseOrders_Status",
                table: "PurchaseOrders",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseOrders_SupplierId_OrderDate",
                table: "PurchaseOrders",
                columns: new[] { "SupplierId", "OrderDate" });

            migrationBuilder.CreateIndex(
                name: "IX_SaleBatchAllocations_BatchId",
                table: "SaleBatchAllocations",
                column: "BatchId");

            migrationBuilder.CreateIndex(
                name: "IX_SaleBatchAllocations_SaleDetailId_BatchId",
                table: "SaleBatchAllocations",
                columns: new[] { "SaleDetailId", "BatchId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SaleCancellations_CancelledBy",
                table: "SaleCancellations",
                column: "CancelledBy");

            migrationBuilder.CreateIndex(
                name: "IX_SaleCancellations_SaleId",
                table: "SaleCancellations",
                column: "SaleId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SaleDetails_MedicineId",
                table: "SaleDetails",
                column: "MedicineId");

            migrationBuilder.CreateIndex(
                name: "IX_SaleDetails_SaleId",
                table: "SaleDetails",
                column: "SaleId");

            migrationBuilder.CreateIndex(
                name: "IX_SalePayments_SaleId",
                table: "SalePayments",
                column: "SaleId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sales_DiscountApprovedBy",
                table: "Sales",
                column: "DiscountApprovedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Sales_ReceiptNumber",
                table: "Sales",
                column: "ReceiptNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sales_SaleDate",
                table: "Sales",
                column: "SaleDate");

            migrationBuilder.CreateIndex(
                name: "IX_Sales_Status",
                table: "Sales",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Sales_UserId_SaleDate",
                table: "Sales",
                columns: new[] { "UserId", "SaleDate" });

            migrationBuilder.CreateIndex(
                name: "IX_StockAdjustmentDetails_AdjustmentId",
                table: "StockAdjustmentDetails",
                column: "AdjustmentId");

            migrationBuilder.CreateIndex(
                name: "IX_StockAdjustmentDetails_BatchId",
                table: "StockAdjustmentDetails",
                column: "BatchId");

            migrationBuilder.CreateIndex(
                name: "IX_StockAdjustments_PerformedBy",
                table: "StockAdjustments",
                column: "PerformedBy");

            migrationBuilder.CreateIndex(
                name: "IX_StockAdjustments_StocktakeId",
                table: "StockAdjustments",
                column: "StocktakeId",
                unique: true,
                filter: "[StocktakeId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StockMovements_BatchId_MovementDate",
                table: "StockMovements",
                columns: new[] { "BatchId", "MovementDate" });

            migrationBuilder.CreateIndex(
                name: "IX_StockMovements_CustomerReturnDetailId",
                table: "StockMovements",
                column: "CustomerReturnDetailId");

            migrationBuilder.CreateIndex(
                name: "IX_StockMovements_MovementDate",
                table: "StockMovements",
                column: "MovementDate");

            migrationBuilder.CreateIndex(
                name: "IX_StockMovements_SaleBatchAllocationId",
                table: "StockMovements",
                column: "SaleBatchAllocationId");

            migrationBuilder.CreateIndex(
                name: "IX_StockMovements_SaleCancellationId",
                table: "StockMovements",
                column: "SaleCancellationId");

            migrationBuilder.CreateIndex(
                name: "IX_StockMovements_StockAdjustmentDetailId",
                table: "StockMovements",
                column: "StockAdjustmentDetailId");

            migrationBuilder.CreateIndex(
                name: "IX_StockMovements_StockReceiptDetailId",
                table: "StockMovements",
                column: "StockReceiptDetailId");

            migrationBuilder.CreateIndex(
                name: "IX_StockMovements_UserId",
                table: "StockMovements",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_StockReceiptDetails_MedicineId",
                table: "StockReceiptDetails",
                column: "MedicineId");

            migrationBuilder.CreateIndex(
                name: "IX_StockReceiptDetails_PurchaseOrderDetailId",
                table: "StockReceiptDetails",
                column: "PurchaseOrderDetailId");

            migrationBuilder.CreateIndex(
                name: "IX_StockReceiptDetails_StockReceiptId",
                table: "StockReceiptDetails",
                column: "StockReceiptId");

            migrationBuilder.CreateIndex(
                name: "IX_StockReceipts_PurchaseOrderId",
                table: "StockReceipts",
                column: "PurchaseOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_StockReceipts_ReceiptNumber",
                table: "StockReceipts",
                column: "ReceiptNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockReceipts_ReceivedBy",
                table: "StockReceipts",
                column: "ReceivedBy");

            migrationBuilder.CreateIndex(
                name: "IX_StockReceipts_SupplierId",
                table: "StockReceipts",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "IX_StocktakeDetails_BatchId",
                table: "StocktakeDetails",
                column: "BatchId");

            migrationBuilder.CreateIndex(
                name: "IX_StocktakeDetails_StocktakeId_BatchId",
                table: "StocktakeDetails",
                columns: new[] { "StocktakeId", "BatchId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Stocktakes_PerformedBy",
                table: "Stocktakes",
                column: "PerformedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Suppliers_SupplierName",
                table: "Suppliers",
                column: "SupplierName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SystemSettings_UpdatedBy",
                table: "SystemSettings",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_UserRoles_RoleName",
                table: "UserRoles",
                column: "RoleName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_RoleId",
                table: "Users",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Username",
                table: "Users",
                column: "Username",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AuditLogs");

            migrationBuilder.DropTable(
                name: "SalePayments");

            migrationBuilder.DropTable(
                name: "StockMovements");

            migrationBuilder.DropTable(
                name: "StocktakeDetails");

            migrationBuilder.DropTable(
                name: "SystemSettings");

            migrationBuilder.DropTable(
                name: "CustomerReturnDetails");

            migrationBuilder.DropTable(
                name: "SaleBatchAllocations");

            migrationBuilder.DropTable(
                name: "SaleCancellations");

            migrationBuilder.DropTable(
                name: "StockAdjustmentDetails");

            migrationBuilder.DropTable(
                name: "CustomerReturns");

            migrationBuilder.DropTable(
                name: "SaleDetails");

            migrationBuilder.DropTable(
                name: "MedicineBatches");

            migrationBuilder.DropTable(
                name: "StockAdjustments");

            migrationBuilder.DropTable(
                name: "Sales");

            migrationBuilder.DropTable(
                name: "StockReceiptDetails");

            migrationBuilder.DropTable(
                name: "Stocktakes");

            migrationBuilder.DropTable(
                name: "PurchaseOrderDetails");

            migrationBuilder.DropTable(
                name: "StockReceipts");

            migrationBuilder.DropTable(
                name: "Medicines");

            migrationBuilder.DropTable(
                name: "PurchaseOrders");

            migrationBuilder.DropTable(
                name: "MedicineCategories");

            migrationBuilder.DropTable(
                name: "Suppliers");

            migrationBuilder.DropTable(
                name: "Users");

            migrationBuilder.DropTable(
                name: "UserRoles");
        }
    }
}
