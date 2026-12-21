using System.Globalization;
using ClosedXML.Excel;
using PharmaCare.API.DTOs.Reports;
using PharmaCare.API.DTOs.StockControl;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace PharmaCare.API.Services;

public record ExportTable(string Title, string[] Headers, List<string[]> Rows, List<string>? Summary = null);

public record ExportFile(byte[] Content, string ContentType, string FileName);

public static class ExportHelper
{
    static ExportHelper() { QuestPDF.Settings.License = LicenseType.Community; }

    public static ExportFile Create(ExportTable table, string format, string baseName)
    {
        var stamp = AppClock.Now.ToString("yyyyMMdd-HHmm");
        return format == "pdf"
            ? new ExportFile(ToPdf(table), "application/pdf", $"{baseName}-{stamp}.pdf")
            : new ExportFile(ToXlsx(table), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"{baseName}-{stamp}.xlsx");
    }

    public static byte[] ToPdf(ExportTable t)
    {
        return Document.Create(doc =>
        {
            doc.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(30);
                page.DefaultTextStyle(x => x.FontSize(10));

                page.Header().Column(col =>
                {
                    col.Item().Text(t.Title).SemiBold().FontSize(16);
                    col.Item().Text($"Generated {AppClock.Now:yyyy-MM-dd HH:mm}").FontSize(9);
                });

                page.Content().PaddingVertical(10).Column(col =>
                {
                    foreach (var line in t.Summary ?? new List<string>())
                        col.Item().Text(line);

                    if (t.Rows.Count > 0)
                    {
                        col.Item().PaddingTop(8).Table(table =>
                        {
                            table.ColumnsDefinition(c => { foreach (var _ in t.Headers) c.RelativeColumn(); });
                            table.Header(h =>
                            {
                                foreach (var head in t.Headers)
                                    h.Cell().Background(Colors.Grey.Lighten2).Padding(4).Text(head).SemiBold();
                            });
                            foreach (var row in t.Rows)
                                foreach (var cell in row)
                                    table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten1)
                                        .Padding(4).Text(cell ?? "");
                        });
                    }
                });

                page.Footer().AlignCenter().Text(x =>
                {
                    x.Span("Page "); x.CurrentPageNumber(); x.Span(" / "); x.TotalPages();
                });
            });
        }).GeneratePdf();
    }

    public static byte[] ToXlsx(ExportTable t)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Report");
        var r = 1;
        ws.Cell(r, 1).Value = t.Title;
        ws.Cell(r, 1).Style.Font.Bold = true;
        r++;
        foreach (var s in t.Summary ?? new List<string>())
        {
            ws.Cell(r, 1).Value = s;
            r++;
        }
        r++;
        for (var i = 0; i < t.Headers.Length; i++)
        {
            var c = ws.Cell(r, i + 1);
            c.Value = t.Headers[i];
            c.Style.Font.Bold = true;
            c.Style.Fill.BackgroundColor = XLColor.LightGray;
        }
        r++;
        foreach (var row in t.Rows)
        {
            for (var i = 0; i < row.Length; i++) ws.Cell(r, i + 1).Value = row[i] ?? "";
            r++;
        }
        for (var i = 2; i <= t.Headers.Length; i++) ws.Column(i).AdjustToContents();
        ws.Column(1).Width = 32;
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }
}

public static class ExportMappers
{
    private static string M(decimal v) => v.ToString("N2", CultureInfo.InvariantCulture);

    public static ExportTable LowStock(LowStockAlertResponse r) => new(
        "Low Stock - Reorder List",
        new[] { "Medicine", "Available", "Reorder level", "Suggested order qty" },
        r.Items.Select(i => new[] { i.MedicineName, i.AvailableQuantity.ToString(), i.ReorderLevel.ToString(), i.SuggestedOrderQuantity.ToString() }).ToList(),
        new List<string> { $"Items: {r.Count}" });

    public static ExportTable Expiry(ExpiryAlertResponse r) => new(
        "Expiry Alerts",
        new[] { "Medicine", "Batch", "Expiry date", "Qty", "Days left", "Status" },
        r.Items.Select(i => new[] { i.MedicineName, i.BatchNumber, i.ExpiryDate.ToString("yyyy-MM-dd"), i.RemainingQuantity.ToString(), i.DaysToExpiry.ToString(), i.Status }).ToList(),
        new List<string> { $"Expired: {r.ExpiredCount}", $"Near expiry (within {r.NearExpiryDays} days): {r.NearExpiryCount}" });

    public static ExportTable DailySales(DailySalesReportResponse r)
    {
        var summary = new List<string>
        {
            $"Date: {r.Date:yyyy-MM-dd}", $"Invoices: {r.InvoiceCount}",
            $"Gross sales: {M(r.GrossSales)}", $"Refunds: {M(r.Refunds)}", $"Net sales: {M(r.NetSales)}"
        };
        if (r.Message != null) summary.Add(r.Message);
        summary.AddRange(r.Payments.Select(p => $"Payment - {p.PaymentMethod}: {M(p.Amount)}"));
        return new ExportTable("Daily Sales Report",
            new[] { "Medicine", "Qty sold", "Revenue" },
            r.Medicines.Select(m => new[] { m.MedicineName, m.QuantitySold.ToString(), M(m.Revenue) }).ToList(),
            summary);
    }

    public static ExportTable MonthlySales(MonthlySalesReportResponse r)
    {
        var summary = new List<string>
        {
            $"Period: {r.Year}-{r.Month:00}", $"Invoices: {r.InvoiceCount}",
            $"Gross sales: {M(r.GrossSales)}", $"Refunds: {M(r.Refunds)}", $"Net sales: {M(r.NetSales)}"
        };
        if (r.Message != null) summary.Add(r.Message);
        return new ExportTable("Monthly Sales Report",
            new[] { "Date", "Invoices", "Net sales" },
            r.Days.Select(d => new[] { d.Date.ToString("yyyy-MM-dd"), d.InvoiceCount.ToString(), M(d.NetSales) }).ToList(),
            summary);
    }

    public static ExportTable StockValue(StockValueReportResponse r) => new(
        "Stock Value Report",
        new[] { "Medicine", "Total qty", "Available qty", "Value" },
        r.Lines.Select(l => new[] { l.MedicineName, l.TotalQuantity.ToString(), l.AvailableQuantity.ToString(), M(l.Value) }).ToList(),
        new List<string> { $"Total stock value: {M(r.TotalValue)}" });

    public static ExportTable Purchases(PurchaseReportResponse r)
    {
        var summary = new List<string>
        {
            $"Period: {r.FromDate:yyyy-MM-dd} to {r.ToDate:yyyy-MM-dd}",
            $"Orders: {r.OrderCount}", $"Total: {M(r.TotalAmount)}"
        };
        if (r.Message != null) summary.Add(r.Message);
        return new ExportTable("Purchases Report",
            new[] { "PO #", "Supplier", "Date", "Status", "Total" },
            r.Lines.Select(l => new[] { l.PurchaseOrderId.ToString(), l.Supplier, l.OrderDate.ToString("yyyy-MM-dd"), l.Status, M(l.TotalAmount) }).ToList(),
            summary);
    }
}
