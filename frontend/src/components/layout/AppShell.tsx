import { useState, type ReactNode } from 'react';
import { NavLink, useNavigate } from 'react-router-dom';
import {
  BarChart3,
  Bell,
  Boxes,
  ClipboardCheck,
  Clock,
  FileText,
  History,
  LayoutGrid,
  Menu,
  PackagePlus,
  Pill,
  Search,
  Settings,
  ShieldCheck,
  ShoppingCart,
  Tags,
  Truck,
  X,
} from 'lucide-react';
import { useAuth } from '../../context/AuthContext';
import type { UserRoleName } from '../../types/auth';
import { Badge, BrandLogo, Button } from '../ui';

interface NavEntry {
  to: string;
  label: string;
  icon: typeof LayoutGrid;
}

const MENU_BY_ROLE: Record<UserRoleName, { sectionLabel: string; items: NavEntry[] }> = {
  Administrator: {
    sectionLabel: 'ADMINISTRATOR MENU',
    items: [
      { to: '/dashboard', label: 'Dashboard', icon: LayoutGrid },
      { to: '/pos', label: 'New Sale (POS)', icon: ShoppingCart },
      { to: '/sales', label: 'Sales History', icon: FileText },
      { to: '/medicines', label: 'Medicines', icon: Pill },
      { to: '/categories', label: 'Categories', icon: Tags },
      { to: '/suppliers', label: 'Suppliers', icon: Truck },
      { to: '/purchase-orders', label: 'Purchase Orders', icon: ClipboardCheck },
      { to: '/receive-stock', label: 'Receive Stock', icon: PackagePlus },
      { to: '/stock', label: 'Stock & Batches', icon: Boxes },
      { to: '/alerts', label: 'Alerts', icon: Bell },
      { to: '/stocktake', label: 'Stocktake', icon: History },
      { to: '/reports', label: 'Reports', icon: BarChart3 },
      { to: '/admin/users-settings', label: 'Users & Settings', icon: Settings },
      { to: '/admin/audit-logs', label: 'Audit Log', icon: ShieldCheck },
    ],
  },
  Pharmacist: {
    sectionLabel: 'PHARMACIST MENU',
    items: [
      { to: '/pharmacist', label: 'Home & Alerts', icon: Bell },
      { to: '/pos', label: 'New Sale (POS)', icon: ShoppingCart },
      { to: '/sales', label: 'Sales History & Returns', icon: FileText },
      { to: '/medicines', label: 'Medicines & Batches', icon: Pill },
      { to: '/purchase-orders', label: 'Purchase Orders', icon: ClipboardCheck },
      { to: '/receive-stock', label: 'Receive Stock', icon: PackagePlus },
      { to: '/stock', label: 'Stock & Batches', icon: Boxes },
      { to: '/stocktake', label: 'Stocktake', icon: History },
      { to: '/reports', label: 'Daily Sales Report', icon: BarChart3 },
    ],
  },
  Cashier: {
    sectionLabel: 'CASHIER MENU',
    items: [
      { to: '/pos', label: 'New Sale (POS)', icon: ShoppingCart },
      { to: '/medicine-search', label: 'Medicine Search', icon: Search },
      { to: '/sales', label: 'My Sales History', icon: FileText },
      { to: '/my-shift-summary', label: 'My Shift Summary', icon: Clock },
    ],
  },
};

export interface AppShellProps {
  title: string;
  children: ReactNode;
}

export function AppShell({ title, children }: AppShellProps) {
  const { session, pharmacyHeader, logout } = useAuth();
  const navigate = useNavigate();
  const [drawerOpen, setDrawerOpen] = useState(false);

  if (!session) return null;

  const menu = MENU_BY_ROLE[session.role];
  const todayLabel = new Intl.DateTimeFormat('en-US', {
    weekday: 'short',
    month: 'short',
    day: 'numeric',
    year: 'numeric',
  }).format(new Date());

  return (
    <div className="app-shell">
      <div
        className={`sidebar-overlay ${drawerOpen ? 'sidebar-open' : ''}`}
        onClick={() => setDrawerOpen(false)}
      />

      <aside className={`sidebar ${drawerOpen ? 'sidebar-open' : ''}`}>
        <div className="sidebar-brand">
          <BrandLogo size={32} />
          <div style={{ minWidth: 0, flex: 1 }}>
            <div className="sidebar-brand-title">PharmaCare</div>
            <div className="sidebar-brand-sub" title={pharmacyHeader}>
              {pharmacyHeader.length > 24 ? `${pharmacyHeader.slice(0, 24)}…` : pharmacyHeader}
            </div>
          </div>
          {drawerOpen && (
            <button
              type="button"
              onClick={() => setDrawerOpen(false)}
              aria-label="Close navigation"
              style={{
                background: 'none',
                border: 'none',
                color: '#a0aace',
                cursor: 'pointer',
                padding: 4,
              }}
            >
              <X size={18} />
            </button>
          )}
        </div>

        <div className="sidebar-section-label">{menu.sectionLabel}</div>

        <nav className="sidebar-nav" aria-label="Main navigation">
          {menu.items.map((item) => {
            const Icon = item.icon;
            return (
              <NavLink
                key={item.to}
                to={item.to}
                onClick={() => setDrawerOpen(false)}
                className={({ isActive }) =>
                  `nav-item ${isActive ? 'nav-item-active' : ''}`.trim()
                }
              >
                <Icon size={17} />
                <span>{item.label}</span>
              </NavLink>
            );
          })}
        </nav>

        <div className="sidebar-footer">
          <div>
            <div className="sidebar-user-name">{session.fullName}</div>
            <div className="sidebar-user-role">{session.role}</div>
          </div>
          <div className="sidebar-footer-actions">
            <Button
              variant="secondary"
              size="sm"
              onClick={() => {
                setDrawerOpen(false);
                navigate('/change-password');
              }}
            >
              Password
            </Button>
            <Button
              variant="danger"
              size="sm"
              onClick={() => void logout()}
            >
              Logout
            </Button>
          </div>
        </div>
      </aside>

      <div className="app-main">
        <header className="topbar">
          <div className="topbar-left">
            <button
              type="button"
              className="topbar-menu-btn"
              onClick={() => setDrawerOpen(true)}
              aria-label="Open navigation"
            >
              <Menu size={18} />
            </button>
            <h1 className="page-title">{title}</h1>
          </div>
          <div className="topbar-right">
            <span className="topbar-meta">{todayLabel} · ETB</span>
            <Badge tone="info">{session.role}</Badge>
          </div>
        </header>

        <main className="page-content">{children}</main>
      </div>
    </div>
  );
}
