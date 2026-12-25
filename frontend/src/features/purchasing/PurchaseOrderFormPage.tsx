import { useCallback, useEffect, useMemo, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { ArrowLeft, Plus, Save, Sparkles, Trash2 } from 'lucide-react';
import { ApiError } from '../../api/client';
import {
  AlertBanner,
  Badge,
  Button,
  EmptyState,
  SelectField,
  useToast,
} from '../../components/ui';
import type {
  MedicineOption,
  PurchaseOrderDetailDto,
  SuggestedReorderItemDto,
  SupplierOption,
} from '../../types/purchasing';
import { purchasingApi } from './purchasingApi';
import { formatEtb, poStatusBadgeTone } from './purchasingUtils';
import './purchasing.css';

interface DraftLineState {
  key: string;
  medicineId: string;
  quantityOrdered: string;
  unitCost: string;
}

let lineSeq = 1;
function createEmptyLine(): DraftLineState {
  return {
    key: `po-line-${lineSeq++}`,
    medicineId: '',
    quantityOrdered: '1',
    unitCost: '',
  };
}

export function PurchaseOrderFormPage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { showToast } = useToast();

  const editId = id ? Number(id) : null;
  const isEdit = Boolean(editId && Number.isFinite(editId));

  const [suppliers, setSuppliers] = useState<SupplierOption[]>([]);
  const [medicines, setMedicines] = useState<MedicineOption[]>([]);
  const [suggestedMap, setSuggestedMap] = useState<Record<number, SuggestedReorderItemDto>>({});
  const [existingPo, setExistingPo] = useState<PurchaseOrderDetailDto | null>(null);

  const [supplierId, setSupplierId] = useState('');
  const [lines, setLines] = useState<DraftLineState[]>(() => [createEmptyLine()]);
  const [loading, setLoading] = useState(true);
  const [autoFilling, setAutoFilling] = useState(false);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const loadInitialData = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const [supList, medList, poDetail] = await Promise.all([
        purchasingApi.getActiveSuppliers(),
        purchasingApi.getMedicines(),
        isEdit && editId ? purchasingApi.getPurchaseOrderById(editId) : Promise.resolve(null),
      ]);

      setSuppliers(supList);
      setMedicines(medList.filter((m) => m.isActive));

      if (poDetail) {
        setExistingPo(poDetail);
        setSupplierId(String(poDetail.supplierId));
        setLines(
          poDetail.lines.map((line) => ({
            key: `po-existing-${line.purchaseOrderDetailId}`,
            medicineId: String(line.medicineId),
            quantityOrdered: String(line.quantityOrdered),
            unitCost: line.unitCost !== null ? String(line.unitCost) : '',
          })),
        );
      }
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Unable to load purchase order form data.');
    } finally {
      setLoading(false);
    }
  }, [editId, isEdit]);

  useEffect(() => {
    void loadInitialData();
  }, [loadInitialData]);

  const isLockedNonDraft = Boolean(existingPo && existingPo.status !== 'Draft');

  const estimatedTotal = useMemo(() => {
    return lines.reduce((sum, line) => {
      const qty = Number(line.quantityOrdered);
      const cost = Number(line.unitCost);
      if (Number.isFinite(qty) && qty > 0 && line.unitCost.trim() !== '' && Number.isFinite(cost) && cost > 0) {
        return sum + qty * cost;
      }
      return sum;
    }, 0);
  }, [lines]);

  const totalUnits = useMemo(() => {
    return lines.reduce((sum, line) => {
      const qty = Number(line.quantityOrdered);
      return Number.isInteger(qty) && qty > 0 ? sum + qty : sum;
    }, 0);
  }, [lines]);

  const selectedMedicineCounts = useMemo(() => {
    const counts = new Map<string, number>();
    lines.forEach((line) => {
      if (line.medicineId) {
        counts.set(line.medicineId, (counts.get(line.medicineId) ?? 0) + 1);
      }
    });
    return counts;
  }, [lines]);

  const handleAutoFillLowStock = async () => {
    setAutoFilling(true);
    setError(null);
    try {
      const suggested = await purchasingApi.getSuggestedReorder();
      const mapUpdate: Record<number, SuggestedReorderItemDto> = {};
      suggested.forEach((item) => {
        mapUpdate[item.medicineId] = item;
      });
      setSuggestedMap((prev) => ({ ...prev, ...mapUpdate }));

      if (suggested.length === 0) {
        showToast('All active medicines are currently above reorder level.', 'info');
        return;
      }

      const existingIds = new Set(lines.map((l) => l.medicineId).filter(Boolean));
      const newItems = suggested.filter((item) => !existingIds.has(String(item.medicineId)));

      if (newItems.length === 0) {
        showToast('All low-stock medicines are already listed on this draft.', 'info');
        return;
      }

      const addedLines: DraftLineState[] = newItems.map((item) => ({
        key: `po-auto-${lineSeq++}`,
        medicineId: String(item.medicineId),
        quantityOrdered: String(item.suggestedQuantity),
        unitCost: item.lastUnitCost !== null ? String(item.lastUnitCost) : '',
      }));

      setLines((prev) => {
        const nonBlank = prev.filter((l) => l.medicineId !== '');
        return [...nonBlank, ...addedLines];
      });

      showToast(
        `Added ${addedLines.length} low-stock item${addedLines.length === 1 ? '' : 's'} with suggested reorder quantities.`,
        'success',
      );
    } catch (err) {
      showToast(
        err instanceof ApiError ? err.message : 'Unable to fetch suggested reorder items.',
        'error',
      );
    } finally {
      setAutoFilling(false);
    }
  };

  const updateLine = (key: string, patch: Partial<DraftLineState>) => {
    setLines((prev) => prev.map((line) => (line.key === key ? { ...line, ...patch } : line)));
  };

  const removeLine = (key: string) => {
    setLines((prev) => (prev.length <= 1 ? prev : prev.filter((line) => line.key !== key)));
  };

  const validateAndBuildPayload = () => {
    const parsedSupplierId = Number(supplierId);
    if (!Number.isInteger(parsedSupplierId) || parsedSupplierId < 1) {
      throw new Error('Please select an active supplier.');
    }

    if (lines.length === 0) {
      throw new Error('At least one medicine line is required.');
    }

    const seenMedicineIds = new Set<number>();
    const payloadLines = lines.map((line, idx) => {
      const rowNum = idx + 1;
      const parsedMedId = Number(line.medicineId);
      if (!Number.isInteger(parsedMedId) || parsedMedId < 1) {
        throw new Error(`Line ${rowNum}: please select a medicine.`);
      }
      if (seenMedicineIds.has(parsedMedId)) {
        throw new Error(`Line ${rowNum}: duplicate medicines are not allowed in a single purchase order.`);
      }
      seenMedicineIds.add(parsedMedId);

      const qty = Number(line.quantityOrdered);
      if (!Number.isInteger(qty) || qty < 1) {
        throw new Error(`Line ${rowNum}: quantity ordered must be a whole number of at least 1.`);
      }

      let parsedCost: number | null = null;
      if (line.unitCost.trim() !== '') {
        parsedCost = Number(line.unitCost);
        if (!Number.isFinite(parsedCost) || parsedCost <= 0) {
          throw new Error(`Line ${rowNum}: unit cost must be greater than 0.`);
        }
      }

      return {
        medicineId: parsedMedId,
        quantityOrdered: qty,
        unitCost: parsedCost,
      };
    });

    return {
      supplierId: parsedSupplierId,
      lines: payloadLines,
    };
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (isLockedNonDraft) return;

    setError(null);
    let payload;
    try {
      payload = validateAndBuildPayload();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Please check purchase order inputs.');
      return;
    }

    setSaving(true);
    try {
      if (isEdit && editId) {
        const updated = await purchasingApi.updatePurchaseOrder(editId, payload);
        showToast(`Draft purchase order ${updated.orderNumber} updated.`, 'success');
      } else {
        const created = await purchasingApi.createPurchaseOrder(payload);
        showToast(`Draft purchase order ${created.orderNumber} created.`, 'success');
      }
      navigate('/purchase-orders');
    } catch (err) {
      const msg = err instanceof ApiError ? err.message : 'Failed to save purchase order.';
      setError(msg);
      showToast(msg, 'error');
    } finally {
      setSaving(false);
    }
  };

  if (loading) {
    return (
      <div className="card">
        <div className="empty-state">Loading purchase order workspace...</div>
      </div>
    );
  }

  return (
    <div className="form-stack">
      <div className="card-header" style={{ marginBottom: 0 }}>
        <div>
          <div className="po-action-row">
            <Button variant="secondary" size="sm" onClick={() => navigate('/purchase-orders')}>
              <ArrowLeft size={14} /> Back to Purchase Orders
            </Button>
            {existingPo && (
              <Badge tone={poStatusBadgeTone(existingPo.status)}>{existingPo.status}</Badge>
            )}
          </div>
          <h2 className="page-title" style={{ marginTop: 10 }}>
            {isEdit
              ? `Edit Draft Purchase Order ${existingPo?.orderNumber ?? ''}`
              : 'New Draft Purchase Order'}
          </h2>
          <p className="text-muted">
            Select an active supplier and add medicines manually or via Auto-Fill Low-Stock Items.
          </p>
        </div>

        <Button
          variant="tint"
          onClick={() => void handleAutoFillLowStock()}
          disabled={autoFilling || isLockedNonDraft}
        >
          <Sparkles size={15} />
          {autoFilling ? 'Checking Stock...' : 'Auto-Fill Low-Stock Items'}
        </Button>
      </div>

      {isLockedNonDraft && existingPo && (
        <AlertBanner tone="warning" title="Order locked (BR-16)">
          Purchase order {existingPo.orderNumber} has status &ldquo;{existingPo.status}&rdquo;. Only Draft purchase orders can be edited.
        </AlertBanner>
      )}

      {error && (
        <AlertBanner tone="danger" title="Validation Error">
          {error}
        </AlertBanner>
      )}

      <form className="card form-stack" onSubmit={handleSubmit} noValidate>
        <div className="filter-grid">
          <SelectField
            label="Supplier"
            value={supplierId}
            onChange={(e) => setSupplierId(e.target.value)}
            disabled={isLockedNonDraft}
            required
          >
            <option value="">Select active supplier...</option>
            {suppliers.map((sup) => (
              <option key={sup.supplierId} value={sup.supplierId}>
                {sup.supplierName} ({sup.phoneNumber})
              </option>
            ))}
          </SelectField>

          <div className="field">
            <span className="field-label">Order Summary</span>
            <div
              style={{
                height: 38,
                display: 'flex',
                alignItems: 'center',
                gap: 16,
                padding: '0 12px',
                borderRadius: 'var(--radius-md)',
                background: 'var(--color-surface-subtle)',
                border: '1px solid var(--color-border)',
              }}
            >
              <span>
                Lines: <strong className="mono">{lines.length}</strong>
              </span>
              <span>
                Total Qty: <strong className="mono">{totalUnits}</strong>
              </span>
              <span>
                Est. Total: <strong className="mono">{formatEtb(estimatedTotal)}</strong>
              </span>
            </div>
          </div>
        </div>

        <div className="card-header" style={{ marginBottom: 4, marginTop: 6 }}>
          <h3 className="card-title">Order Line Items</h3>
          <Button
            type="button"
            variant="secondary"
            size="sm"
            disabled={isLockedNonDraft}
            onClick={() => setLines((prev) => [...prev, createEmptyLine()])}
          >
            <Plus size={14} /> Add Medicine Line
          </Button>
        </div>

        {medicines.length === 0 ? (
          <EmptyState
            title="No active medicines found"
            description="Activate or create medicines before adding purchase order lines."
          />
        ) : (
          <div className="table-wrap">
            <table className="data-table">
              <thead>
                <tr>
                  <th style={{ minWidth: 260 }}>Medicine</th>
                  <th style={{ width: 130 }}>Qty Ordered</th>
                  <th style={{ width: 150 }}>Est. Unit Cost (ETB)</th>
                  <th className="po-num-cell" style={{ width: 150 }}>Line Total</th>
                  <th style={{ width: 70 }}>Remove</th>
                </tr>
              </thead>
              <tbody>
                {lines.map((line) => {
                  const medIdNum = Number(line.medicineId);
                  const suggestion = medIdNum ? suggestedMap[medIdNum] : undefined;
                  const isDup =
                    line.medicineId !== '' && (selectedMedicineCounts.get(line.medicineId) ?? 0) > 1;
                  const qtyNum = Number(line.quantityOrdered);
                  const costNum = Number(line.unitCost);
                  const lineTotal =
                    Number.isFinite(qtyNum) &&
                    qtyNum > 0 &&
                    line.unitCost.trim() !== '' &&
                    Number.isFinite(costNum) &&
                    costNum > 0
                      ? qtyNum * costNum
                      : null;

                  return (
                    <tr key={line.key}>
                      <td>
                        <select
                          aria-label="Medicine"
                          className={`field-select ${isDup ? 'field-input-error' : ''}`}
                          value={line.medicineId}
                          disabled={isLockedNonDraft}
                          onChange={(e) => updateLine(line.key, { medicineId: e.target.value })}
                          required
                        >
                          <option value="">Select medicine...</option>
                          {medicines.map((med) => (
                            <option key={med.medicineId} value={med.medicineId}>
                              {med.medicineName} ({med.strength}, {med.dosageForm}) · {med.unit}
                            </option>
                          ))}
                        </select>
                        {isDup && (
                          <div className="field-error" style={{ marginTop: 4 }}>
                            Duplicate medicine selected
                          </div>
                        )}
                        {suggestion && (
                          <div className="text-muted" style={{ fontSize: 11.5, marginTop: 4 }}>
                            Stock: <span className="mono">{suggestion.availableQuantity}</span> / Reorder{' '}
                            <span className="mono">{suggestion.reorderLevel}</span> · Suggested:{' '}
                            <span className="mono">{suggestion.suggestedQuantity}</span>
                          </div>
                        )}
                      </td>
                      <td>
                        <input
                          type="number"
                          min={1}
                          step={1}
                          aria-label="Quantity Ordered"
                          className="field-input mono po-line-table-input"
                          value={line.quantityOrdered}
                          disabled={isLockedNonDraft}
                          onChange={(e) => updateLine(line.key, { quantityOrdered: e.target.value })}
                          required
                        />
                      </td>
                      <td>
                        <input
                          type="number"
                          min="0.01"
                          step="0.01"
                          placeholder="Optional"
                          aria-label="Unit Cost"
                          className="field-input mono po-line-table-input"
                          value={line.unitCost}
                          disabled={isLockedNonDraft}
                          onChange={(e) => updateLine(line.key, { unitCost: e.target.value })}
                        />
                      </td>
                      <td className="mono po-num-cell">{formatEtb(lineTotal)}</td>
                      <td>
                        <Button
                          type="button"
                          variant="ghost"
                          size="sm"
                          disabled={lines.length <= 1 || isLockedNonDraft}
                          onClick={() => removeLine(line.key)}
                          aria-label="Remove line"
                        >
                          <Trash2 size={14} color="var(--color-error)" />
                        </Button>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        )}

        <div className="po-summary-footer">
          <div className="text-muted">
            Saved orders start as <Badge tone="neutral">Draft</Badge> and require Administrator approval before receiving stock.
          </div>
          <div className="po-action-row">
            <Button
              type="button"
              variant="secondary"
              onClick={() => navigate('/purchase-orders')}
            >
              Cancel
            </Button>
            <Button type="submit" variant="primary" disabled={saving || isLockedNonDraft}>
              <Save size={15} />
              {saving ? 'Saving...' : isEdit ? 'Update Draft PO' : 'Save Draft PO'}
            </Button>
          </div>
        </div>
      </form>
    </div>
  );
}
