import { useState } from 'react';
import { Printer } from 'lucide-react';
import { AlertBanner, Button, InputField, StatCard } from '../../components/ui';
import { inventoryApi } from './inventoryApi';
import { useLoad } from './hooks';
import { formatMoney, todayIso } from './utils';

function paymentRows(raw: unknown): { method: string; amount: number }[] {
  if (Array.isArray(raw)) {
    return raw.map((p: { paymentMethod?: string; method?: string; amount?: number }) => ({
      method: p.paymentMethod ?? p.method ?? '-',
      amount: Number(p.amount ?? 0),
    }));
  }
  if (raw && typeof raw === 'object') {
    return Object.entries(raw as Record<string, number>).map(([method, amount]) => ({
      method,
      amount: Number(amount),
    }));
  }
  return [];
}

export function ShiftSummaryPage() {
  const [date, setDate] = useState(todayIso());
  const { data, loading, error } = useLoad(() => inventoryApi.getShiftSummary(date), [date]);
  const payments = data ? paymentRows(data.payments as unknown) : [];

  return (
    <div className="inv-page">
      <div className="card inv-head no-print">
        <InputField label="Date" type="date" value={date} onChange={(e) => setDate(e.target.value)} />
        <Button variant="secondary" onClick={() => window.print()}>
          <Printer size={16} /> Print
        </Button>
      </div>
      {error && <AlertBanner tone="danger">{String(error)}</AlertBanner>}
      {loading && <p className="text-muted">Loading…</p>}
      {data && (
        <>
          <div className="inv-grid-4">
            <StatCard label="Invoices" value={String(data.invoiceCount)} />
            <StatCard label="Total sales" value={formatMoney(data.totalSales)} />
            <StatCard label="Refunds" value={formatMoney(data.refunds)} />
            <StatCard label="Net sales" value={formatMoney(data.netSales)} />
          </div>
          <div className="card">
            <h3 className="card-title">Payment breakdown</h3>
            {payments.length === 0 && <p className="text-muted">No payments for {data.date?.slice(0, 10) ?? date}.</p>}
            {payments.map((p) => (
              <p key={p.method} className="mono">
                {p.method}: {formatMoney(p.amount)}
              </p>
            ))}
          </div>
        </>
      )}
    </div>
  );
}
