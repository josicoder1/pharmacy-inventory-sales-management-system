import { useEffect, useState } from 'react';
import { Search } from 'lucide-react';
import { ApiError } from '../../../api/client';
import {
  AlertBanner,
  Badge,
  Button,
  InputField,
  Modal,
  TextAreaField,
  useToast,
} from '../../../components/ui';
import { salesApi } from '../salesApi';
import type { ReturnResponse, ReturnableSale } from '../salesTypes';
import { formatDateTime, formatEtb } from '../salesUtils';

interface ReturnSaleModalProps {
  open: boolean;
  initialReceiptNumber?: string;
  onClose: () => void;
  onReturned: () => void;
}

interface LineSelection {
  quantityReturned: number;
  isUnopenedConfirmed: boolean;
}

export function ReturnSaleModal({
  open,
  initialReceiptNumber = '',
  onClose,
  onReturned,
}: ReturnSaleModalProps) {
  const { showToast } = useToast();

  const [receiptQuery, setReceiptQuery] = useState(initialReceiptNumber);
  const [returnable, setReturnable] = useState<ReturnableSale | null>(null);
  const [lookupLoading, setLookupLoading] = useState(false);
  const [lookupError, setLookupError] = useState<string | null>(null);

  const [selections, setSelections] = useState<Record<number, LineSelection>>({});
  const [returnReason, setReturnReason] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [submitError, setSubmitError] = useState<string | null>(null);
  const [completedReturn, setCompletedReturn] = useState<ReturnResponse | null>(null);

  const lookupReceipt = async (receiptNo: string) => {
    if (!receiptNo.trim()) {
      setLookupError('Enter a receipt number to look up returnable items.');
      return;
    }

    setLookupLoading(true);
    setLookupError(null);
    setSubmitError(null);
    setCompletedReturn(null);

    try {
      const data = await salesApi.getReturnableByReceipt(receiptNo);
      setReturnable(data);
      const initial: Record<number, LineSelection> = {};
      for (const item of data.items) {
        initial[item.saleDetailId] = { quantityReturned: 0, isUnopenedConfirmed: false };
      }
      setSelections(initial);
    } catch (err) {
      setReturnable(null);
      setLookupError(
        err instanceof ApiError ? err.message : 'Unable to find sale by receipt number.',
      );
    } finally {
      setLookupLoading(false);
    }
  };

  useEffect(() => {
    if (!open) return;
    setCompletedReturn(null);
    setReturnReason('');
    setSubmitError(null);
    setLookupError(null);
    setReceiptQuery(initialReceiptNumber);
    if (initialReceiptNumber.trim()) {
      void lookupReceipt(initialReceiptNumber);
    } else {
      setReturnable(null);
      setSelections({});
    }
  }, [open, initialReceiptNumber]);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!returnable) return;

    const selectedItems = returnable.items
      .map((item) => ({
        item,
        sel: selections[item.saleDetailId] ?? { quantityReturned: 0, isUnopenedConfirmed: false },
      }))
      .filter((x) => x.sel.quantityReturned > 0);

    if (selectedItems.length === 0) {
      setSubmitError('Select a return quantity of at least 1 for at least one item.');
      return;
    }

    for (const { item, sel } of selectedItems) {
      if (sel.quantityReturned > item.returnableQty) {
        setSubmitError(
          `Return quantity for ${item.medicineName} cannot exceed ${item.returnableQty}.`,
        );
        return;
      }
      if (!sel.isUnopenedConfirmed) {
        setSubmitError(
          `Confirm unopened packaging for ${item.medicineName} before processing the return.`,
        );
        return;
      }
    }

    if (!returnReason.trim()) {
      setSubmitError('A return reason is required.');
      return;
    }

    setSubmitting(true);
    setSubmitError(null);
    try {
      const res = await salesApi.createReturn({
        saleId: returnable.saleId,
        returnReason: returnReason.trim(),
        items: selectedItems.map(({ item, sel }) => ({
          saleDetailId: item.saleDetailId,
          quantityReturned: sel.quantityReturned,
          isUnopenedConfirmed: sel.isUnopenedConfirmed,
        })),
      });
      setCompletedReturn(res);
      showToast(`Return ${res.returnNumber} processed (${formatEtb(res.totalRefund)}).`, 'success');
      onReturned();
    } catch (err) {
      setSubmitError(err instanceof ApiError ? err.message : 'Unable to process customer return.');
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <Modal
      open={open}
      title="7-Day Customer Return"
      size="lg"
      onClose={onClose}
      footer={
        completedReturn ? (
          <Button variant="primary" onClick={onClose}>
            Done
          </Button>
        ) : (
          <>
            <Button variant="secondary" onClick={onClose} disabled={submitting}>
              Close
            </Button>
            {returnable?.isEligible && (
              <Button type="submit" form="customer-return-form" disabled={submitting}>
                {submitting ? 'Processing Return...' : 'Process Return'}
              </Button>
            )}
          </>
        )
      }
    >
      <div style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
        {!completedReturn && (
          <form
            onSubmit={(e) => {
              e.preventDefault();
              void lookupReceipt(receiptQuery);
            }}
            style={{ display: 'flex', gap: 8, alignItems: 'flex-end' }}
          >
            <div style={{ flex: 1 }}>
              <InputField
                label="Receipt Number"
                placeholder="Enter receipt number (e.g. PC-...)"
                value={receiptQuery}
                onChange={(e) => setReceiptQuery(e.target.value)}
              />
            </div>
            <Button type="submit" variant="secondary" disabled={lookupLoading}>
              <Search size={15} />
              {lookupLoading ? 'Looking up...' : 'Find Sale'}
            </Button>
          </form>
        )}

        {lookupError && (
          <AlertBanner tone="danger" title="Lookup Failed">
            {lookupError}
          </AlertBanner>
        )}

        {completedReturn ? (
          <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
            <AlertBanner tone="success" title={`Return Recorded · ${completedReturn.returnNumber}`}>
              Total Refund: <span className="mono">{formatEtb(completedReturn.totalRefund)}</span> ·
              Unexpired units were restocked to their original batches; expired units were recorded
              as write-offs without restocking.
            </AlertBanner>

            <div className="table-wrap">
              <table className="data-table">
                <thead>
                  <tr>
                    <th>Medicine</th>
                    <th>Batch</th>
                    <th>Returned</th>
                    <th>Restocked</th>
                    <th>Write-Off (Expired)</th>
                    <th>Refund</th>
                  </tr>
                </thead>
                <tbody>
                  {completedReturn.details.map((d) => (
                    <tr key={d.returnDetailId}>
                      <td>{d.medicineName}</td>
                      <td className="mono">{d.batchNumber}</td>
                      <td className="mono">{d.quantityReturned}</td>
                      <td className="mono">{d.restockedQuantity}</td>
                      <td className="mono">{d.writeOffQuantity}</td>
                      <td className="mono">{formatEtb(d.refundAmount)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        ) : returnable ? (
          <form
            id="customer-return-form"
            onSubmit={handleSubmit}
            style={{ display: 'flex', flexDirection: 'column', gap: 14 }}
          >
            <div className="sales-detail-grid" style={{ marginBottom: 0 }}>
              <div>
                <span className="text-muted">Receipt #: </span>
                <span className="mono">{returnable.receiptNumber}</span>
              </div>
              <div>
                <span className="text-muted">Eligibility: </span>
                <Badge tone={returnable.isEligible ? 'success' : 'danger'}>
                  {returnable.isEligible ? 'Eligible (Within 7 Days)' : 'Ineligible'}
                </Badge>
              </div>
              <div>
                <span className="text-muted">Sale Date: </span>
                <span>{formatDateTime(returnable.saleDate)}</span>
              </div>
              <div>
                <span className="text-muted">Status: </span>
                <span>{returnable.status}</span>
              </div>
            </div>

            {!returnable.isEligible && returnable.eligibilityReason && (
              <AlertBanner tone="danger" title="Return Not Allowed">
                {returnable.eligibilityReason}
              </AlertBanner>
            )}

            {submitError && (
              <AlertBanner tone="danger" title="Return Error">
                {submitError}
              </AlertBanner>
            )}

            <div style={{ display: 'grid', gap: 10 }}>
              {returnable.items.map((item) => {
                const sel = selections[item.saleDetailId] ?? {
                  quantityReturned: 0,
                  isUnopenedConfirmed: false,
                };
                const disabled = !returnable.isEligible || item.returnableQty <= 0;

                return (
                  <div key={item.saleDetailId} className="sales-return-line">
                    <div style={{ display: 'flex', justifyContent: 'space-between', gap: 8 }}>
                      <div>
                        <div style={{ fontWeight: 600 }}>
                          {item.medicineName} ({item.strength} · {item.dosageForm})
                        </div>
                        <div className="sales-medicine-sub">
                          Original Price: <span className="mono">{formatEtb(item.unitPrice)}</span>{' '}
                          · Sold: <span className="mono">{item.soldQty}</span> · Already Returned:{' '}
                          <span className="mono">{item.alreadyReturnedQty}</span> · Returnable:{' '}
                          <span className="mono">{item.returnableQty}</span>
                        </div>
                      </div>
                    </div>

                    <div
                      style={{
                        display: 'flex',
                        alignItems: 'center',
                        justifyContent: 'space-between',
                        gap: 12,
                        flexWrap: 'wrap',
                      }}
                    >
                      <div style={{ width: 140 }}>
                        <InputField
                          label="Return Qty"
                          type="number"
                          min={0}
                          max={item.returnableQty}
                          disabled={disabled}
                          value={sel.quantityReturned}
                          onChange={(e) => {
                            const val = Math.max(
                              0,
                              Math.min(
                                item.returnableQty,
                                Number.parseInt(e.target.value || '0', 10) || 0,
                              ),
                            );
                            setSelections((prev) => ({
                              ...prev,
                              [item.saleDetailId]: { ...sel, quantityReturned: val },
                            }));
                          }}
                        />
                      </div>

                      <label className="sales-checkbox-row">
                        <input
                          type="checkbox"
                          disabled={disabled || sel.quantityReturned <= 0}
                          checked={sel.isUnopenedConfirmed}
                          onChange={(e) =>
                            setSelections((prev) => ({
                              ...prev,
                              [item.saleDetailId]: {
                                ...sel,
                                isUnopenedConfirmed: e.target.checked,
                              },
                            }))
                          }
                        />
                        Unopened & intact packaging confirmed
                      </label>
                    </div>
                  </div>
                );
              })}
            </div>

            {returnable.isEligible && (
              <TextAreaField
                label="Return Reason *"
                placeholder="Explain why the customer is returning these items..."
                value={returnReason}
                onChange={(e) => setReturnReason(e.target.value)}
                rows={2}
                required
              />
            )}
          </form>
        ) : null}
      </div>
    </Modal>
  );
}
