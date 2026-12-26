import { useState } from 'react';
import { ShieldCheck } from 'lucide-react';
import { AlertBanner, Badge, Button, InputField, Modal, TextAreaField } from '../../../components/ui';

interface DiscountApprovalModalProps {
  open: boolean;
  discountPercent: number;
  maxCashierDiscount: number;
  initialReason: string;
  submitting: boolean;
  error: string | null;
  onClose: () => void;
  onResetToLimit: () => void;
  onConfirm: (payload: {
    discountReason: string;
    approverUsername: string;
    approverPassword: string;
  }) => void;
}

export function DiscountApprovalModal({
  open,
  discountPercent,
  maxCashierDiscount,
  initialReason,
  submitting,
  error,
  onClose,
  onResetToLimit,
  onConfirm,
}: DiscountApprovalModalProps) {
  const [discountReason, setDiscountReason] = useState(initialReason);
  const [approverUsername, setApproverUsername] = useState('');
  const [approverPassword, setApproverPassword] = useState('');
  const [localError, setLocalError] = useState<string | null>(null);

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!discountReason.trim()) {
      setLocalError('A discount reason is required.');
      return;
    }
    if (!approverUsername.trim() || !approverPassword) {
      setLocalError('Pharmacist or Administrator username and password are required.');
      return;
    }
    setLocalError(null);
    onConfirm({
      discountReason: discountReason.trim(),
      approverUsername: approverUsername.trim(),
      approverPassword,
    });
  };

  const displayError = error ?? localError;

  return (
    <Modal
      open={open}
      title="Pharmacist / Administrator Discount Approval"
      onClose={onClose}
      footer={
        <>
          <Button variant="secondary" onClick={onResetToLimit} disabled={submitting}>
            Reset to {maxCashierDiscount}%
          </Button>
          <Button variant="secondary" onClick={onClose} disabled={submitting}>
            Cancel
          </Button>
          <Button type="submit" form="discount-approval-form" disabled={submitting}>
            <ShieldCheck size={16} />
            {submitting ? 'Verifying & Completing Sale...' : 'Approve & Complete Sale'}
          </Button>
        </>
      }
    >
      <form
        id="discount-approval-form"
        onSubmit={handleSubmit}
        style={{ display: 'flex', flexDirection: 'column', gap: 14 }}
      >
        <div>
          <Badge tone="warning">Supervisor Approval Required</Badge>
        </div>

        <AlertBanner tone="warning" title={`Discount Above Cashier Limit (${maxCashierDiscount}%)`}>
          Requested discount (<span className="mono">{discountPercent}%</span>) exceeds the cashier
          limit (<span className="mono">{maxCashierDiscount}%</span>). A Pharmacist or Administrator
          must authorize this sale and record a reason.
        </AlertBanner>

        {displayError && (
          <AlertBanner tone="danger" title="Approval Failed">
            {displayError}
          </AlertBanner>
        )}

        <TextAreaField
          label="Discount Reason *"
          placeholder="Explain why this discount is being granted..."
          value={discountReason}
          onChange={(e) => setDiscountReason(e.target.value)}
          rows={2}
          required
        />

        <InputField
          label="Approver Username *"
          placeholder="Pharmacist or Administrator username"
          value={approverUsername}
          onChange={(e) => setApproverUsername(e.target.value)}
          autoComplete="off"
          required
        />

        <InputField
          label="Approver Password *"
          type="password"
          placeholder="Enter approver password"
          value={approverPassword}
          onChange={(e) => setApproverPassword(e.target.value)}
          autoComplete="new-password"
          required
        />
      </form>
    </Modal>
  );
}
