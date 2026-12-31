import { useState } from 'react';
import { ChevronDown, ChevronRight } from 'lucide-react';
import { AlertBanner, DataTable, InputField, SelectField, StatCard } from '../../components/ui';
import { useAuth } from '../../context/AuthContext';
import { inventoryApi } from './inventoryApi';
import { useLoad } from './hooks';
import { BarChart, ExportButtons } from './components';
import { firstOfMonthIso, formatMoney, shortDay, todayIso } from './utils';

const MONTHS = [
  'January', 'February', 'March', 'April', 'May', 'June',
  'July', 'August', 'September', 'October', 'November', 'December',
];

function Status({ loading, error }: { loading: boolean; error: unknown }) {
  if (error) return <AlertBanner tone="danger">{String(error)}</AlertBanner>;
  if (loading) return <p className="text-muted">Loading…</p>;
  return null;
}

function Message({ text }: { text?: string | null }) {
  return text ? <AlertBanner tone="info">{text}</AlertBanner> : null;
}

function DailyTab() {
  const [date, setDate] = useState(todayIso());
  const { data, loading, error } = useLoad(() => inventoryApi.getDaily(date), [date]);

  return (
    <div className="inv-page">
      <div className="card inv-head no-print">
        <InputField label="Date" type="date" value={date} onChange={(e) => setDate(e.target.value)} />
        <ExportButtons onExport={(f) => inventoryApi.exportReport('daily-sales', { date }, f)} />
      </div>
      <Status loading={loading} error={error} />
      {data && (
        <>
          <Message text={data.message} />
          <div className="inv-grid-4">
            <StatCard label="Invoices" value={String(data.invoiceCount)} />
            <StatCard label="Gross sales" value={formatMoney(data.grossSales)} />
            <StatCard label="Refunds" value={formatMoney(data.refunds)} />
            <StatCard label="Net sales" value={formatMoney(data.netSales)} />
          </div>
          <div className="inv-grid-2">
            <div className="card">
              <h3 className="card-title">Payments</h3>
              <DataTable
                columns={[
                  { key: 'm', header: 'Method', render: (p) => p.paymentMethod },
                  { key: 'a', header: 'Amount', className: 'mono', render: (p) => formatMoney(p.amount) },
                ]}
                rows={data.payments}
                rowKey={(p) => p.paymentMethod}
                emptyTitle="No payments"
              />
            </div>
            <div className="card">
              <h3 className="card-title">Medicines sold</h3>
              <DataTable
                columns={[
                  { key: 'n', header: 'Medicine', render: (m) => m.medicineName },
                  { key: 'q', header: 'Qty', className: 'mono', render: (m) => m.quantitySold },
                  { key: 'r', header: 'Revenue', className: 'mono', render: (m) => formatMoney(m.revenue) },
                ]}
                rows={data.medicines}
                rowKey={(m) => m.medicineId}
                emptyTitle="No sales on this date"
              />
            </div>
          </div>
        </>
      )}
    </div>
  );
}

function MonthlyTab() {
  const now = new Date();
  const [year, setYear] = useState(now.getFullYear());
  const [month, setMonth] = useState(now.getMonth() + 1);
  const { data, loading, error } = useLoad(() => inventoryApi.getMonthly(year, month), [year, month]);
  const medicines = data ? [...data.medicines].sort((a, b) => b.revenue - a.revenue) : [];

  return (
    <div className="inv-page">
      <div className="card inv-head no-print">
        <InputField
          label="Year"
          type="number"
          value={String(year)}
          onChange={(e) => setYear(Number(e.target.value) || now.getFullYear())}
        />
        <SelectField label="Month" value={String(month)} onChange={(e) => setMonth(Number(e.target.value))}>
          {MONTHS.map((m, i) => (
            <option key={m} value={i + 1}>{m}</option>
          ))}
        </SelectField>
        <ExportButtons
          onExport={(f) => inventoryApi.exportReport('monthly-sales', { year: String(year), month: String(month) }, f)}
        />
      </div>
      <Status loading={loading} error={error} />
      {data && (
        <>
          <Message text={data.message} />
          <div className="inv-grid-4">
            <StatCard label="Invoices" value={String(data.invoiceCount)} />
            <StatCard label="Gross sales" value={formatMoney(data.grossSales)} />
            <StatCard label="Refunds" value={formatMoney(data.refunds)} />
            <StatCard label="Net sales" value={formatMoney(data.netSales)} />
          </div>
          <div className="card">
            <h3 className="card-title">Daily trend</h3>
            <BarChart
              points={data.days.map((d) => ({
                key: d.date,
                label: String(Number(d.date.slice(8, 10)) || shortDay(d.date)),
                title: d.date,
                value: d.netSales,
                highlight: false,
              }))}
              showValues={false}
            />
          </div>
          <div className="card">
            <h3 className="card-title">Medicines by revenue</h3>
            <DataTable
              columns={[
                { key: 'n', header: 'Medicine', render: (m) => m.medicineName },
                { key: 'q', header: 'Qty sold', className: 'mono', render: (m) => m.quantitySold },
                { key: 'r', header: 'Revenue', className: 'mono', render: (m) => formatMoney(m.revenue) },
              ]}
              rows={medicines}
              rowKey={(m) => m.medicineId}
              emptyTitle="No sales this month"
            />
          </div>
        </>
      )}
    </div>
  );
}

