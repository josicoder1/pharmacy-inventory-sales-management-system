import { Badge, BrandLogo } from '../../../components/ui';
import type { SaleReceiptResponse } from '../salesTypes';
import { formatDateTime, formatEtb } from '../salesUtils';

interface ReceiptViewProps {
  receipt: SaleReceiptResponse;
}

function ReceiptBarcode({ value }: { value: string }) {
  // Deterministic decorative bar pattern derived from the receipt number
  const bars: { x: number; w: number }[] = [];
  let x = 0;
  for (let i = 0; i < value.length && x < 240; i++) {
    const code = value.charCodeAt(i);
    const w = (code % 3) + 1;
    bars.push({ x, w });
    x += w + ((code % 2) + 1.5);
  }
  return (
    <svg
      className="sales-receipt-barcode"
      viewBox={`0 0 ${Math.max(x, 120)} 34`}
      preserveAspectRatio="none"
      aria-hidden="true"
    >
      {bars.map((bar, idx) => (
        <rect key={idx} x={bar.x} y={0} width={bar.w} height={34} fill="currentColor" />
      ))}
    </svg>
  );
}

export function ReceiptView({ receipt }: ReceiptViewProps) {
  const totalUnits = receipt.items.reduce((sum, item) => sum + item.quantity, 0);
  const pharmacyName = receipt.receiptHeader || 'PharmaCare Retail Pharmacy';

  return (
    <article className="sales-receipt-paper" aria-label={`Receipt ${receipt.receiptNumber}`}>
      <div className="sales-receipt-accent" />

      <div className="sales-receipt-body">
        {/* Branded Header */}
        <header className="sales-receipt-header">
          <div className="sales-receipt-brand">
            <div className="sales-receipt-logo-wrap">
              <BrandLogo size={42} />
            </div>
            <div>
              <div className="sales-receipt-brand-name">PharmaCare</div>
              <div className="sales-receipt-pharmacy">{pharmacyName}</div>
              <div className="sales-receipt-subtitle">Official Customer Sales Receipt</div>
            </div>
          </div>

          <div className="sales-receipt-status">
            {receipt.isReprint ? (
              <Badge tone="warning">REPRINT</Badge>
            ) : (
              <Badge tone="success">ORIGINAL</Badge>
            )}
            <span className="sales-receipt-sale-id mono">Sale #{receipt.saleId}</span>
          </div>
        </header>

        {/* Receipt Number Strip */}
        <div className="sales-receipt-ref-bar">
          <span className="sales-receipt-label">Receipt No.</span>
          <span className="sales-receipt-ref-value mono">{receipt.receiptNumber}</span>
        </div>

        {/* Metadata Grid */}
        <section className="sales-receipt-meta-grid" aria-label="Receipt details">
          <div className="sales-receipt-meta-item">
            <span className="sales-receipt-label">Date &amp; Time</span>
            <span className="sales-receipt-meta-value">{formatDateTime(receipt.saleDate)}</span>
          </div>
          <div className="sales-receipt-meta-item">
            <span className="sales-receipt-label">Served By</span>
            <span className="sales-receipt-meta-value">{receipt.cashierName}</span>
          </div>
          <div className="sales-receipt-meta-item">
            <span className="sales-receipt-label">Payment Method</span>
            <span className="sales-receipt-meta-value">{receipt.paymentMethod}</span>
          </div>
          <div className="sales-receipt-meta-item">
            <span className="sales-receipt-label">
              {receipt.paymentReference ? 'Payment Reference' : 'Items Purchased'}
            </span>
            <span className={`sales-receipt-meta-value ${receipt.paymentReference ? 'mono' : ''}`}>
              {receipt.paymentReference || `${receipt.items.length} line${receipt.items.length === 1 ? '' : 's'} (${totalUnits} unit${totalUnits === 1 ? '' : 's'})`}
            </span>
          </div>
        </section>

        {/* Itemized Lines */}
        <section className="sales-receipt-items-wrap">
          <table className="sales-receipt-table">
            <thead>
              <tr>
                <th>Item Description</th>
                <th className="num">Qty</th>
                <th className="num">Unit Price</th>
                <th className="num">Amount</th>
              </tr>
            </thead>
            <tbody>
              {receipt.items.map((item, idx) => (
                <tr key={`${item.medicineName}-${idx}`}>
                  <td>
                    <div className="sales-receipt-item-name">{item.medicineName}</div>
                    <div className="sales-receipt-item-sub">
                      {item.strength} · {item.dosageForm}
                    </div>
                  </td>
                  <td className="num mono">{item.quantity}</td>
                  <td className="num mono">{formatEtb(item.unitPrice)}</td>
                  <td className="num mono sales-receipt-line-total">{formatEtb(item.lineTotal)}</td>
                </tr>
              ))}
            </tbody>
          </table>
          <div className="sales-receipt-items-foot">
            <span>
              Total: {receipt.items.length} item{receipt.items.length === 1 ? '' : 's'} · {totalUnits} unit{totalUnits === 1 ? '' : 's'}
            </span>
            <span className="mono">{formatEtb(receipt.subtotal)}</span>
          </div>
        </section>

        {/* Financial Summary */}
        <section className="sales-receipt-summary" aria-label="Totals">
          <div className="sales-receipt-summary-row">
            <span>Subtotal</span>
            <span className="mono">{formatEtb(receipt.subtotal)}</span>
          </div>
          <div className={`sales-receipt-summary-row ${receipt.discountAmount > 0 ? 'is-discount' : ''}`}>
            <span>Discount ({receipt.discountPercent}%)</span>
            <span className="mono">
              {receipt.discountAmount > 0 ? `− ${formatEtb(receipt.discountAmount)}` : formatEtb(0)}
            </span>
          </div>
          <div className="sales-receipt-summary-row">
            <span>VAT ({receipt.vatRate}%)</span>
            <span className="mono">{formatEtb(receipt.vatAmount)}</span>
          </div>

          <div className="sales-receipt-grand-row">
            <span>Grand Total</span>
            <span className="mono">{formatEtb(receipt.grandTotal)}</span>
          </div>

          <div className="sales-receipt-settlement">
            <div className="sales-receipt-summary-row">
              <span>Amount Received ({receipt.paymentMethod})</span>
              <span className="mono">{formatEtb(receipt.amountReceived)}</span>
            </div>
            <div className="sales-receipt-summary-row is-change">
              <span>Change Due</span>
              <span className="mono">{formatEtb(receipt.changeAmount)}</span>
            </div>
          </div>
        </section>

        {/* Footer */}
        <footer className="sales-receipt-footer">
          <ReceiptBarcode value={receipt.receiptNumber} />
          <div className="sales-receipt-footer-thanks">
            Thank you for choosing {pharmacyName}.
          </div>
          <div className="sales-receipt-footer-note">
            Unopened medicines may be returned within 7 days with this receipt.
            {receipt.isReprint ? ' · Duplicate copy marked REPRINT.' : ''}
          </div>
        </footer>
      </div>
    </article>
  );
}
