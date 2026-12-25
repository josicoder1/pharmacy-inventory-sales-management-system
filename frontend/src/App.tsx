import { Navigate, Route, Routes } from 'react-router-dom';
import { ProtectedRoute } from './components/layout/ProtectedRoute';
import { useAuth } from './context/AuthContext';
import { AuditLogPage } from './features/admin/AuditLogPage';
import { UsersAndSettingsPage } from './features/admin/UsersAndSettingsPage';
import { ChangePasswordPage, ForbiddenPage } from './features/auth/ChangePasswordPage';
import { LoginPage } from './features/auth/LoginPage';
import { ModulePlaceholder } from './features/ModulePlaceholder';
import { homeRouteForRole } from './types/auth';

function RootRedirect() {
  const { session, isLoading } = useAuth();
  if (isLoading) {
    return (
      <div className="auth-page">
        <div className="text-muted">Loading PharmaCare…</div>
      </div>
    );
  }
  return <Navigate to={session ? homeRouteForRole(session.role) : '/login'} replace />;
}

export function App() {
  return (
    <Routes>
      {/* Public */}
      <Route path="/login" element={<LoginPage />} />
      <Route path="/" element={<RootRedirect />} />

      {/* Module 1 — Shared Auth & Security */}
      <Route
        path="/change-password"
        element={
          <ProtectedRoute title="Account Security">
            <ChangePasswordPage />
          </ProtectedRoute>
        }
      />
      <Route
        path="/forbidden"
        element={
          <ProtectedRoute title="Access Denied">
            <ForbiddenPage />
          </ProtectedRoute>
        }
      />

      {/* Module 1 — Admin */}
      <Route
        path="/admin/users-settings"
        element={
          <ProtectedRoute title="Staff Accounts & System Settings" allowedRoles={['Administrator']}>
            <UsersAndSettingsPage />
          </ProtectedRoute>
        }
      />
      <Route
        path="/admin/audit-logs"
        element={
          <ProtectedRoute title="System Audit Log" allowedRoles={['Administrator']}>
            <AuditLogPage />
          </ProtectedRoute>
        }
      />

      {/* Module 2 — Master Data & Search (Oliad) */}
      <Route
        path="/categories"
        element={
          <ProtectedRoute title="Categories" allowedRoles={['Administrator', 'Pharmacist']}>
            <ModulePlaceholder
              moduleName="Categories Management"
              owner="Oliad Dandena Lamesa"
              branch="feat/fe-m2-master-data-search"
              stories="US-03"
            />
          </ProtectedRoute>
        }
      />
      <Route
        path="/suppliers"
        element={
          <ProtectedRoute title="Suppliers" allowedRoles={['Administrator', 'Pharmacist']}>
            <ModulePlaceholder
              moduleName="Suppliers Directory"
              owner="Oliad Dandena Lamesa"
              branch="feat/fe-m2-master-data-search"
              stories="US-05"
            />
          </ProtectedRoute>
        }
      />
      <Route
        path="/medicines"
        element={
          <ProtectedRoute title="Medicines Catalog" allowedRoles={['Administrator', 'Pharmacist']}>
            <ModulePlaceholder
              moduleName="Medicines Catalog & Batches"
              owner="Oliad Dandena Lamesa"
              branch="feat/fe-m2-master-data-search"
              stories="US-04, US-07"
            />
          </ProtectedRoute>
        }
      />
      <Route
        path="/medicine-search"
        element={
          <ProtectedRoute title="Medicine Search" allowedRoles={['Administrator', 'Pharmacist', 'Cashier']}>
            <ModulePlaceholder
              moduleName="Cashier Medicine Search (Total Qty Only)"
              owner="Oliad Dandena Lamesa"
              branch="feat/fe-m2-master-data-search"
              stories="US-07"
            />
          </ProtectedRoute>
        }
      />

      {/* Module 3 — Purchasing & Receiving (Pawlos) */}
      <Route
        path="/purchase-orders"
        element={
          <ProtectedRoute title="Purchase Orders" allowedRoles={['Administrator', 'Pharmacist']}>
            <ModulePlaceholder
              moduleName="Purchase Orders & Approval"
              owner="Pawlos Diriba"
              branch="feat/fe-m3-purchasing-receiving"
              stories="US-21, US-22"
            />
          </ProtectedRoute>
        }
      />
      <Route
        path="/purchase-orders/new"
        element={
          <ProtectedRoute title="New Draft Purchase Order" allowedRoles={['Administrator', 'Pharmacist']}>
            <ModulePlaceholder
              moduleName="Create Draft Purchase Order"
              owner="Pawlos Diriba"
              branch="feat/fe-m3-purchasing-receiving"
              stories="US-21"
            />
          </ProtectedRoute>
        }
      />
      <Route
        path="/receive-stock"
        element={
          <ProtectedRoute title="Receive Stock Delivery" allowedRoles={['Administrator', 'Pharmacist']}>
            <ModulePlaceholder
              moduleName="Receive Stock Delivery"
              owner="Pawlos Diriba"
              branch="feat/fe-m3-purchasing-receiving"
              stories="US-06, US-23"
            />
          </ProtectedRoute>
        }
      />

      {/* Module 4 — Sales POS, Receipts, History & Returns (Borifan) */}
      <Route
        path="/pos"
        element={
          <ProtectedRoute title="New Sale (POS)" allowedRoles={['Administrator', 'Pharmacist', 'Cashier']}>
            <ModulePlaceholder
              moduleName="New Sale (POS)"
              owner="Borifan Dabasa Erkisa"
              branch="feat/fe-m4-sales-pos-returns"
              stories="US-11, US-24, US-25, US-27"
            />
          </ProtectedRoute>
        }
      />
      <Route
        path="/sales"
        element={
          <ProtectedRoute title="Sales History" allowedRoles={['Administrator', 'Pharmacist', 'Cashier']}>
            <ModulePlaceholder
              moduleName="Sales History, Cancel & Returns"
              owner="Borifan Dabasa Erkisa"
              branch="feat/fe-m4-sales-pos-returns"
              stories="US-13, US-14, US-26"
            />
          </ProtectedRoute>
        }
      />
      <Route
        path="/sales/:saleId/receipt"
        element={
          <ProtectedRoute title="Customer Receipt" allowedRoles={['Administrator', 'Pharmacist', 'Cashier']}>
            <ModulePlaceholder
              moduleName="Customer Receipt & Reprint"
              owner="Borifan Dabasa Erkisa"
              branch="feat/fe-m4-sales-pos-returns"
              stories="US-12"
            />
          </ProtectedRoute>
        }
      />

      {/* Module 5 — Stock Control, Alerts, Dashboard & Reports (Sinishaw) */}
      <Route
        path="/dashboard"
        element={
          <ProtectedRoute title="Administrator Dashboard" allowedRoles={['Administrator']}>
            <ModulePlaceholder
              moduleName="Administrator Dashboard"
              owner="Sinishaw Bezabih"
              branch="feat/fe-m5-stock-alerts-reports"
              stories="US-19"
            />
          </ProtectedRoute>
        }
      />
      <Route
        path="/pharmacist"
        element={
          <ProtectedRoute title="Pharmacist Workspace" allowedRoles={['Pharmacist']}>
            <ModulePlaceholder
              moduleName="Pharmacist Workspace (Home & Alerts)"
              owner="Sinishaw Bezabih"
              branch="feat/fe-m5-stock-alerts-reports"
              stories="US-09, US-10, US-23"
            />
          </ProtectedRoute>
        }
      />
      <Route
        path="/stock"
        element={
          <ProtectedRoute title="Stock & Batches" allowedRoles={['Administrator', 'Pharmacist']}>
            <ModulePlaceholder
              moduleName="Stock & Batches / Write-Off / Movements"
              owner="Sinishaw Bezabih"
              branch="feat/fe-m5-stock-alerts-reports"
              stories="US-07, US-08, US-18"
            />
          </ProtectedRoute>
        }
      />
      <Route
        path="/alerts"
        element={
          <ProtectedRoute title="Low-Stock & Expiry Alerts" allowedRoles={['Administrator', 'Pharmacist']}>
            <ModulePlaceholder
              moduleName="Low-Stock & Expiry Alerts"
              owner="Sinishaw Bezabih"
              branch="feat/fe-m5-stock-alerts-reports"
              stories="US-09, US-10"
            />
          </ProtectedRoute>
        }
      />
      <Route
        path="/stocktake"
        element={
          <ProtectedRoute title="Physical Stocktake" allowedRoles={['Administrator', 'Pharmacist']}>
            <ModulePlaceholder
              moduleName="Physical Stocktake"
              owner="Sinishaw Bezabih"
              branch="feat/fe-m5-stock-alerts-reports"
              stories="US-28"
            />
          </ProtectedRoute>
        }
      />
      <Route
        path="/reports"
        element={
          <ProtectedRoute title="Reports Suite" allowedRoles={['Administrator', 'Pharmacist']}>
            <ModulePlaceholder
              moduleName="Reports Suite"
              owner="Sinishaw Bezabih"
              branch="feat/fe-m5-stock-alerts-reports"
              stories="US-15, US-16, US-17, US-32"
            />
          </ProtectedRoute>
        }
      />
      <Route
        path="/my-shift-summary"
        element={
          <ProtectedRoute title="My Shift Summary" allowedRoles={['Cashier']}>
            <ModulePlaceholder
              moduleName="Cashier My Shift Summary"
              owner="Sinishaw Bezabih"
              branch="feat/fe-m5-stock-alerts-reports"
              stories="US-31"
            />
          </ProtectedRoute>
        }
      />

      {/* Fallback */}
      <Route path="*" element={<RootRedirect />} />
    </Routes>
  );
}
export default App;
