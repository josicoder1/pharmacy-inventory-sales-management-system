import { useCallback, useEffect, useMemo, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import {
  CheckCircle2,
  ClipboardCheck,
  Eye,
  PackagePlus,
  Plus,
  RotateCcw,
  Split,
  Trash2,
  Truck,
} from 'lucide-react';
import { ApiError } from '../../api/client';
import {
  AlertBanner,
  Badge,
  Button,
  DataTable,
  EmptyState,
  InputField,
  Modal,
  SelectField,
  StatCard,
  useToast,
  type Column,
} from '../../components/ui';
import type {
  MedicineOption,
  PurchaseOrderDetailDto,
  StockReceiptDetailDto,
  StockReceiptLineRequest,
  StockReceiptSummaryDto,
  SupplierOption,
} from '../../types/purchasing';
import { purchasingApi } from './purchasingApi';
import {
  formatDateOnly,
  formatDateTime,
  formatEtb,
  isStrictlyFutureDate,
  poStatusBadgeTone,
  tomorrowIsoDate,
} from './purchasingUtils';
import './purchasing.css';

type WorkspaceTab = 'record' | 'history';
type DeliveryMode = 'po' | 'direct';

interface DirectBatchRow {
  key: string;
  medicineId: string;
  batchNumber: string;
  expiryDate: string;
  quantityReceived: string;
  costPrice: string;
}

interface PoBatchRow {
  key: string;
  purchaseOrderDetailId: number;
  medicineId: number;
  medicineLabel: string;
  dosageMeta: string;
  orderedQty: number;
  receivedSoFar: number;
  outstandingQty: number;
  batchNumber: string;
  expiryDate: string;
  quantityReceived: string;
  costPrice: string;
}

let rowSeq = 1;

function createDirectRow(): DirectBatchRow {
  return {
    key: `dir-${rowSeq++}`,
    medicineId: '',
    batchNumber: '',
    expiryDate: '',
    quantityReceived: '1',
    costPrice: '',
  };
}

function buildRowsFromPo(po: PurchaseOrderDetailDto): PoBatchRow[] {
  return po.lines
    .filter((line) => line.outstandingQuantity > 0)
    .map((line) => ({
      key: `po-recv-${line.purchaseOrderDetailId}-${rowSeq++}`,
      purchaseOrderDetailId: line.purchaseOrderDetailId,
      medicineId: line.medicineId,
      medicineLabel: `${line.medicineName} (${line.strength})`,
      dosageMeta: `${line.genericName} · ${line.dosageForm} / ${line.unit}`,
      orderedQty: line.quantityOrdered,
      receivedSoFar: line.quantityReceivedSoFar,
      outstandingQty: line.outstandingQuantity,
      batchNumber: '',
      expiryDate: '',
      quantityReceived: String(line.outstandingQuantity),
      costPrice: line.unitCost !== null ? String(line.unitCost) : '',
    }));
}

export function ReceiveStockPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const { showToast } = useToast();

  const initialPoParam = searchParams.get('poId') ?? '';

  const [activeTab, setActiveTab] = useState<WorkspaceTab>('record');
  const [mode, setMode] = useState<DeliveryMode>(() => (initialPoParam ? 'po' : 'direct'));

  const [suppliers, setSuppliers] = useState<SupplierOption[]>([]);
  const [allSuppliers, setAllSuppliers] = useState<SupplierOption[]>([]);
  const [medicines, setMedicines] = useState<MedicineOption[]>([]);
  const [receivablePos, setReceivablePos] = useState<PurchaseOrderDetailDto[]>([]);
  const [loadingMaster, setLoadingMaster] = useState(true);

  // Delivery form state
  const [selectedPoId, setSelectedPoId] = useState(initialPoParam);
  const [directSupplierId, setDirectSupplierId] = useState('');
  const [supplierInvoiceNumber, setSupplierInvoiceNumber] = useState('');
  const [notes, setNotes] = useState('');
  const [directRows, setDirectRows] = useState<DirectBatchRow[]>(() => [createDirectRow()]);
  const [poRows, setPoRows] = useState<PoBatchRow[]>([]);
  const [rowErrors, setRowErrors] = useState<Record<string, string>>({});
  const [formError, setFormError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  // History state
  const [historyRows, setHistoryRows] = useState<StockReceiptSummaryDto[]>([]);
  const [historyLoading, setHistoryLoading] = useState(false);
  const [historySupplier, setHistorySupplier] = useState('');
  const [historyFrom, setHistoryFrom] = useState('');
  const [historyTo, setHistoryTo] = useState('');
  const [detailReceipt, setDetailReceipt] = useState<StockReceiptDetailDto | null>(null);
  const [detailLoading, setDetailLoading] = useState(false);

  const selectedPo = useMemo(
    () => receivablePos.find((po) => String(po.purchaseOrderId) === selectedPoId) ?? null,
    [receivablePos, selectedPoId],
  );

  const loadMasterData = useCallback(async () => {
    setLoadingMaster(true);
    try {
      const [activeSups, supsAll, meds, pos] = await Promise.all([
        purchasingApi.getActiveSuppliers(),
        purchasingApi.getAllSuppliers(),
        purchasingApi.getMedicines(),
        purchasingApi.getReceivablePurchaseOrders(),
      ]);
      setSuppliers(activeSups);
      setAllSuppliers(supsAll);
      setMedicines(meds.filter((m) => m.isActive));
      setReceivablePos(pos);
    } catch (err) {
      setFormError(err instanceof ApiError ? err.message : 'Unable to load receiving data.');
    } finally {
      setLoadingMaster(false);
    }
  }, []);

  const loadHistory = useCallback(async () => {
    setHistoryLoading(true);
    try {
      const items = await purchasingApi.getStockReceipts({
        supplierId: historySupplier || undefined,
        fromDate: historyFrom || undefined,
        toDate: historyTo || undefined,
      });
      setHistoryRows(items);
    } catch (err) {
      showToast(err instanceof ApiError ? err.message : 'Unable to load delivery history.', 'error');
    } finally {
      setHistoryLoading(false);
    }
  }, [historyFrom, historySupplier, historyTo, showToast]);

  useEffect(() => {
    void loadMasterData();
  }, [loadMasterData]);

  useEffect(() => {
    if (activeTab === 'history') {
      void loadHistory();
    }
  }, [activeTab, loadHistory]);

  // Populate PO lines when selectedPoId or receivablePos changes
  useEffect(() => {
    if (mode !== 'po') return;
    if (!selectedPo) {
      setPoRows([]);
      return;
    }
    setPoRows(buildRowsFromPo(selectedPo));
    setRowErrors({});
    setFormError(null);
  }, [mode, selectedPo]);

  const switchMode = (nextMode: DeliveryMode) => {
    setMode(nextMode);
    setRowErrors({});
    setFormError(null);
    if (nextMode === 'direct' && searchParams.has('poId')) {
      setSearchParams({}, { replace: true });
    }
  };

  const handleSelectPo = (poIdValue: string) => {
    setSelectedPoId(poIdValue);
    if (poIdValue) {
      setSearchParams({ poId: poIdValue }, { replace: true });
    } else {
      setSearchParams({}, { replace: true });
    }
  };

  const splitPoBatchRow = (row: PoBatchRow) => {
    const newRow: PoBatchRow = {
      ...row,
      key: `po-split-${row.purchaseOrderDetailId}-${rowSeq++}`,
      batchNumber: '',
      expiryDate: '',
      quantityReceived: '0',
    };
    setPoRows((prev) => {
      const idx = prev.findIndex((r) => r.key === row.key);
      if (idx === -1) return [...prev, newRow];
      const next = [...prev];
      next.splice(idx + 1, 0, newRow);
      return next;
    });
  };

  const removePoSplitRow = (key: string, detailId: number) => {
    setPoRows((prev) => {
      const countForLine = prev.filter((r) => r.purchaseOrderDetailId === detailId).length;
      if (countForLine <= 1) return prev;
      return prev.filter((r) => r.key !== key);
    });
  };

  const poCumulativeByDetail = useMemo(() => {
    const totals = new Map<number, number>();
    poRows.forEach((row) => {
      const qty = Number(row.quantityReceived);
      if (Number.isFinite(qty) && qty > 0) {
        totals.set(
          row.purchaseOrderDetailId,
          (totals.get(row.purchaseOrderDetailId) ?? 0) + qty,
        );
      }
    });
    return totals;
  }, [poRows]);

  const receiptSummary = useMemo(() => {
    if (mode === 'direct') {
      return directRows.reduce(
        (acc, row) => {
          const qty = Number(row.quantityReceived);
          const cost = Number(row.costPrice);
          const validQty = Number.isInteger(qty) && qty > 0 ? qty : 0;
          const validCost = Number.isFinite(cost) && cost > 0 ? cost : 0;
          return {
            batches: acc.batches + (row.medicineId && validQty > 0 ? 1 : 0),
            units: acc.units + validQty,
            cost: acc.cost + validQty * validCost,
          };
        },
        { batches: 0, units: 0, cost: 0 },
      );
    }

    return poRows.reduce(
      (acc, row) => {
        const qty = Number(row.quantityReceived);
        const cost = Number(row.costPrice);
        const validQty = Number.isInteger(qty) && qty > 0 ? qty : 0;
        const validCost = Number.isFinite(cost) && cost > 0 ? cost : 0;
        return {
          batches: acc.batches + (validQty > 0 ? 1 : 0),
          units: acc.units + validQty,
          cost: acc.cost + validQty * validCost,
        };
      },
      { batches: 0, units: 0, cost: 0 },
    );
  }, [directRows, mode, poRows]);

  const validateAndBuildReceipt = () => {
    const errors: Record<string, string> = {};
    const seenBatches = new Set<string>();
    const invoice = supplierInvoiceNumber.trim() || null;
    const receiptNotes = notes.trim() || null;

    if (invoice && invoice.length > 50) {
      throw new Error('Supplier invoice number cannot exceed 50 characters.');
    }
    if (receiptNotes && receiptNotes.length > 250) {
      throw new Error('Notes cannot exceed 250 characters.');
    }

    if (mode === 'direct') {
      const supId = Number(directSupplierId);
      if (!Number.isInteger(supId) || supId < 1) {
        throw new Error('Please select an active supplier.');
      }

      if (directRows.length === 0) {
        throw new Error('Add at least one batch line to record this delivery.');
      }

      const lines: StockReceiptLineRequest[] = directRows.map((row) => {
        const medId = Number(row.medicineId);
        const batchNo = row.batchNumber.trim();
        const qty = Number(row.quantityReceived);
        const cost = Number(row.costPrice);

        if (!Number.isInteger(medId) || medId < 1) {
          errors[row.key] = 'Select a medicine.';
        } else if (!batchNo) {
          errors[row.key] = 'Batch number is required.';
        } else if (!row.expiryDate || !isStrictlyFutureDate(row.expiryDate)) {
          errors[row.key] = 'Expired medicine cannot be received';
        } else if (!Number.isInteger(qty) || qty < 1) {
          errors[row.key] = 'Quantity received must be at least 1.';
        } else if (!Number.isFinite(cost) || cost <= 0) {
          errors[row.key] = 'Cost price must be greater than 0.';
        } else {
          const dedupKey = `${medId}::${batchNo.toUpperCase()}`;
          if (seenBatches.has(dedupKey)) {
            errors[row.key] = 'Duplicate batch number for the same medicine.';
          }
          seenBatches.add(dedupKey);
        }

        return {
          medicineId: medId,
          batchNumber: batchNo,
          expiryDate: row.expiryDate,
          quantityReceived: qty,
          costPrice: cost,
        };
      });

      if (Object.keys(errors).length > 0) {
        setRowErrors(errors);
        throw new Error(Object.values(errors)[0]);
      }

      return {
        supplierId: supId,
        purchaseOrderId: null,
        supplierInvoiceNumber: invoice,
        notes: receiptNotes,
        lines,
      };
    }

    // PO-linked mode (US-23)
    if (!selectedPo) {
      throw new Error('Please select an Approved or Partially received purchase order.');
    }

    const activeRows = poRows.filter((row) => {
      const trimmed = row.quantityReceived.trim();
      return trimmed !== '' && Number(trimmed) !== 0;
    });

    if (activeRows.length === 0) {
      throw new Error('Enter a quantity greater than 0 on at least one purchase order line.');
    }

    const lineTotals = new Map<number, number>();
    const lines: StockReceiptLineRequest[] = activeRows.map((row) => {
      const batchNo = row.batchNumber.trim();
      const qty = Number(row.quantityReceived);
      const cost = Number(row.costPrice);

      if (!Number.isInteger(qty) || qty < 1) {
        errors[row.key] = 'Quantity received must be a whole number of at least 1.';
      } else {
        const nextTotal = (lineTotals.get(row.purchaseOrderDetailId) ?? 0) + qty;
        lineTotals.set(row.purchaseOrderDetailId, nextTotal);
        if (nextTotal > row.outstandingQty) {
          errors[row.key] = 'Receiving quantity exceeds outstanding order';
        } else if (!batchNo) {
          errors[row.key] = 'Batch number is required.';
        } else if (!row.expiryDate || !isStrictlyFutureDate(row.expiryDate)) {
          errors[row.key] = 'Expired medicine cannot be received';
        } else if (!Number.isFinite(cost) || cost <= 0) {
          errors[row.key] = 'Cost price must be greater than 0.';
        } else {
          const dedupKey = `${row.medicineId}::${batchNo.toUpperCase()}`;
          if (seenBatches.has(dedupKey)) {
            errors[row.key] = 'Duplicate batch number for the same medicine.';
          }
          seenBatches.add(dedupKey);
        }
      }

      return {
        purchaseOrderDetailId: row.purchaseOrderDetailId,
        medicineId: row.medicineId,
        batchNumber: batchNo,
        expiryDate: row.expiryDate,
        quantityReceived: qty,
        costPrice: cost,
      };
    });

    if (Object.keys(errors).length > 0) {
      setRowErrors(errors);
      throw new Error(Object.values(errors)[0]);
    }

    return {
      supplierId: selectedPo.supplierId,
      purchaseOrderId: selectedPo.purchaseOrderId,
      supplierInvoiceNumber: invoice,
      notes: receiptNotes,
      lines,
    };
  };

  const handleSubmitReceipt = async (e: React.FormEvent) => {
    e.preventDefault();
    setFormError(null);
    setRowErrors({});

    let payload;
    try {
      payload = validateAndBuildReceipt();
    } catch (err) {
      const msg = err instanceof Error ? err.message : 'Please fix receipt validation errors.';
      setFormError(msg);
      return;
    }

    setSubmitting(true);
    try {
      const created = await purchasingApi.createStockReceipt(payload);
      showToast(
        created.purchaseOrderStatus
          ? `Receipt ${created.receiptNumber} saved (${created.totalQuantityReceived} units). PO is now ${created.purchaseOrderStatus}.`
          : `Direct receipt ${created.receiptNumber} saved (${created.totalQuantityReceived} units).`,
        'success',
      );
      setDetailReceipt(created);
      setSupplierInvoiceNumber('');
      setNotes('');
      setDirectRows([createDirectRow()]);

      const refreshedPos = await purchasingApi.getReceivablePurchaseOrders();
      setReceivablePos(refreshedPos);
      if (selectedPoId && !refreshedPos.some((p) => String(p.purchaseOrderId) === selectedPoId)) {
        setSelectedPoId('');
        setSearchParams({}, { replace: true });
      }
      if (activeTab === 'history') {
        await loadHistory();
      }
    } catch (err) {
      const msg = err instanceof ApiError ? err.message : 'Failed to record stock receipt.';
      setFormError(msg);
      showToast(msg, 'error');
    } finally {
      setSubmitting(false);
    }
  };

  const handleViewReceiptDetail = async (id: number) => {
    setDetailLoading(true);
    try {
      const detail = await purchasingApi.getStockReceiptById(id);
      setDetailReceipt(detail);
    } catch (err) {
      showToast(err instanceof ApiError ? err.message : 'Failed to load stock receipt.', 'error');
    } finally {
      setDetailLoading(false);
    }
  };

  const historyColumns: Column<StockReceiptSummaryDto>[] = [
    {
      key: 'receiptNumber',
      header: 'Receipt #',
      render: (row) => (
        <button
          type="button"
          className="link-btn mono"
          style={{ whiteSpace: 'nowrap' }}
          onClick={() => void handleViewReceiptDetail(row.stockReceiptId)}
        >
          {row.receiptNumber}
        </button>
      ),
    },
    {
      key: 'receiptDate',
      header: 'Date',
      render: (row) => <span className="text-subtle" style={{ whiteSpace: 'nowrap', fontSize: 12 }}>{formatDateTime(row.receiptDate)}</span>,
    },
    {
      key: 'supplier',
      header: 'Supplier',
      render: (row) => (
        <div>
          <div style={{ fontWeight: 600 }}>{row.supplierName}</div>
          <div className="text-muted" style={{ fontSize: 11.5 }}>
            By {row.receivedByName}
          </div>
        </div>
      ),
    },
    {
      key: 'orderNumber',
      header: 'Source',
      render: (row) =>
        row.orderNumber ? (
          <Badge tone="info">{row.orderNumber}</Badge>
        ) : (
          <Badge tone="neutral">Direct</Badge>
        ),
    },
    {
      key: 'invoice',
      header: 'Invoice',
      render: (row) => <span className="mono" style={{ fontSize: 12 }}>{row.supplierInvoiceNumber ?? '—'}</span>,
    },
    {
      key: 'qty',
      header: 'Qty',
      className: 'po-num-cell',
      render: (row) => (
        <span className="mono" title={`${row.lineCount} batch${row.lineCount === 1 ? '' : 'es'}`}>
          {row.totalQuantityReceived} <span className="text-muted" style={{ fontSize: 11 }}>({row.lineCount}b)</span>
        </span>
      ),
    },
    {
      key: 'cost',
      header: 'Total Cost',
      className: 'po-num-cell',
      render: (row) => <span className="mono">{formatEtb(row.totalCost)}</span>,
    },
    {
      key: 'actions',
      header: 'Action',
      className: 'num-col',
      render: (row) => (
        <Button
          variant="ghost"
          size="sm"
          onClick={() => void handleViewReceiptDetail(row.stockReceiptId)}
        >
          <Eye size={14} /> View
        </Button>
      ),
    },
  ];

  const minExpiryDate = tomorrowIsoDate();

  return (
    <div className="form-stack">
      <div className="card-header" style={{ marginBottom: 0 }}>
        <div>
          <h2 className="page-title">Receive Stock &amp; Delivery History</h2>
          <p className="text-muted">
            Record supplier deliveries as tracked batches (FEFO expiry &gt; today) or against approved purchase orders.
          </p>
        </div>

        <div className="po-mode-toggle">
          <button
            type="button"
            className={`po-mode-btn ${activeTab === 'record' ? 'po-mode-btn-active' : ''}`}
            onClick={() => setActiveTab('record')}
          >
            Record Stock Delivery
          </button>
          <button
            type="button"
            className={`po-mode-btn ${activeTab === 'history' ? 'po-mode-btn-active' : ''}`}
            onClick={() => setActiveTab('history')}
          >
            Delivery History
          </button>
        </div>
      </div>

      {activeTab === 'record' ? (
        <form className="card form-stack" onSubmit={handleSubmitReceipt} noValidate>
          <div className="card-header" style={{ marginBottom: 0 }}>
            <div className="po-mode-toggle">
              <button
                type="button"
                className={`po-mode-btn ${mode === 'po' ? 'po-mode-btn-active' : ''}`}
                onClick={() => switchMode('po')}
              >
                <ClipboardCheck size={14} style={{ marginRight: 6, verticalAlign: 'text-bottom' }} />
                Against Approved PO ({receivablePos.length})
              </button>
              <button
                type="button"
                className={`po-mode-btn ${mode === 'direct' ? 'po-mode-btn-active' : ''}`}
                onClick={() => switchMode('direct')}
              >
                <Truck size={14} style={{ marginRight: 6, verticalAlign: 'text-bottom' }} />
                Direct Delivery (No PO)
              </button>
            </div>

            <div className="po-action-row text-muted" style={{ fontSize: 12.5 }}>
              <span>
                Batches: <strong className="mono">{receiptSummary.batches}</strong>
              </span>
              <span>
                Units: <strong className="mono">{receiptSummary.units}</strong>
              </span>
              <span>
                Receipt Cost: <strong className="mono">{formatEtb(receiptSummary.cost)}</strong>
              </span>
            </div>
          </div>

          {formError && (
            <AlertBanner tone="danger" title="Cannot save stock receipt">
              {formError}
            </AlertBanner>
          )}

          {loadingMaster ? (
            <div className="empty-state">Loading suppliers, medicines, and approved POs...</div>
          ) : (
            <>
              <div className="po-receive-fields-grid">
                {mode === 'po' ? (
                  <SelectField
                    label="Approved / Partially Received PO"
                    value={selectedPoId}
                    onChange={(e) => handleSelectPo(e.target.value)}
                  >
                    <option value="">Select purchase order...</option>
                    {receivablePos.map((po) => (
                      <option key={po.purchaseOrderId} value={po.purchaseOrderId}>
                        {po.orderNumber} · {po.supplierName} ({po.totalOutstandingQuantity} units outstanding)
                      </option>
                    ))}
                  </SelectField>
                ) : (
                  <SelectField
                    label="Supplier"
                    value={directSupplierId}
                    onChange={(e) => setDirectSupplierId(e.target.value)}
                    required
                  >
                    <option value="">Select active supplier...</option>
                    {suppliers.map((sup) => (
                      <option key={sup.supplierId} value={sup.supplierId}>
                        {sup.supplierName} ({sup.phoneNumber})
                      </option>
                    ))}
                  </SelectField>
                )}

                {mode === 'po' && (
                  <InputField
                    label="Locked PO Supplier"
                    value={selectedPo ? `${selectedPo.supplierName} (${selectedPo.status})` : 'Select a PO first'}
                    disabled
                  />
                )}

                <InputField
                  label="Supplier Invoice # (Optional)"
                  placeholder="e.g., INV-2026-441"
                  maxLength={50}
                  value={supplierInvoiceNumber}
                  onChange={(e) => setSupplierInvoiceNumber(e.target.value)}
                />

                <InputField
                  label="Delivery Notes (Optional)"
                  placeholder="Packaging condition, courier, remarks..."
                  maxLength={250}
                  value={notes}
                  onChange={(e) => setNotes(e.target.value)}
                />
              </div>

              {mode === 'direct' ? (
                <>
                  <div className="card-header" style={{ marginBottom: 4 }}>
                    <h3 className="card-title">Batch Lines</h3>
                    <Button
                      type="button"
                      variant="secondary"
                      size="sm"
                      onClick={() => setDirectRows((prev) => [...prev, createDirectRow()])}
                    >
                      <Plus size={14} /> Add Batch Line
                    </Button>
                  </div>

                  <div className="table-wrap">
                    <table className="data-table po-compact-table">
                      <thead>
                        <tr>
                          <th style={{ minWidth: 185 }}>Medicine</th>
                          <th style={{ minWidth: 120 }}>Batch #</th>
                          <th style={{ width: 138 }}>Expiry Date</th>
                          <th style={{ width: 92 }}>Qty</th>
                          <th style={{ width: 112 }}>Cost (ETB)</th>
                          <th className="po-num-cell" style={{ width: 105 }}>Line Cost</th>
                          <th style={{ width: 52 }}>Del</th>
                        </tr>
                      </thead>
                      <tbody>
                        {directRows.map((row) => {
                          const qtyNum = Number(row.quantityReceived);
                          const costNum = Number(row.costPrice);
                          const lineTotal =
                            Number.isFinite(qtyNum) && qtyNum > 0 && Number.isFinite(costNum) && costNum > 0
                              ? qtyNum * costNum
                              : null;
                          const rowErr = rowErrors[row.key];

                          return (
                            <tr key={row.key}>
                              <td>
                                <select
                                  aria-label="Medicine"
                                  className={`field-select ${rowErr ? 'field-input-error' : ''}`}
                                  value={row.medicineId}
                                  onChange={(e) =>
                                    setDirectRows((prev) =>
                                      prev.map((r) => (r.key === row.key ? { ...r, medicineId: e.target.value } : r)),
                                    )
                                  }
                                  required
                                >
                                  <option value="">Select medicine...</option>
                                  {medicines.map((med) => (
                                    <option key={med.medicineId} value={med.medicineId}>
                                      {med.medicineName} ({med.strength}, {med.dosageForm})
                                    </option>
                                  ))}
                                </select>
                                {rowErr && <div className="field-error" style={{ marginTop: 4 }}>{rowErr}</div>}
                              </td>
                              <td>
                                <input
                                  type="text"
                                  aria-label="Batch Number"
                                  placeholder="e.g., AMX-26A"
                                  maxLength={80}
                                  className="field-input mono"
                                  value={row.batchNumber}
                                  onChange={(e) =>
                                    setDirectRows((prev) =>
                                      prev.map((r) => (r.key === row.key ? { ...r, batchNumber: e.target.value } : r)),
                                    )
                                  }
                                  required
                                />
                              </td>
                              <td>
                                <input
                                  type="date"
                                  aria-label="Expiry Date"
                                  min={minExpiryDate}
                                  className="field-input"
                                  value={row.expiryDate}
                                  onChange={(e) =>
                                    setDirectRows((prev) =>
                                      prev.map((r) => (r.key === row.key ? { ...r, expiryDate: e.target.value } : r)),
                                    )
                                  }
                                  required
                                />
                              </td>
                              <td>
                                <input
                                  type="number"
                                  min={1}
                                  step={1}
                                  aria-label="Quantity Received"
                                  className="field-input mono"
                                  value={row.quantityReceived}
                                  onChange={(e) =>
                                    setDirectRows((prev) =>
                                      prev.map((r) => (r.key === row.key ? { ...r, quantityReceived: e.target.value } : r)),
                                    )
                                  }
                                  required
                                />
                              </td>
                              <td>
                                <input
                                  type="number"
                                  min="0.01"
                                  step="0.01"
                                  aria-label="Cost Price"
                                  placeholder="0.00"
                                  className="field-input mono"
                                  value={row.costPrice}
                                  onChange={(e) =>
                                    setDirectRows((prev) =>
                                      prev.map((r) => (r.key === row.key ? { ...r, costPrice: e.target.value } : r)),
                                    )
                                  }
                                  required
                                />
                              </td>
                              <td className="mono po-num-cell">{formatEtb(lineTotal)}</td>
                              <td>
                                <Button
                                  type="button"
                                  variant="ghost"
                                  size="sm"
                                  disabled={directRows.length <= 1}
                                  onClick={() =>
                                    setDirectRows((prev) =>
                                      prev.length <= 1 ? prev : prev.filter((r) => r.key !== row.key),
                                    )
                                  }
                                  aria-label="Remove batch line"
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
                </>
              ) : !selectedPo ? (
                <EmptyState
                  title={
                    receivablePos.length === 0
                      ? 'No Approved purchase orders awaiting delivery'
                      : 'Select an Approved purchase order above'
                  }
                  description="Approved and partially received purchase orders pre-fill their outstanding lines here, or switch to Direct Delivery."
                />
              ) : (
                <div className="table-wrap">
                  <table className="data-table po-compact-table">
                    <thead>
                      <tr>
                        <th style={{ minWidth: 170 }}>Medicine</th>
                        <th className="po-num-cell">Ord / Rec / Out</th>
                        <th style={{ minWidth: 118 }}>Batch #</th>
                        <th style={{ width: 138 }}>Expiry Date</th>
                        <th style={{ width: 84 }}>Qty Now</th>
                        <th style={{ width: 108 }}>Cost (ETB)</th>
                        <th style={{ width: 92 }}>Split</th>
                      </tr>
                    </thead>
                    <tbody>
                      {poRows.map((row) => {
                        const rowErr = rowErrors[row.key];
                        const totalEnteredForLine = poCumulativeByDetail.get(row.purchaseOrderDetailId) ?? 0;
                        const exceedsOutstanding = totalEnteredForLine > row.outstandingQty;
                        const countForDetail = poRows.filter(
                          (r) => r.purchaseOrderDetailId === row.purchaseOrderDetailId,
                        ).length;

                        return (
                          <tr key={row.key}>
                            <td>
                              <div style={{ fontWeight: 600 }}>{row.medicineLabel}</div>
                              <div className="text-muted" style={{ fontSize: 11.5 }}>
                                {row.dosageMeta}
                              </div>
                              {(rowErr || exceedsOutstanding) && (
                                <div className="field-error" style={{ marginTop: 4 }}>
                                  {rowErr ?? 'Receiving quantity exceeds outstanding order'}
                                </div>
                              )}
                            </td>
                            <td className="mono po-num-cell">
                              {row.orderedQty} / {row.receivedSoFar} / <strong>{row.outstandingQty}</strong>
                            </td>
                            <td>
                              <input
                                type="text"
                                aria-label="Batch Number"
                                placeholder="Batch #"
                                maxLength={80}
                                className={`field-input mono ${rowErr ? 'field-input-error' : ''}`}
                                value={row.batchNumber}
                                onChange={(e) =>
                                  setPoRows((prev) =>
                                    prev.map((r) => (r.key === row.key ? { ...r, batchNumber: e.target.value } : r)),
                                  )
                                }
                              />
                            </td>
                            <td>
                              <input
                                type="date"
                                aria-label="Expiry Date"
                                min={minExpiryDate}
                                className="field-input"
                                value={row.expiryDate}
                                onChange={(e) =>
                                  setPoRows((prev) =>
                                    prev.map((r) => (r.key === row.key ? { ...r, expiryDate: e.target.value } : r)),
                                  )
                                }
                              />
                            </td>
                            <td>
                              <input
                                type="number"
                                min={0}
                                max={row.outstandingQty}
                                step={1}
                                aria-label="Quantity Receiving Now"
                                className={`field-input mono ${exceedsOutstanding ? 'field-input-error' : ''}`}
                                value={row.quantityReceived}
                                onChange={(e) =>
                                  setPoRows((prev) =>
                                    prev.map((r) => (r.key === row.key ? { ...r, quantityReceived: e.target.value } : r)),
                                  )
                                }
                              />
                            </td>
                            <td>
                              <input
                                type="number"
                                min="0.01"
                                step="0.01"
                                aria-label="Cost Price"
                                placeholder="0.00"
                                className="field-input mono"
                                value={row.costPrice}
                                onChange={(e) =>
                                  setPoRows((prev) =>
                                    prev.map((r) => (r.key === row.key ? { ...r, costPrice: e.target.value } : r)),
                                  )
                                }
                              />
                            </td>
                            <td>
                              <div className="po-action-row">
                                <Button
                                  type="button"
                                  variant="secondary"
                                  size="sm"
                                  onClick={() => splitPoBatchRow(row)}
                                  title="Receive another batch for this PO line"
                                >
                                  <Split size={13} /> Split
                                </Button>
                                {countForDetail > 1 && (
                                  <Button
                                    type="button"
                                    variant="ghost"
                                    size="sm"
                                    onClick={() => removePoSplitRow(row.key, row.purchaseOrderDetailId)}
                                    aria-label="Remove split batch"
                                  >
                                    <Trash2 size={13} color="var(--color-error)" />
                                  </Button>
                                )}
                              </div>
                            </td>
                          </tr>
                        );
                      })}
                    </tbody>
                  </table>
                </div>
              )}

              <div className="po-summary-footer">
                <div className="text-muted" style={{ fontSize: 12 }}>
                  Rule BR-04: Expiry date must be strictly after today ({formatDateOnly(tomorrowIsoDate())} or later). Saving writes batches and Receipt stock movements atomically.
                </div>
                <Button type="submit" variant="primary" disabled={submitting || (mode === 'po' && !selectedPo)}>
                  <PackagePlus size={15} />
                  {submitting ? 'Recording Delivery...' : 'Save Stock Receipt'}
                </Button>
              </div>
            </>
          )}
        </form>
      ) : (
        <div className="form-stack">
          <div className="po-kpi-grid" style={{ marginBottom: 0 }}>
            <StatCard label="Stock Receipts" value={historyRows.length} subtitle="Filtered deliveries" />
            <StatCard
              label="Total Units Received"
              value={<span className="mono">{historyRows.reduce((s, r) => s + r.totalQuantityReceived, 0)}</span>}
              subtitle="Across shown receipts"
            />
            <StatCard
              label="Total Receipt Value"
              value={
                <span className="mono" style={{ fontSize: 20 }}>
                  {formatEtb(historyRows.reduce((s, r) => s + r.totalCost, 0))}
                </span>
              }
              subtitle="At batch cost price"
            />
          </div>

          <div className="card filter-grid">
            <SelectField
              label="Supplier"
              value={historySupplier}
              onChange={(e) => setHistorySupplier(e.target.value)}
            >
              <option value="">All Suppliers</option>
              {allSuppliers.map((sup) => (
                <option key={sup.supplierId} value={sup.supplierId}>
                  {sup.supplierName}
                </option>
              ))}
            </SelectField>

            <InputField
              label="From Date"
              type="date"
              value={historyFrom}
              onChange={(e) => setHistoryFrom(e.target.value)}
            />

            <InputField
              label="To Date"
              type="date"
              value={historyTo}
              onChange={(e) => setHistoryTo(e.target.value)}
            />

            <div className="field">
              <span className="field-label">&nbsp;</span>
              <Button
                variant="secondary"
                onClick={() => {
                  setHistorySupplier('');
                  setHistoryFrom('');
                  setHistoryTo('');
                }}
              >
                <RotateCcw size={14} /> Reset Filters
              </Button>
            </div>
          </div>

          <DataTable
            columns={historyColumns}
            rows={historyRows}
            rowKey={(row) => row.stockReceiptId}
            loading={historyLoading}
            emptyTitle="No stock receipts recorded yet"
            emptyDescription="Record a direct delivery or PO delivery to populate batch inventory."
          />
        </div>
      )}

      <Modal
        open={Boolean(detailReceipt) || detailLoading}
        title={detailReceipt ? `Stock Receipt · ${detailReceipt.receiptNumber}` : 'Loading Stock Receipt...'}
        size="lg"
        onClose={() => setDetailReceipt(null)}
        footer={
          detailReceipt ? (
            <Button variant="secondary" size="sm" onClick={() => setDetailReceipt(null)}>
              Close
            </Button>
          ) : undefined
        }
      >
        {detailLoading || !detailReceipt ? (
          <div className="empty-state">Loading receipt details...</div>
        ) : (
          <div className="form-stack">
            <AlertBanner tone="success" title="Stock batches &amp; movements recorded">
              <CheckCircle2 size={14} style={{ marginRight: 6, verticalAlign: 'text-bottom' }} />
              {detailReceipt.totalQuantityReceived} unit(s) received across {detailReceipt.lines.length} batch(es).
            </AlertBanner>

            <div className="po-meta-grid">
              <div>
                <div className="po-meta-label">Supplier &amp; Invoice</div>
                <div style={{ fontWeight: 600 }}>{detailReceipt.supplierName}</div>
                <div className="text-muted">Invoice #: <span className="mono">{detailReceipt.supplierInvoiceNumber ?? '—'}</span></div>
                <div className="text-muted">Notes: {detailReceipt.notes ?? '—'}</div>
              </div>
              <div>
                <div className="po-meta-label">Receipt Metadata</div>
                <div>Received: {formatDateTime(detailReceipt.receiptDate)}</div>
                <div>By: {detailReceipt.receivedByName}</div>
                <div>
                  PO Link:{' '}
                  {detailReceipt.orderNumber ? (
                    <>
                      <span className="mono">{detailReceipt.orderNumber}</span>{' '}
                      {detailReceipt.purchaseOrderStatus && (
                        <Badge tone={poStatusBadgeTone(detailReceipt.purchaseOrderStatus)}>
                          {detailReceipt.purchaseOrderStatus}
                        </Badge>
                      )}
                    </>
                  ) : (
                    'Direct Delivery'
                  )}
                </div>
              </div>
            </div>

            <div className="table-wrap">
              <table className="data-table">
                <thead>
                  <tr>
                    <th>Medicine</th>
                    <th>Batch #</th>
                    <th>Expiry</th>
                    <th className="po-num-cell">Received</th>
                    <th className="po-num-cell">Remaining</th>
                    <th className="po-num-cell">Cost Price</th>
                    <th className="po-num-cell">Line Cost</th>
                  </tr>
                </thead>
                <tbody>
                  {detailReceipt.lines.map((line) => (
                    <tr key={line.stockReceiptDetailId}>
                      <td>
                        <div style={{ fontWeight: 600 }}>{line.medicineName}</div>
                        <div className="text-muted" style={{ fontSize: 11.5 }}>
                          {line.strength} · {line.dosageForm}
                        </div>
                      </td>
                      <td className="mono">{line.batchNumber}</td>
                      <td className="mono">{formatDateOnly(line.expiryDate)}</td>
                      <td className="mono po-num-cell">{line.quantityReceived}</td>
                      <td className="mono po-num-cell">{line.remainingQuantity}</td>
                      <td className="mono po-num-cell">{formatEtb(line.costPrice)}</td>
                      <td className="mono po-num-cell">{formatEtb(line.lineCostTotal)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            <div className="po-summary-footer" style={{ marginTop: 4 }}>
              <span className="text-muted">Receipt Total Qty: <strong className="mono">{detailReceipt.totalQuantityReceived}</strong></span>
              <span style={{ fontWeight: 700 }}>
                Total Receipt Cost: <span className="mono">{formatEtb(detailReceipt.totalCost)}</span>
              </span>
            </div>
          </div>
        )}
      </Modal>
    </div>
  );
}
