import type { ReactNode } from 'react';
import { Navigate, useNavigate } from 'react-router-dom';
import { useAuth } from '../../context/AuthContext';
import { homeRouteForRole, type UserRoleName } from '../../types/auth';
import { AlertBanner, Badge, Button } from '../ui';
import { AppShell } from './AppShell';

export interface ProtectedRouteProps {
  title: string;
  allowedRoles?: UserRoleName[];
  children: ReactNode;
}

export function ForbiddenView({
  requiredRoles,
  role,
}: {
  requiredRoles: UserRoleName[];
  role: UserRoleName;
}) {
  const navigate = useNavigate();
  const returnLabel =
    role === 'Cashier'
      ? 'Return to Cashier Counter'
      : role === 'Pharmacist'
        ? 'Return to Pharmacist Workspace'
        : 'Return to Dashboard';

  return (
    <div style={{ maxWidth: 560 }}>
      <div className="card form-stack">
        <div>
          <Badge tone="danger">HTTP 403 · Forbidden</Badge>
        </div>
        <h2 className="page-title">Access Restricted for {role} Role</h2>
        <p className="text-subtle">
          This page requires <strong>{requiredRoles.join(' or ')}</strong> privileges. Your current
          account ({role}) does not have permission to view or perform this action.
        </p>
        <AlertBanner tone="danger" title="Permission denied">
          If you believe you need access to this module, please contact your Pharmacy Administrator.
        </AlertBanner>
        <div>
          <Button variant="primary" onClick={() => navigate(homeRouteForRole(role))}>
            {returnLabel}
          </Button>
        </div>
      </div>
    </div>
  );
}

export function ProtectedRoute({ title, allowedRoles, children }: ProtectedRouteProps) {
  const { session, isLoading } = useAuth();

  if (isLoading) {
    return (
      <div className="auth-page">
        <div className="text-muted">Restoring your session…</div>
      </div>
    );
  }

  if (!session) {
    return <Navigate to="/login" replace />;
  }

  if (allowedRoles && !allowedRoles.includes(session.role)) {
    return (
      <AppShell title="Access Denied">
        <ForbiddenView requiredRoles={allowedRoles} role={session.role} />
      </AppShell>
    );
  }

  return <AppShell title={title}>{children}</AppShell>;
}
