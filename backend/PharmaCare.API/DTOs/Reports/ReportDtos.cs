namespace PharmaCare.API.DTOs.Reports;
public record PaymentMethodTotal(string PaymentMethod, decimal Amount);
public record MedicineSalesLine(int MedicineId, string MedicineName, int QuantitySold, decimal Revenue);
public record DailyRevenuePoint(DateOnly Date, int InvoiceCount, decimal NetSales);
public record DailySalesReportResponse(
    DateOnly Date, int InvoiceCount, decimal GrossSales, decimal Refunds, decimal NetSales,
    List<PaymentMethodTotal> Payments, List<MedicineSalesLine> Medicines, string? Message);
public record MonthlySalesReportResponse(
    int Year, int Month, int InvoiceCount, decimal GrossSales, decimal Refunds, decimal NetSales,
    List<MedicineSalesLine> Medicines, List<DailyRevenuePoint> Days, string? Message);
public record StockValueLine(
    int MedicineId, string MedicineName, int CategoryId, string CategoryName,
    int TotalQuantity, int AvailableQuantity, decimal Value);
public record StockValueReportResponse(
    DateTime GeneratedAt, int? CategoryId, decimal TotalValue, List<StockValueLine> Lines, string? Message);
public record PurchaseOrderReportLine(
    int PurchaseOrderId, DateTime OrderDate, string Status,
    int OrderedQuantity, decimal OrderedCost, int ReceivedQuantity, decimal ReceivedCost);
public record PurchaseSupplierGroup(
    int SupplierId, string Supplier, int OrderCount,
    int OrderedQuantity, decimal OrderedCost, int ReceivedQuantity, decimal ReceivedCost,
    List<PurchaseOrderReportLine> Orders);
public record PurchaseReportResponse(
    DateOnly FromDate, DateOnly ToDate, int OrderCount,
    int OrderedQuantity, decimal OrderedCost, int ReceivedQuantity, decimal ReceivedCost,
    List<PurchaseSupplierGroup> Suppliers, string? Message);
public record AlertPreviewItem(string Type, string Message);
public record RecentSaleItem(int SaleId, DateTime SaleDate, decimal TotalAmount, string Status);
public record DashboardSummaryResponse(
    decimal TodaySales, int TodayInvoiceCount, int LowStockCount, int ExpiredBatchesCount,
    int NearExpiryBatchesCount, int TodayReceiptsCount,
    int PendingApprovalPurchaseOrders, int AwaitingReceiptPurchaseOrders,
    List<DailyRevenuePoint> Last7Days, List<AlertPreviewItem> AlertPreview,
    List<RecentSaleItem> RecentSales);
public record ShiftSummaryResponse(
    DateOnly Date, int InvoiceCount, decimal TotalSales, decimal Refunds, decimal NetSales,
    List<PaymentMethodTotal> Payments);
