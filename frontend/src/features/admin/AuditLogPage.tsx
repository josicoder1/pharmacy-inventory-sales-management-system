import { useCallback, useEffect, useState } from 'react';
import { ChevronDown, ChevronRight } from 'lucide-react';
import { ApiError, apiRequest } from '../../api/client';
import {
  AlertBanner,
  Badge,
  Button,
  DataTable,
  InputField,
  SelectField,
  type BadgeTone,
  type Column,
} from '../../components/ui';
import type { AuditLogItemResponse, PagedAuditLogsResponse, UserResponse } from '../../types/admin';

const ACTION_TYPES = [
  'LOGIN',
  'CHANGE_PASSWORD',
  'CREATE',
  'UPDATE',
  'DELETE',
  'ACTIVATE',
  'DEACTIVATE',
  'PRICE_CHANGE',
  'SETTINGS_CHANGE',
  'STOCK_RECEIPT',
  'STOCK_ADJUST',
  'CANCEL',
  'RETURN',
];

function badgeToneForAction(action: string): BadgeTone {
  switch (action) {
    case 'CANCEL':
    case 'DELETE':
    case 'DEACTIVATE':
      return 'danger';
    case 'PRICE_CHANGE':
    case 'SETTINGS_CHANGE':
      return 'gold';
    case 'LOGIN':
    case 'CHANGE_PASSWORD':
      return 'info';
    case 'RETURN':
    case 'CREATE':
    case 'ACTIVATE':
    case 'STOCK_RECEIPT':
      return 'success';
    case 'STOCK_ADJUST':
    case 'UPDATE':
    default:
      return 'neutral';
  }
}

function summarizeChange(item: AuditLogItemResponse): string {
  if (item.oldValue && item.newValue) {
    return `${item.oldValue} → ${item.newValue}`;
  }
  if (item.newValue) return item.newValue;
  if (item.oldValue) return item.oldValue;
  return item.actionType === 'LOGIN' ? 'Authenticated session started' : '—';
}

function formatJson(raw: string | null): string {
  if (!raw) return 'null';
  try {
    return JSON.stringify(JSON.parse(raw), null, 2);
  } catch {
    return raw;
  }
}