function StockValueTab() {
  const [categoryId, setCategoryId] = useState('');
  const cats = useLoad(() => inventoryApi.getCategories(), []);
  const { data, loading, error } = useLoad(
    () => inventoryApi.getStockValue(categoryId ? Number(categoryId) : undefined),
    [categoryId],
  );

  return (
    <div className="inv-page">
      <div className="card inv-head no-print">
        <SelectField label="Category" value={categoryId} onChange={(e) => setCategoryId(e.target.value)}>
          <option value="">All categories</option>
          {(cats.data ?? []).map((c) => (
            <option key={c.categoryId} value={c.categoryId}>{c.categoryName}</option>
          ))}
        </SelectField>
        <ExportButtons
          onExport={(f) => inventoryApi.exportReport('stock-value', categoryId ? { categoryId } : {}, f)}
        />
      </div>
      <Status loading={loading} error={error} />
      {data && (
        <>
          <Message text={data.message} />
          <div className="inv-grid-4">
            <StatCard label="Total stock value" value={formatMoney(data.totalValue)} />
            <StatCard label="Medicines" value={String(data.lines.length)} />
          </div>
          <div className="card">
            <DataTable
              columns={[
                { key: 'n', header: 'Medicine', render: (l) => l.medicineName },
                { key: 'c', header: 'Category', render: (l) => l.categoryName },
                { key: 't', header: 'Total qty', className: 'mono', render: (l) => l.totalQuantity },
                { key: 'a', header: 'Available', className: 'mono', render: (l) => l.availableQuantity },
                { key: 'v', header: 'Value', className: 'mono', render: (l) => formatMoney(l.value) },
              ]}
              rows={data.lines}
              rowKey={(l) => l.medicineId}
              emptyTitle="No stock found"
            />
          </div>
        </>
      )}
    </div>
  );
}

function PurchasesTab() {
  const [from, setFrom] = useState(firstOfMonthIso());
  const [to, setTo] = useState(todayIso());
  const [open, setOpen] = useState<Record<number, boolean>>({});
  const { data, loading, error } = useLoad(() => inventoryApi.getPurchases(from, to), [from, to]);

  return (
    <div className="inv-page">
      <div className="card inv-head no-print">
        <InputField label="From" type="date" value={from} onChange={(e) => setFrom(e.target.value)} />
        <InputField label="To" type="date" value={to} onChange={(e) => setTo(e.target.value)} />
        <ExportButtons
          onExport={(f) => inventoryApi.exportReport('purchases', { fromDate: from, toDate: to }, f)}
        />
      </div>
      <Status loading={loading} error={error} />
      {data && (
        <>
          <Message text={data.message} />
          <div className="inv-grid-4">
            <StatCard label="Orders" value={String(data.orderCount)} />
            <StatCard label="Ordered cost" value={formatMoney(data.orderedCost)} subtitle={`${data.orderedQuantity} units`} />
            <StatCard label="Received cost" value={formatMoney(data.receivedCost)} subtitle={`${data.receivedQuantity} units`} />
          </div>
          {data.suppliers.map((s) => {
            const isOpen = !!open[s.supplierId];
            return (
              <div className="card" key={s.supplierId}>
                <button
                  type="button"
                  className="btn btn-secondary btn-sm"
                  onClick={() => setOpen({ ...open, [s.supplierId]: !isOpen })}
                >
                  {isOpen ? <ChevronDown size={14} /> : <ChevronRight size={14} />} {s.supplier}
                </button>
                <p className="text-muted mono">
                  {s.orderCount} orders · ordered {s.orderedQuantity} / {formatMoney(s.orderedCost)} · received{' '}
                  {s.receivedQuantity} / {formatMoney(s.receivedCost)}
                </p>
                {isOpen && (
                  <DataTable
                    columns={[
                      { key: 'id', header: 'PO', className: 'mono', render: (o) => `#${o.purchaseOrderId}` },
                      { key: 'd', header: 'Date', render: (o) => o.orderDate.slice(0, 10) },
                      { key: 's', header: 'Status', render: (o) => o.status },
                      { key: 'oq', header: 'Ordered', className: 'mono', render: (o) => `${o.orderedQuantity} / ${formatMoney(o.orderedCost)}` },
                      { key: 'rq', header: 'Received', className: 'mono', render: (o) => `${o.receivedQuantity} / ${formatMoney(o.receivedCost)}` },
                    ]}
                    rows={s.orders}
                    rowKey={(o) => o.purchaseOrderId}
                    emptyTitle="No orders"
                  />
                )}
              </div>
            );
          })}
          {data.suppliers.length === 0 && <p className="text-muted">No purchases in this period.</p>}
        </>
      )}
    </div>
  );
}

export function ReportsPage() {
  const { session } = useAuth();
  const isAdmin = session?.role === 'Administrator';
  const tabs = isAdmin
    ? [
        { key: 'daily', label: 'Daily Sales' },
        { key: 'monthly', label: 'Monthly Sales' },
        { key: 'stock', label: 'Stock Value' },
        { key: 'purchases', label: 'Purchases' },
      ]
    : [{ key: 'daily', label: 'Daily Sales' }];
  const [tab, setTab] = useState('daily');

  return (
    <div className="inv-page">
      {tabs.length > 1 && (
        <div className="inv-actions no-print">
          {tabs.map((t) => (
            <button
              key={t.key}
              type="button"
              className={`btn btn-sm ${tab === t.key ? 'btn-primary' : 'btn-secondary'}`}
              onClick={() => setTab(t.key)}
            >
              {t.label}
            </button>
          ))}
        </div>
      )}
      {tab === 'daily' && <DailyTab />}
      {isAdmin && tab === 'monthly' && <MonthlyTab />}
      {isAdmin && tab === 'stock' && <StockValueTab />}
      {isAdmin && tab === 'purchases' && <PurchasesTab />}
    </div>
  );
}
