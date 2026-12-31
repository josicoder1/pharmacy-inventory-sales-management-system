import { Link } from 'react-router-dom';
import { useAuth } from '../../context/AuthContext';
import { AlertsPanel } from './AlertsPanel';
import './inventory.css';

export function PharmacistHomePage() {
  const { session } = useAuth();
  return (
    <div className="inv-page">
      <div>
        <h1 className="page-title">Welcome{session?.fullName ? `, ${session.fullName}` : ''}</h1>
        <p className="text-muted">Today's stock alerts and shortcuts.</p>
      </div>
      <div className="inv-actions">
        <Link className="btn btn-primary btn-sm" to="/pos">New Sale (POS)</Link>
        <Link className="btn btn-secondary btn-sm" to="/receive-stock">Receive Stock</Link>
        <Link className="btn btn-secondary btn-sm" to="/stock">Stock &amp; Batches</Link>
        <Link className="btn btn-secondary btn-sm" to="/stocktake">Stocktake</Link>
        <Link className="btn btn-secondary btn-sm" to="/reports">Daily Sales Report</Link>
      </div>
      <AlertsPanel />
    </div>
  );
}