export function AuditLogPage() {
  const [users, setUsers] = useState<UserResponse[]>([]);
  const [data, setData] = useState<PagedAuditLogsResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [userId, setUserId] = useState('');
  const [actionType, setActionType] = useState('');
  const [tableName, setTableName] = useState('');
  const [fromDate, setFromDate] = useState('');
  const [toDate, setToDate] = useState('');
  const [page, setPage] = useState(1);
  const pageSize = 25;

  const [expandedId, setExpandedId] = useState<number | null>(null);

  useEffect(() => {
    void apiRequest<UserResponse[]>('/api/users')
      .then(setUsers)
      .catch(() => {});
  }, []);

  const loadLogs = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const res = await apiRequest<PagedAuditLogsResponse>('/api/audit-logs', {
        query: {
          userId: userId || undefined,
          actionType: actionType || undefined,
          tableName: tableName.trim() || undefined,
          fromDate: fromDate || undefined,
          toDate: toDate || undefined,
          page,
          pageSize,
        },
      });
      setData(res);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Failed to load audit logs.');
    } finally {
      setLoading(false);
    }
  }, [actionType, fromDate, page, tableName, toDate, userId]);

  useEffect(() => {
    void loadLogs();
  }, [loadLogs]);

  function resetFilters() {
    setUserId('');
    setActionType('');
    setTableName('');
    setFromDate('');
    setToDate('');
    setPage(1);
  }

  const columns: Column<AuditLogItemResponse>[] = [
    {
      key: 'timestamp',
      header: 'Timestamp',
      render: (item) => (
        <span className="mono">{new Date(item.actionDate).toISOString().slice(0, 16).replace('T', ' ')}</span>
      ),
    },
    {
      key: 'user',
      header: 'User',
      render: (item) => item.userFullName ?? item.username ?? 'System',
    },
    {
      key: 'action',
      header: 'Action',
      render: (item) => <Badge tone={badgeToneForAction(item.actionType)}>{item.actionType}</Badge>,
    },
    {
      key: 'record',
      header: 'Record',
      render: (item) => (
        <span>
          {item.tableName}
          {item.recordId ? <span className="mono text-muted"> #{item.recordId}</span> : null}
        </span>
      ),
    },
    {
      key: 'summary',
      header: 'Old Value → New Value',
      render: (item) => {
        const hasDiff = Boolean(item.oldValue || item.newValue);
        const text = summarizeChange(item);
        const isExpanded = expandedId === item.auditLogId;
        if (!hasDiff) return <span className="text-muted">{text}</span>;

        return (
          <div>
            <button
              type="button"
              className="link-btn"
              style={{ display: 'inline-flex', alignItems: 'center', gap: 4, textAlign: 'left', color: 'var(--color-on-surface-subtle)', fontWeight: 400 }}
              onClick={() => setExpandedId(isExpanded ? null : item.auditLogId)}
            >
              {isExpanded ? <ChevronDown size={14} /> : <ChevronRight size={14} />}
              <span style={{ maxWidth: 360, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>
                {text}
              </span>
            </button>
            {isExpanded && (
              <div
                style={{
                  marginTop: 8,
                  padding: 10,
                  borderRadius: 'var(--radius-sm)',
                  background: 'var(--color-surface-subtle)',
                  border: '1px solid var(--color-border)',
                  display: 'grid',
                  gridTemplateColumns: 'repeat(auto-fit, minmax(180px, 1fr))',
                  gap: 10,
                }}
              >
                <div>
                  <div className="field-label" style={{ marginBottom: 4 }}>Old Value</div>
                  <pre className="mono" style={{ margin: 0, whiteSpace: 'pre-wrap', wordBreak: 'break-word' }}>
                    {formatJson(item.oldValue)}
                  </pre>
                </div>
                <div>
                  <div className="field-label" style={{ marginBottom: 4 }}>New Value</div>
                  <pre className="mono" style={{ margin: 0, whiteSpace: 'pre-wrap', wordBreak: 'break-word' }}>
                    {formatJson(item.newValue)}
                  </pre>
                </div>
              </div>
            )}
          </div>
        );
      },
    },
  ];

  return (
    <div className="form-stack">
      <div className="card" style={{ padding: 16 }}>
        <div className="filter-grid">
          <SelectField
            label="User Filter"
            value={userId}
            onChange={(e) => {
              setUserId(e.target.value);
              setPage(1);
            }}
            helperText="Filter by user"
          >
            <option value="">All Staff</option>
            {users.map((u) => (
              <option key={u.userId} value={u.userId}>
                {u.fullName} ({u.username})
              </option>
            ))}
          </SelectField>

          <SelectField
            label="Action Type"
            value={actionType}
            onChange={(e) => {
              setActionType(e.target.value);
              setPage(1);
            }}
            helperText="Event category"
          >
            <option value="">All Actions</option>
            {ACTION_TYPES.map((a) => (
              <option key={a} value={a}>
                {a}
              </option>
            ))}
          </SelectField>

          <InputField
            label="Table Name"
            placeholder="e.g. Medicines"
            value={tableName}
            onChange={(e) => {
              setTableName(e.target.value);
              setPage(1);
            }}
            helperText="Optional table filter"
          />

          <InputField
            label="From Date"
            type="date"
            value={fromDate}
            onChange={(e) => {
              setFromDate(e.target.value);
              setPage(1);
            }}
            helperText="Start date"
          />

          <InputField
            label="To Date"
            type="date"
            value={toDate}
            onChange={(e) => {
              setToDate(e.target.value);
              setPage(1);
            }}
            helperText="End date"
          />

          <div>
            <Button variant="secondary" onClick={resetFilters}>
              Clear Filters
            </Button>
          </div>
        </div>
      </div>

      {error && (
        <AlertBanner tone="danger" title="Error loading audit logs">
          {error}
        </AlertBanner>
      )}

      <DataTable
        columns={columns}
        rows={data?.items ?? []}
        rowKey={(item) => item.auditLogId}
        loading={loading}
        emptyTitle="No audit events match your filters"
        emptyDescription="Try expanding your date range or clearing filters."
      />

      {data && data.totalCount > 0 && (
        <div className="pagination-bar">
          <div className="text-muted">
            Showing page <span className="mono">{data.page}</span> of{' '}
            <span className="mono">{data.totalPages}</span> ({data.totalCount} events total)
          </div>
          <div style={{ display: 'flex', gap: 8 }}>
            <Button
              variant="secondary"
              size="sm"
              disabled={page <= 1 || loading}
              onClick={() => setPage((p) => Math.max(1, p - 1))}
            >
              Previous
            </Button>
            <Button
              variant="secondary"
              size="sm"
              disabled={page >= data.totalPages || loading}
              onClick={() => setPage((p) => p + 1)}
            >
              Next
            </Button>
          </div>
        </div>
      )}

      <AlertBanner tone="info" title="Immutable Audit Trail">
        Audit records are append-only and cannot be modified or deleted by any account.
      </AlertBanner>
    </div>
  );
}
