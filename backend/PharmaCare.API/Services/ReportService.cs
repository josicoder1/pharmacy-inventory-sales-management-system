using Microsoft.EntityFrameworkCore;
using PharmaCare.API.Data;
using PharmaCare.API.DTOs.Reports;
using PharmaCare.API.Entities;
using PharmaCare.API.Interfaces;
namespace PharmaCare.API.Services;
public class ReportService : IReportService
{
    private readonly PharmacyDbContext _db;
    private readonly IAlertService _alerts;
    private readonly ICurrentUserService _current;
    public ReportService(PharmacyDbContext db, IAlertService alerts, ICurrentUserService current)
    {
        _db = db; _alerts = alerts; _current = current;
    }
    private sealed record SaleRow(int SaleId, DateTime SaleDate, decimal TotalAmount);
    private sealed record RefundRow(int SaleId, DateTime ReturnDate, decimal Amount);
    private sealed class Agg
    {
        public List<SaleRow> Sales { get; init; } = new();
        public List<RefundRow> Refunds { get; init; } = new();
        public List<PaymentMethodTotal> Payments { get; init; } = new();
        public List<MedicineSalesLine> Medicines { get; init; } = new();
        public decimal Gross => Sales.Sum(s => s.TotalAmount);
        public decimal RefundTotal => Refunds.Sum(r => r.Amount);
    }
    // Non-cancelled sales only; refunds are subtracted on the return date (BR-12).
    private async Task<Agg> AggregateAsync(DateTime start, DateTime end, int? userId, CancellationToken ct)
    {
        var salesQ = _db.Set<Sale>().AsNoTracking()
            .Where(s => s.Status != "Cancelled" && s.SaleDate >= start && s.SaleDate < end);
        if (userId.HasValue)
        {
            var uid = userId.Value;
            salesQ = salesQ.Where(s => s.UserId == uid);
        }
        var sales = await salesQ.Select(s => new SaleRow(s.SaleId, s.SaleDate, s.GrandTotal)).ToListAsync(ct);
        var returnsQ = _db.Set<CustomerReturn>().AsNoTracking()
            .Where(r => r.ReturnDate >= start && r.ReturnDate < end);
        if (userId.HasValue)
        {
            var uid = userId.Value;
            returnsQ = returnsQ.Where(r => _db.Set<Sale>()
                .Any(s => s.SaleId == r.SaleId && s.UserId == uid && s.Status != "Cancelled"));
        }
        var refunds = await returnsQ.Select(r => new RefundRow(r.SaleId, r.ReturnDate, r.TotalRefund)).ToListAsync(ct);
        var saleIds = sales.Select(s => s.SaleId).ToList();
        var allIds = saleIds.Union(refunds.Select(r => r.SaleId)).ToList();
        // One payment per sale: the sale's total is attributed to its payment method.
        var methodBySale = new Dictionary<int, string>();
        if (allIds.Count > 0)
        {
            var pays = await _db.Set<SalePayment>().AsNoTracking()
                .Where(p => allIds.Contains(p.SaleId))
                .Select(p => new { p.SaleId, p.PaymentMethod }).ToListAsync(ct);
            foreach (var p in pays) methodBySale[p.SaleId] = p.PaymentMethod;
        }
        var byMethod = new Dictionary<string, decimal>();
        foreach (var s in sales)
        {
            var m = methodBySale.GetValueOrDefault(s.SaleId, "Unknown");
            byMethod[m] = byMethod.GetValueOrDefault(m) + s.TotalAmount;
        }
        foreach (var r in refunds)
        {
            var m = methodBySale.GetValueOrDefault(r.SaleId, "Unknown");
            byMethod[m] = byMethod.GetValueOrDefault(m) - r.Amount;
        }
        var medicines = new List<MedicineSalesLine>();
        if (saleIds.Count > 0)
        {
            var grouped = await _db.Set<SaleDetail>().AsNoTracking()
                .Where(d => saleIds.Contains(d.SaleId))
                .GroupBy(d => d.MedicineId)
                .Select(g => new { MedicineId = g.Key, Qty = g.Sum(d => d.Quantity), Rev = g.Sum(d => d.LineTotal) })
                .ToListAsync(ct);
            var ids = grouped.Select(g => g.MedicineId).ToList();
            var names = await _db.Set<Medicine>().AsNoTracking().Where(m => ids.Contains(m.MedicineId))
                .ToDictionaryAsync(m => m.MedicineId, m => m.MedicineName, ct);
            medicines = grouped
                .Select(g => new MedicineSalesLine(g.MedicineId, names.GetValueOrDefault(g.MedicineId, "Unknown"), g.Qty, g.Rev))
                .OrderByDescending(x => x.Revenue).ToList();
        }
        return new Agg
        {
            Sales = sales,
            Refunds = refunds,
            Payments = byMethod.Select(kv => new PaymentMethodTotal(kv.Key, kv.Value))
                .OrderByDescending(p => p.Amount).ToList(),
            Medicines = medicines
        };
    }
    private static List<DailyRevenuePoint> BuildDays(Agg a, DateTime start, DateTime end)
    {
        var days = new List<DailyRevenuePoint>();
        for (var day = start.Date; day < end; day = day.AddDays(1))
        {
            var s = a.Sales.Where(x => x.SaleDate.Date == day).ToList();
            var r = a.Refunds.Where(x => x.ReturnDate.Date == day).Sum(x => x.Amount);
            days.Add(new DailyRevenuePoint(DateOnly.FromDateTime(day), s.Count, s.Sum(x => x.TotalAmount) - r));
        }
        return days;
    }
    public async Task<DailySalesReportResponse> GetDailySalesAsync(DateOnly? date, CancellationToken ct = default)
    {
        var d = date ?? DateOnly.FromDateTime(AppClock.Now);
        var start = d.ToDateTime(TimeOnly.MinValue);
        var a = await AggregateAsync(start, start.AddDays(1), null, ct);
        var message = a.Sales.Count == 0 && a.Refunds.Count == 0 ? "No sales on this date" : null;
        return new DailySalesReportResponse(d, a.Sales.Count, a.Gross, a.RefundTotal,
            a.Gross - a.RefundTotal, a.Payments, a.Medicines, message);
    }
    public async Task<MonthlySalesReportResponse> GetMonthlySalesAsync(int year, int month, CancellationToken ct = default)
    {
        if (year < 2000 || year > 2100) throw new ArgumentException("Year must be between 2000 and 2100.");
        if (month < 1 || month > 12) throw new ArgumentException("Month must be between 1 and 12.");
        var start = new DateTime(year, month, 1);
        var end = start.AddMonths(1);
        var a = await AggregateAsync(start, end, null, ct);
        var message = a.Sales.Count == 0 && a.Refunds.Count == 0 ? "No sales in this month" : null;
        return new MonthlySalesReportResponse(year, month, a.Sales.Count, a.Gross, a.RefundTotal,
            a.Gross - a.RefundTotal, a.Medicines, BuildDays(a, start, end), message);
    }
    public async Task<StockValueReportResponse> GetStockValueAsync(int? categoryId, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(AppClock.Now);
        var medsQ = _db.Set<Medicine>().AsNoTracking();
        if (categoryId.HasValue)
        {
            var cid = categoryId.Value;
            medsQ = medsQ.Where(m => m.CategoryId == cid);
        }
        var meds = await medsQ.Select(m => new { m.MedicineId, m.MedicineName, m.CategoryId }).ToListAsync(ct);
        var ids = meds.Select(m => m.MedicineId).ToList();
        var grouped = await _db.Set<MedicineBatch>().AsNoTracking()
            .Where(b => ids.Contains(b.MedicineId))
            .GroupBy(b => b.MedicineId)
            .Select(g => new
            {
                MedicineId = g.Key,
                Total = g.Sum(b => b.RemainingQuantity),
                Avail = g.Sum(b => b.ExpiryDate > today ? b.RemainingQuantity : 0),
                Value = g.Sum(b => b.RemainingQuantity * b.CostPrice)
            }).ToListAsync(ct);
        var cats = await _db.Set<MedicineCategory>().AsNoTracking()
            .ToDictionaryAsync(c => c.CategoryId, c => c.CategoryName, ct);
        var medById = meds.ToDictionary(m => m.MedicineId);
        var lines = grouped.Select(g =>
        {
            var m = medById[g.MedicineId];
            return new StockValueLine(g.MedicineId, m.MedicineName, m.CategoryId,
                cats.GetValueOrDefault(m.CategoryId, "Unknown"), g.Total, g.Avail, g.Value);
        }).OrderByDescending(l => l.Value).ToList();
        return new StockValueReportResponse(AppClock.Now, categoryId, lines.Sum(l => l.Value), lines,
            lines.Count == 0 ? "No stock found for this selection" : null);
    }
    public async Task<PurchaseReportResponse> GetPurchasesAsync(DateOnly fromDate, DateOnly toDate, CancellationToken ct = default)
    {
        if (fromDate > toDate) throw new ArgumentException("fromDate must not be after toDate.");
        var start = fromDate.ToDateTime(TimeOnly.MinValue);
        var end = toDate.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var pos = await (
            from po in _db.Set<PurchaseOrder>().AsNoTracking()
            join s in _db.Set<Supplier>().AsNoTracking() on po.SupplierId equals s.SupplierId
            where po.OrderDate >= start && po.OrderDate < end && po.Status != "Draft" && po.Status != "Cancelled"
            select new { po.PurchaseOrderId, po.SupplierId, Supplier = s.SupplierName, po.OrderDate, po.Status }
        ).ToListAsync(ct);
        if (pos.Count == 0)
            return new PurchaseReportResponse(fromDate, toDate, 0, 0, 0m, 0, 0m, new List<PurchaseSupplierGroup>(),
                "No purchases in this period");
        var poIds = pos.Select(p => p.PurchaseOrderId).ToList();
        var details = await _db.Set<PurchaseOrderDetail>().AsNoTracking()
            .Where(d => poIds.Contains(d.PurchaseOrderId))
            .Select(d => new { d.PurchaseOrderDetailId, d.PurchaseOrderId, d.QuantityOrdered, UnitCost = d.UnitCost ?? 0m })
            .ToListAsync(ct);
        var detIds = details.Select(d => (int?)d.PurchaseOrderDetailId).ToList();
        var receivedRows = await _db.Set<StockReceiptDetail>().AsNoTracking()
            .Where(r => detIds.Contains(r.PurchaseOrderDetailId))
            .Select(r => new { r.PurchaseOrderDetailId, r.QuantityReceived })
            .ToListAsync(ct);
        var received = receivedRows
            .Where(r => r.PurchaseOrderDetailId.HasValue)
            .GroupBy(r => r.PurchaseOrderDetailId!.Value)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.QuantityReceived));
        var byPo = details.ToLookup(d => d.PurchaseOrderId);
        var groups = pos
            .GroupBy(p => new { p.SupplierId, p.Supplier })
            .Select(g =>
            {
                var orders = g.OrderByDescending(p => p.OrderDate).Select(p =>
                {
                    var ds = byPo[p.PurchaseOrderId].ToList();
                    var oq = ds.Sum(d => d.QuantityOrdered);
                    var oc = ds.Sum(d => d.QuantityOrdered * d.UnitCost);
                    var rq = ds.Sum(d => received.GetValueOrDefault(d.PurchaseOrderDetailId));
                    var rc = ds.Sum(d => received.GetValueOrDefault(d.PurchaseOrderDetailId) * d.UnitCost);
                    return new PurchaseOrderReportLine(p.PurchaseOrderId, p.OrderDate, p.Status, oq, oc, rq, rc);
                }).ToList();
                return new PurchaseSupplierGroup(g.Key.SupplierId, g.Key.Supplier, orders.Count,
                    orders.Sum(o => o.OrderedQuantity), orders.Sum(o => o.OrderedCost),
                    orders.Sum(o => o.ReceivedQuantity), orders.Sum(o => o.ReceivedCost), orders);
            })
            .OrderBy(g => g.Supplier).ToList();
        return new PurchaseReportResponse(fromDate, toDate, groups.Sum(g => g.OrderCount),
            groups.Sum(g => g.OrderedQuantity), groups.Sum(g => g.OrderedCost),
            groups.Sum(g => g.ReceivedQuantity), groups.Sum(g => g.ReceivedCost), groups, null);
    }
    public async Task<DashboardSummaryResponse> GetDashboardSummaryAsync(CancellationToken ct = default)
    {
        var todayStart = AppClock.Now.Date;
        var tomorrow = todayStart.AddDays(1);
        var weekStart = todayStart.AddDays(-6);
        var week = await AggregateAsync(weekStart, tomorrow, null, ct);
        var days = BuildDays(week, weekStart, tomorrow);
        var today = days.Last();
        var low = await _alerts.GetLowStockAsync(ct);
        var expiry = await _alerts.GetExpiryAsync(ct);
        var receipts = await _db.Set<StockReceipt>().AsNoTracking()
            .CountAsync(r => r.ReceiptDate >= todayStart && r.ReceiptDate < tomorrow, ct);
        var pendingApproval = await _db.Set<PurchaseOrder>().AsNoTracking()
            .CountAsync(p => p.Status == "Draft", ct);
        var awaitingReceipt = await _db.Set<PurchaseOrder>().AsNoTracking()
            .CountAsync(p => p.Status == "Approved" || p.Status == "Partially received", ct);
        var recent = await _db.Set<Sale>().AsNoTracking()
            .OrderByDescending(s => s.SaleDate).Take(5)
            .Select(s => new RecentSaleItem(s.SaleId, s.SaleDate, s.GrandTotal, s.Status)).ToListAsync(ct);
        var preview = new List<AlertPreviewItem>();
        preview.AddRange(low.Items.Take(2).Select(i => new AlertPreviewItem("LowStock",
            $"{i.MedicineName}: {i.AvailableQuantity} left (reorder level {i.ReorderLevel})")));
        preview.AddRange(expiry.Items.Take(2).Select(i => new AlertPreviewItem(i.Status == "Expired" ? "Expired" : "NearExpiry",
            $"{i.MedicineName} batch {i.BatchNumber}: expires {i.ExpiryDate:yyyy-MM-dd}")));
        return new DashboardSummaryResponse(today.NetSales, today.InvoiceCount, low.Count,
            expiry.ExpiredCount, expiry.NearExpiryCount, receipts, pendingApproval, awaitingReceipt,
            days, preview, recent);
    }
    public async Task<ShiftSummaryResponse> GetMyShiftSummaryAsync(DateOnly? date, CancellationToken ct = default)
    {
        var userId = _current.UserId ?? throw new UnauthorizedAccessException("User is not authenticated.");
        var d = date ?? DateOnly.FromDateTime(AppClock.Now);
        var start = d.ToDateTime(TimeOnly.MinValue);
        var a = await AggregateAsync(start, start.AddDays(1), userId, ct);
        return new ShiftSummaryResponse(d, a.Sales.Count, a.Gross, a.RefundTotal, a.Gross - a.RefundTotal, a.Payments);
    }
}
