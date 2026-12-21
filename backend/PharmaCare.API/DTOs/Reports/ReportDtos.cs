namespace PharmaCare.API.DTOs.Reports;

public record PaymentMethodTotal(string PaymentMethod, decimal Amount);

public record MedicineSalesLine(int MedicineId, string MedicineName, int QuantitySold, decimal Revenue);

public record DailyRevenuePoint(DateOnly Date, int InvoiceCount, decimal NetSales);

public record DailySalesReportResponse(
    DateOnly Date, int InvoiceCount, decimal GrossSales, decimal Refunds, decimal NetSales,
    List<PaymentMethodTotal> Payments, List<MedicineSalesLine> Medicines, string? Message);

public record MonthlySalesReportResponse(
    int Year, int Month, int InvoiceCount, decimal GrossSales, decimal Refunds, decimal NetSales,
    List<DailyRevenuePoint> Days, List<MedicineSalesLine> TopMedicines, string? Message);

public record StockValueLine(
    int MedicineId, string MedicineName, int TotalQuantity, int AvailableQuantity, decimal Value);

public record StockValueReportResponse(DateTime GeneratedAt, decimal TotalValue, List<StockValueLine> Lines);

public record PurchaseReportLine(
    int PurchaseOrderId, string Supplier, DateTime OrderDate, string Status, decimal TotalAmount);

public record PurchaseReportResponse(
    DateOnly FromDate, DateOnly ToDate, int OrderCount, decimal TotalAmount,
    List<PurchaseReportLine> Lines, string? Message);

public record AlertPreviewItem(string Type, string Message);

public record RecentSaleItem(int SaleId, DateTime SaleDate, decimal TotalAmount, string Status);

public record DashboardSummaryResponse(
    decimal TodaySales, int TodayInvoiceCount, int LowStockCount, int ExpiredBatchesCount,
    int NearExpiryBatchesCount, int TodayReceiptsCount,
    List<DailyRevenuePoint> Last7Days, List<AlertPreviewItem> AlertPreview,
    List<RecentSaleItem> RecentSales);

public record ShiftSummaryResponse(
    DateOnly Date, int InvoiceCount, decimal TotalSales, decimal Refunds, decimal NetSales,
    List<PaymentMethodTotal> Payments);
