import { CheckCircle2, PackagePlus, Printer, XCircle } from 'lucide-react';
import { AlertBanner, Badge, Button, Modal } from '../../components/ui';
import type { PurchaseOrderDetailDto } from '../../types/purchasing';
import { formatDateTime, formatEtb, poStatusBadgeTone } from './purchasingUtils';

export interface PurchaseOrderPrintModalProps {
  order: PurchaseOrderDetailDto | null;
  loading?: boolean;
  isAdmin: boolean;
  actionLoading?: boolean;
  onClose: () => void;
  onApprove?: (order: PurchaseOrderDetailDto) => void;
  onRequestCancel?: (order: PurchaseOrderDetailDto) => void;
  onGoToReceive?: (order: PurchaseOrderDetailDto) => void;
}

export function PurchaseOrderPrintModal({
  order,
  loading = false,
  isAdmin,
  actionLoading = false,
  onClose,
  onApprove,
  onRequestCancel,
  onGoToReceive,
}: PurchaseOrderPrintModalProps) {
  const canApprove = isAdmin && order?.status === 'Draft';
  const canCancel =
    isAdmin &&
    (order?.status === 'Draft' || order?.status === 'Approved') &&
    (order?.receipts?.length ?? 0) === 0;
  const canReceive = order?.status === 'Approved' || order?.status === 'Partially received';

  return (
    <Modal
      open={Boolean(order) || loading}
      title={order ? `Purchase Order · ${order.orderNumber}` : 'Loading Purchase Order...'}
      size="lg"
      onClose={onClose}
      footer={
        order ? (
          <div className="po-action-row no-print" style={{ width: '100%', justifyContent: 'space-between' }}>
            <div className="po-action-row">
              {canApprove && onApprove && (
                <Button variant="primary" size="sm" onClick={() => onApprove(order)} disabled={actionLoading}>
                  <CheckCircle2 size={15} /> Approve PO
                </Button>
              )}
              {canCancel && onRequestCancel && (
                <Button variant="danger" size="sm" onClick={() => onRequestCancel(order)} disabled={actionLoading}>
                  <XCircle size={15} /> Cancel PO
                </Button>
              )}
              {canReceive && onGoToReceive && (
                <Button variant="tint" size="sm" onClick={() => onGoToReceive(order)} disabled={actionLoading}>
                  <PackagePlus size={15} /> Receive Against PO
                </Button>
              )}
            </div>
            <div className="po-action-row">
              <Button variant="secondary" size="sm" onClick={() => window.print()}>
                <Printer size={15} /> Print PO
              </Button>
              <Button variant="secondary" size="sm" onClick={onClose}>
                Close
              </Button>
            </div>
          </div>
        ) : undefined
      }
    >
      {loading || !order ? (
        <div className="empty-state">Loading purchase order details...</div>
      ) : (
        <div className="po-print-sheet">
          <div className="po-print-header">
            <div>
              <div className="section-title">{order.pharmacyHeader}</div>
              <div className="text-muted">Official Purchase Order Document</div>
              <div className="mono" style={{ marginTop: 6 }}>
                PO #: {order.orderNumber}
              </div>
            </div>
            <div style={{ textAlign: 'right' }}>
              <Badge tone={poStatusBadgeTone(order.status)}>{order.status}</Badge>
              <div className="text-muted" style={{ marginTop: 6 }}>
                Ordered: {formatDateTime(order.orderDate)}
              </div>
              <div className="text-muted" style={{ fontSize: 11.5 }}>
                Created by: {order.createdByName}
              </div>
            </div>
          </div>

          <div className="po-meta-grid">
            <div>
              <div className="po-meta-label">Supplier</div>
              <div style={{ fontWeight: 600 }}>{order.supplierName}</div>
              <div className="mono text-subtle">{order.supplierPhone}</div>
              {order.supplierEmail && <div className="text-muted">{order.supplierEmail}</div>}
              {order.supplierAddress && <div className="text-muted">{order.supplierAddress}</div>}
            </div>
            <div>
              <div className="po-meta-label">Approval &amp; Quantities</div>
              <div>
                Ordered Qty: <span className="mono">{order.totalQuantityOrdered}</span>
              </div>
              <div>
                Received So Far: <span className="mono">{order.totalQuantityReceived}</span>
              </div>
              <div>
                Outstanding Qty: <span className="mono">{order.totalOutstandingQuantity}</span>
              </div>
              {order.approvedByName && (
                <div className="text-muted" style={{ marginTop: 4 }}>
                  Approved by {order.approvedByName} ({formatDateTime(order.approvedDate)})
                </div>
              )}
            </div>
          </div>

          {order.status === 'Cancelled' && (
            <AlertBanner tone="danger" title={`Cancelled by ${order.cancelledByName ?? 'Administrator'}`}>
              {order.cancellationReason} ({formatDateTime(order.cancelledDate)})
            </AlertBanner>
          )}

          <div className="table-wrap">
            <table className="data-table">
              <thead>
                <tr>
                  <th>Medicine</th>
                  <th>Form / Unit</th>
                  <th className="po-num-cell">Ordered</th>
                  <th className="po-num-cell">Received</th>
                  <th className="po-num-cell">Outstanding</th>
                  <th className="po-num-cell">Unit Cost</th>
                  <th className="po-num-cell">Line Total</th>
                </tr>
              </thead>
              <tbody>
                {order.lines.map((line) => (
                  <tr key={line.purchaseOrderDetailId}>
                    <td>
                      <div style={{ fontWeight: 600 }}>{line.medicineName}</div>
                      <div className="text-muted" style={{ fontSize: 11.5 }}>
                        {line.genericName} · {line.strength}
                      </div>
                    </td>
                    <td>
                      {line.dosageForm} / {line.unit}
                    </td>
                    <td className="mono po-num-cell">{line.quantityOrdered}</td>
                    <td className="mono po-num-cell">{line.quantityReceivedSoFar}</td>
                    <td className="mono po-num-cell">{line.outstandingQuantity}</td>
                    <td className="mono po-num-cell">{formatEtb(line.unitCost)}</td>
                    <td className="mono po-num-cell">{formatEtb(line.lineTotal)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <div className="po-summary-footer">
            <div className="text-muted" style={{ fontSize: 12 }}>
              Generated: {formatDateTime(order.printableGeneratedAtUtc)}
            </div>
            <div style={{ fontWeight: 700, fontSize: 15 }}>
              Estimated Order Total:{' '}
              <span className="mono" style={{ fontSize: 15 }}>
                {formatEtb(order.estimatedTotal)}
              </span>
            </div>
          </div>

          {order.receipts.length > 0 && (
            <div>
              <div className="po-meta-label" style={{ marginBottom: 6 }}>
                Linked Delivery Receipts ({order.receipts.length})
              </div>
              <div className="table-wrap">
                <table className="data-table">
                  <thead>
                    <tr>
                      <th>Receipt #</th>
                      <th>Supplier Invoice #</th>
                      <th>Receipt Date</th>
                      <th className="po-num-cell">Qty Received</th>
                    </tr>
                  </thead>
                  <tbody>
                    {order.receipts.map((rec) => (
                      <tr key={rec.stockReceiptId}>
                        <td className="mono">{rec.receiptNumber}</td>
                        <td className="mono">{rec.supplierInvoiceNumber ?? '—'}</td>
                        <td>{formatDateTime(rec.receiptDate)}</td>
                        <td className="mono po-num-cell">{rec.totalQuantityReceived}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          )}
        </div>
      )}
    </Modal>
  );
}
