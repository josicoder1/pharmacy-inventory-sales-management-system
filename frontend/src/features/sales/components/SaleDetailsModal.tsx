import { Fragment, useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { CheckCircle2, CreditCard, Printer, RotateCcw, ShieldCheck, XCircle } from 'lucide-react';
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
  const navigate = useNavigate();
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

  const totalUnits = sale ? sale.details.reduce((sum, d) => sum + d.quantity, 0) : 0;

  return (
    <Modal
      open={saleId !== null}
      title={sale ? `Sale Details · #${sale.saleId}` : 'Sale Details'}
      size="lg"
      onClose={onClose}
      footer={
        <>
          {sale && (
            <Button
              variant="primary"
              onClick={() => {
                onClose();
                navigate(`/sales/${sale.saleId}/receipt?reprint=true`);
              }}
            >
              <Printer size={14} />
              View Receipt
            </Button>
          )}
          <Button variant="secondary" onClick={onClose}>
            Close
          </Button>
        </>
      }
    >
      {loading ? (
        <div className="empty-state">Loading sale details…</div>
      ) : error ? (
        <AlertBanner tone="danger" title="Error">
          {error}
        </AlertBanner>
      ) : sale ? (
        <div className="sale-detail-stack">
          {/* Hero Summary Banner */}
          <div className="sale-detail-hero">
            <div className="sale-detail-accent" />
            <div className="sale-detail-hero-body">
              <div className="sale-detail-hero-left">
                <div className="sale-detail-hero-top">
                  <Badge tone={saleStatusTone(sale.status)}>{sale.status}</Badge>
                  <span className="sale-detail-meta-pill">
                    {sale.details.length} item{sale.details.length === 1 ? '' : 's'} · {totalUnits} unit{totalUnits === 1 ? '' : 's'}
                  </span>
                </div>
                <div className="sale-detail-receipt-no mono">{sale.receiptNumber}</div>
                <div className="sale-detail-hero-sub">
                  <span>{formatDateTime(sale.saleDate)}</span>
                  <span aria-hidden="true">·</span>
                  <span>Cashier: <strong>{sale.cashierName}</strong></span>
                </div>
              </div>
              <div className="sale-detail-hero-total">
                <span className="sale-detail-label">Grand Total</span>
                <span className="sale-detail-total-value mono">{formatEtb(sale.grandTotal)}</span>
              </div>
            </div>
          </div>

          {/* Financial Breakdown Strip */}
          <div className="sale-detail-kpi-grid">
            <div className="sale-detail-kpi">
              <span className="sale-detail-label">Subtotal</span>
              <span className="sale-detail-kpi-value mono">{formatEtb(sale.subtotal)}</span>
            </div>
            <div className="sale-detail-kpi">
              <span className="sale-detail-label">Discount ({sale.discountPercent}%)</span>
              <span className={`sale-detail-kpi-value mono ${sale.discountAmount > 0 ? 'is-discount' : ''}`}>
                {sale.discountAmount > 0 ? `− ${formatEtb(sale.discountAmount)}` : formatEtb(0)}
              </span>
            </div>
            <div className="sale-detail-kpi">
              <span className="sale-detail-label">VAT ({sale.vatRate}%)</span>
              <span className="sale-detail-kpi-value mono">{formatEtb(sale.vatAmount)}</span>
            </div>
            <div className="sale-detail-kpi is-primary">
              <span className="sale-detail-label">Grand Total</span>
              <span className="sale-detail-kpi-value mono">{formatEtb(sale.grandTotal)}</span>
            </div>
          </div>

          {sale.discountApprovedByName && (
            <div className="sale-detail-approval">
              <ShieldCheck size={16} />
              <div>
                <strong>Discount approved by {sale.discountApprovedByName}</strong>
                {sale.discountReason && <span> — {sale.discountReason}</span>}
              </div>
            </div>
          )}

          {/* Sold Items Table */}
          <div>
            <div className="sale-detail-section-head">
              <h3 className="card-title">Sold Items</h3>
              <span className="text-muted" style={{ fontSize: 12 }}>
                {totalUnits} unit{totalUnits === 1 ? '' : 's'} dispensed
              </span>
            </div>
            <div className="sale-detail-table-wrap">
              <table className="sale-detail-table">
                <thead>
                  <tr>
                    <th>Medicine</th>
                    <th className="num">Qty</th>
                    <th className="num">Unit Price</th>
                    <th className="num">Amount</th>
                  </tr>
                </thead>
                <tbody>
                  {sale.details.map((d) => {
                    const hasMeta =
                      Boolean(d.prescriptionReferenceNumber) ||
                      (showBatchAllocations && d.batchAllocations.length > 0);
                    return (
                      <Fragment key={d.saleDetailId}>
                        <tr className={hasMeta ? 'has-meta' : undefined}>
                          <td>
                            <div className="sale-detail-med-name">{d.medicineName}</div>
                            <div className="sales-medicine-sub">
                              {d.strength} · {d.dosageForm}
                            </div>
                          </td>
                          <td className="num mono">{d.quantity}</td>
                          <td className="num mono">{formatEtb(d.unitPrice)}</td>
                          <td className="num mono sale-detail-amount">{formatEtb(d.lineTotal)}</td>
                        </tr>
                        {hasMeta && (
                          <tr className="sale-detail-meta-row">
                            <td colSpan={4}>
                              <div className="sale-detail-batch-list">
                                {d.prescriptionReferenceNumber && (
                                  <span className="sale-detail-rx-pill mono">
                                    Rx: {d.prescriptionReferenceNumber}
                                  </span>
                                )}
                                {showBatchAllocations &&
                                  d.batchAllocations.map((b) => (
                                    <span key={b.allocationId} className="sale-detail-batch-chip">
                                      <span className="mono sale-detail-batch-no">{b.batchNumber}</span>
                                      <span className="text-muted">Exp {formatDateOnly(b.expiryDate)}</span>
                                      <span className="mono sale-detail-batch-qty">×{b.quantityAllocated}</span>
                                    </span>
                                  ))}
                              </div>
                            </td>
                          </tr>
                        )}
                      </Fragment>
                    );
                  })}
                </tbody>
              </table>
            </div>
          </div>

          {/* Payment Settlement Card */}
          {sale.payment && (
            <div className="sale-detail-info-card is-payment">
              <div className="sale-detail-info-head">
                <CreditCard size={15} />
                <span>Payment Recorded</span>
                <Badge tone="info">{sale.payment.paymentMethod}</Badge>
              </div>
              <div className="sale-detail-info-grid">
                <div>
                  <span className="sale-detail-label">Amount Received</span>
                  <span className="mono sale-detail-info-val">{formatEtb(sale.payment.amountReceived)}</span>
                </div>
                <div>
                  <span className="sale-detail-label">Change Given</span>
                  <span className="mono sale-detail-info-val">{formatEtb(sale.payment.changeAmount)}</span>
                </div>
                <div>
                  <span className="sale-detail-label">Reference</span>
                  <span className="mono sale-detail-info-val">{sale.payment.paymentReference || '—'}</span>
                </div>
                <div>
                  <span className="sale-detail-label">Payment Date</span>
                  <span className="sale-detail-info-val">{formatDateTime(sale.payment.paymentDate)}</span>
                </div>
              </div>
            </div>
          )}

          {/* Cancellation Card */}
          {sale.cancellation && (
            <div className="sale-detail-info-card is-danger">
              <div className="sale-detail-info-head">
                <XCircle size={15} />
                <span>Sale Cancelled</span>
              </div>
              <div className="sale-detail-info-body">
                Cancelled by <strong>{sale.cancellation.cancelledByName}</strong> on{' '}
                {formatDateTime(sale.cancellation.cancellationDate)}
                <div className="sale-detail-reason">
                  Reason: {sale.cancellation.cancellationReason}
                </div>
              </div>
            </div>
          )}

          {/* Customer Returns */}
          {sale.returns.length > 0 && (
            <div className="sale-detail-info-card is-warning">
              <div className="sale-detail-info-head">
                <RotateCcw size={15} />
                <span>Customer Returns ({sale.returns.length})</span>
              </div>
              <div style={{ display: 'grid', gap: 8 }}>
                {sale.returns.map((r) => (
                  <div key={r.returnId} className="sale-detail-return-row">
                    <div>
                      <div style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
                        <CheckCircle2 size={13} color="#15803d" />
                        <span className="mono" style={{ fontWeight: 700, fontSize: 12.5 }}>
                          {r.returnNumber}
                        </span>
                      </div>
                      <div className="sales-medicine-sub">
                        {r.processedByName} · {formatDateTime(r.returnDate)} · {r.returnReason}
                      </div>
                    </div>
                    <Badge tone="warning">Refund {formatEtb(r.totalRefund)}</Badge>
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
