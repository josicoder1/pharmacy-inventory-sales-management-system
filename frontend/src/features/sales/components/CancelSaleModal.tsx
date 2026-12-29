import { useState } from 'react';
import { ApiError } from '../../../api/client';
import { AlertBanner, Button, Modal, TextAreaField, useToast } from '../../../components/ui';
import { salesApi } from '../salesApi';
import type { SaleSummary } from '../salesTypes';

interface CancelSaleModalProps {
  sale: SaleSummary | null;
  onClose: () => void;
  onCancelled: () => void;
}

export function CancelSaleModal({ sale, onClose, onCancelled }: CancelSaleModalProps) {
  const { showToast } = useToast();
  const [reason, setReason] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!sale) return;
    if (!reason.trim()) {
      setError('A cancellation reason is required.');
      return;
    }

    setSubmitting(true);
    setError(null);
    try {
      const res = await salesApi.cancelSale(sale.saleId, {
        cancellationReason: reason.trim(),
      });
      showToast(
        `Sale ${res.receiptNumber} cancelled. Restored ${res.restoredTotalQuantity} unit(s).`,
        'success',
      );
      setReason('');
      onCancelled();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Unable to cancel sale.');
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <Modal
      open={sale !== null}
      title={sale ? `Cancel Sale · ${sale.receiptNumber}` : 'Cancel Sale'}
      onClose={onClose}
      footer={
        <>
          <Button variant="secondary" onClick={onClose} disabled={submitting}>
            Keep Sale
          </Button>
          <Button type="submit" form="cancel-sale-form" variant="danger" disabled={submitting}>
            {submitting ? 'Cancelling...' : 'Confirm Cancellation'}
          </Button>
        </>
      }
    >
      <form
        id="cancel-sale-form"
        onSubmit={handleSubmit}
        style={{ display: 'flex', flexDirection: 'column', gap: 14 }}
      >
        <AlertBanner tone="warning" title="Same-Day Cancellation">
          Cancelling restores allocated quantities back to their original batches and records an
          audit entry. Only same-day completed sales without returns can be cancelled.
        </AlertBanner>

        {error && (
          <AlertBanner tone="danger" title="Cancellation Rejected">
            {error}
          </AlertBanner>
        )}

        <TextAreaField
          label="Cancellation Reason *"
          placeholder="Enter why this sale is being cancelled..."
          value={reason}
          onChange={(e) => setReason(e.target.value)}
          rows={3}
          required
        />
      </form>
    </Modal>
  );
}
