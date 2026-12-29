import { Badge } from '../../../components/ui';
import type { SaleReceiptResponse } from '../salesTypes';
import { formatDateTime, formatEtb } from '../salesUtils';

interface ReceiptViewProps {
  receipt: SaleReceiptResponse;
}

export function ReceiptView({ receipt }: ReceiptViewProps) {
  return (
    <div className="sales-receipt-paper">
      <div className="sales-receipt-header">
        <div
          style={{
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'space-between',
            gap: 12,
            width: '100%',
          }}
        >
          <h2 className="section-title">{receipt.receiptHeader || 'PharmaCare Pharmacy'}</h2>
          {receipt.isReprint ? (
            <Badge tone="warning">REPRINT</Badge>
          ) : (
            <Badge tone="success">ORIGINAL RECEIPT</Badge>
          )}
        </div>
        <div style={{ display: 'flex', alignItems: 'center', gap: 8, flexWrap: 'wrap' }}>
          <span className="mono" style={{ fontSize: 13, fontWeight: 700 }}>
            {receipt.receiptNumber}
          </span>
        </div>
        <span className="text-muted">Official Customer Sales Receipt</span>
      </div>

      <div className="sales-receipt-meta-grid">
        <div>
          <span className="text-muted">Date & Time: </span>
          <span>{formatDateTime(receipt.saleDate)}</span>
        </div>
        <div>
          <span className="text-muted">Cashier: </span>
          <span>{receipt.cashierName}</span>
        </div>
        <div>
          <span className="text-muted">Payment Method: </span>
          <span>{receipt.paymentMethod}</span>
        </div>
        {receipt.paymentReference && (
          <div>
            <span className="text-muted">Payment Ref: </span>
            <span className="mono">{receipt.paymentReference}</span>
          </div>
        )}
      </div>

      <table className="sales-receipt-table">
        <thead>
          <tr>
            <th>Medicine</th>
            <th className="num">Qty</th>
            <th className="num">Unit Price</th>
            <th className="num">Line Total</th>
          </tr>
        </thead>
        <tbody>
          {receipt.items.map((item, idx) => (
            <tr key={`${item.medicineName}-${idx}`}>
              <td>
                <div style={{ fontWeight: 600 }}>{item.medicineName}</div>
                <div className="sales-medicine-sub">
                  {item.strength} · {item.dosageForm}
                </div>
              </td>
              <td className="num mono">{item.quantity}</td>
              <td className="num mono">{formatEtb(item.unitPrice)}</td>
              <td className="num mono">{formatEtb(item.lineTotal)}</td>
            </tr>
          ))}
        </tbody>
      </table>

      <div className="sales-totals-box">
        <div className="sales-total-row">
          <span>Subtotal</span>
          <span className="mono">{formatEtb(receipt.subtotal)}</span>
        </div>
        <div className="sales-total-row">
          <span>Discount ({receipt.discountPercent}%)</span>
          <span className="mono">− {formatEtb(receipt.discountAmount)}</span>
        </div>
        <div className="sales-total-row">
          <span>VAT ({receipt.vatRate}%)</span>
          <span className="mono">{formatEtb(receipt.vatAmount)}</span>
        </div>
        <div className="sales-total-row sales-total-row-grand">
          <span>Grand Total</span>
          <span className="mono">{formatEtb(receipt.grandTotal)}</span>
        </div>
        <div className="sales-total-row" style={{ marginTop: 6 }}>
          <span>Amount Received</span>
          <span className="mono">{formatEtb(receipt.amountReceived)}</span>
        </div>
        <div className="sales-total-row">
          <span>Change</span>
          <span className="mono">{formatEtb(receipt.changeAmount)}</span>
        </div>
      </div>

      <div
        style={{
          marginTop: 20,
          paddingTop: 12,
          borderTop: '1px dashed var(--color-border)',
          textAlign: 'center',
        }}
        className="text-muted"
      >
        Thank you for choosing {receipt.receiptHeader || 'PharmaCare'}.
      </div>
    </div>
  );
}
