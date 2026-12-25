import { useEffect, useState } from 'react';
import { AlertBanner, Button, Modal, TextAreaField } from '../../components/ui';
import type { PurchaseOrderSummaryDto } from '../../types/purchasing';

export interface CancelPurchaseOrderModalProps {
  order: PurchaseOrderSummaryDto | { purchaseOrderId: number; orderNumber: string } | null;
  loading?: boolean;
  onConfirm: (purchaseOrderId: number, cancellationReason: string) => Promise<void>;
  onClose: () => void;
}

export function CancelPurchaseOrderModal({
  order,
  loading = false,
  onConfirm,
  onClose,
}: CancelPurchaseOrderModalProps) {
  const [reason, setReason] = useState('');
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (order) {
      setReason('');
      setError(null);
    }
  }, [order]);

  if (!order) return null;

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    const trimmed = reason.trim();
    if (!trimmed) {
      setError('Cancellation reason is required.');
      return;
    }
    if (trimmed.length > 250) {
      setError('Cancellation reason cannot exceed 250 characters.');
      return;
    }
    setError(null);
    await onConfirm(order.purchaseOrderId, trimmed);
  };

  return (
    <Modal
      open={Boolean(order)}
      title={`Cancel Purchase Order ${order.orderNumber}`}
      onClose={onClose}
      footer={
        <>
          <Button variant="secondary" onClick={onClose} disabled={loading}>
            Keep Order
          </Button>
          <Button
            variant="danger"
            type="submit"
            form="cancel-po-form"
            disabled={loading}
          >
            {loading ? 'Cancelling...' : 'Confirm Cancellation'}
          </Button>
        </>
      }
    >
      <form id="cancel-po-form" className="form-stack" onSubmit={handleSubmit} noValidate>
        <AlertBanner tone="warning" title="Permanent workflow action">
          Once cancelled, this purchase order can no longer be edited, approved, or used to receive stock.
        </AlertBanner>
        <TextAreaField
          label="Cancellation Reason"
          placeholder="e.g., Supplier out of stock / order superseded"
          value={reason}
          onChange={(e) => {
            setReason(e.target.value);
            if (error) setError(null);
          }}
          error={error ?? undefined}
          maxLength={250}
          helperText={`${reason.trim().length}/250 characters`}
          required
        />
      </form>
    </Modal>
  );
}
