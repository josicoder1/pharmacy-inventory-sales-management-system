import { useEffect, useState } from 'react';
import { AlertBanner, Badge, Button, Modal } from '../../../components/ui';
import { salesApi } from '../salesApi';
import type { SaleDetailFull } from '../salesTypes';
import { formatDateOnly, formatDateTime, formatEtb, saleStatusTone } from '../salesUtils';
import { ApiError } from '../../../api/client';

interface SaleDetailsModalProps {
  saleId: number | null;
  showBatchAllocations: boolean;
  onClose: () => void;
}

export function SaleDetailsModal({
  saleId,
  showBatchAllocations,
  onClose,
}: SaleDetailsModalProps) {
  const [sale, setSale] = useState<SaleDetailFull | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!saleId) {
      setSale(null);
      return;
    }

    let active = true;
    setLoading(true);
    setError(null);

    (async () => {
      try {
        const data = await salesApi.getSaleById(saleId);
        if (active) setSale(data);
      } catch (err) {
        if (active) {
          setError(err instanceof ApiError ? err.message : 'Unable to load sale details.');
        }
      } finally {
        if (active) setLoading(false);
      }
    })();

    return () => {
      active = false;
    };
  }, [saleId]);

  return (
    <Modal
      open={saleId !== null}
      title={sale ? `Sale Details · ${sale.receiptNumber}` : 'Sale Details'}
      size="lg"
      onClose={onClose}
      footer={
        <Button variant="secondary" onClick={onClose}>
          Close
        </Button>
      }
    >
      {loading ? (
        <div className="empty-state">Loading sale details...</div>
      ) : error ? (
        <AlertBanner tone="danger" title="Error">
          {error}
        </AlertBanner>
      ) : sale ? (
        <div style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
          <div className="sales-detail-grid">
            <div>
              <span className="text-muted">Receipt #: </span>
              <span className="mono">{sale.receiptNumber}</span>
            </div>
            <div>
              <span className="text-muted">Status: </span>
              <Badge tone={saleStatusTone(sale.status)}>{sale.status}</Badge>
            </div>
            <div>
              <span className="text-muted">Date: </span>
              <span>{formatDateTime(sale.saleDate)}</span>
            </div>
            <div>
              <span className="text-muted">Cashier: </span>
              <span>{sale.cashierName}</span>
            </div>
            <div>
              <span className="text-muted">Subtotal / Discount: </span>
              <span className="mono">
                {formatEtb(sale.subtotal)} (−{sale.discountPercent}% / {formatEtb(sale.discountAmount)})
              </span>
            </div>
            <div>
              <span className="text-muted">VAT ({sale.vatRate}%) / Grand Total: </span>
              <span className="mono" style={{ fontWeight: 700 }}>
                {formatEtb(sale.vatAmount)} / {formatEtb(sale.grandTotal)}
              </span>
            </div>
            {sale.discountApprovedByName && (
              <div style={{ gridColumn: '1 / -1' }}>
                <span className="text-muted">Discount Approved By: </span>
                <span>
                  {sale.discountApprovedByName} — {sale.discountReason}
                </span>
              </div>
            )}
          </div>

          <div>
            <h3 className="card-title" style={{ marginBottom: 8 }}>
              Sold Items
            </h3>
            <div className="table-wrap">
              <table className="data-table">
                <thead>
                  <tr>
                    <th>Medicine</th>
                    <th>Qty</th>
                    <th>Unit Price</th>
                    <th>Line Total</th>
                    <th>Rx Ref</th>
                    {showBatchAllocations && <th>FEFO Batches</th>}
                  </tr>
                </thead>
                <tbody>
                  {sale.details.map((d) => (
                    <tr key={d.saleDetailId}>
                      <td>
                        <div style={{ fontWeight: 600 }}>{d.medicineName}</div>
                        <div className="sales-medicine-sub">
                          {d.strength} · {d.dosageForm}
                        </div>
                      </td>
                      <td className="mono">{d.quantity}</td>
                      <td className="mono">{formatEtb(d.unitPrice)}</td>
                      <td className="mono">{formatEtb(d.lineTotal)}</td>
                      <td className="mono">{d.prescriptionReferenceNumber ?? '—'}</td>
                      {showBatchAllocations && (
                        <td>
                          {d.batchAllocations.map((b) => (
                            <div key={b.allocationId} className="sales-medicine-sub">
                              <span className="mono">{b.batchNumber}</span> (Exp:{' '}
                              {formatDateOnly(b.expiryDate)}, Qty:{' '}
                              <span className="mono">{b.quantityAllocated}</span>)
                            </div>
                          ))}
                        </td>
                      )}
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>

          {sale.payment && (
            <AlertBanner tone="info" title="Payment Recorded">
              Method: <strong>{sale.payment.paymentMethod}</strong> · Received:{' '}
              <span className="mono">{formatEtb(sale.payment.amountReceived)}</span> · Change:{' '}
              <span className="mono">{formatEtb(sale.payment.changeAmount)}</span>
              {sale.payment.paymentReference && (
                <>
                  {' '}
                  · Ref: <span className="mono">{sale.payment.paymentReference}</span>
                </>
              )}
            </AlertBanner>
          )}

          {sale.cancellation && (
            <AlertBanner tone="danger" title="Sale Cancelled">
              Cancelled by <strong>{sale.cancellation.cancelledByName}</strong> on{' '}
              {formatDateTime(sale.cancellation.cancellationDate)} — Reason:{' '}
              {sale.cancellation.cancellationReason}
            </AlertBanner>
          )}

          {sale.returns.length > 0 && (
            <div>
              <h3 className="card-title" style={{ marginBottom: 8 }}>
                Customer Returns ({sale.returns.length})
              </h3>
              <div style={{ display: 'grid', gap: 8 }}>
                {sale.returns.map((r) => (
                  <div key={r.returnId} className="sales-return-line">
                    <div style={{ display: 'flex', justifyContent: 'space-between', gap: 8 }}>
                      <span className="mono" style={{ fontWeight: 700 }}>
                        {r.returnNumber}
                      </span>
                      <span className="mono" style={{ fontWeight: 700 }}>
                        Refund: {formatEtb(r.totalRefund)}
                      </span>
                    </div>
                    <div className="sales-medicine-sub">
                      Processed by {r.processedByName} on {formatDateTime(r.returnDate)} · Reason:{' '}
                      {r.returnReason}
                    </div>
                  </div>
                ))}
              </div>
            </div>
          )}
        </div>
      ) : null}
    </Modal>
  );
}
