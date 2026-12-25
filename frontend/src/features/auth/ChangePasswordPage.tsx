import { useState, type FormEvent } from 'react';
import { useNavigate } from 'react-router-dom';
import { ApiError, apiRequest } from '../../api/client';
import { ForbiddenView } from '../../components/layout/ProtectedRoute';
import { AlertBanner, Button, InputField, useToast } from '../../components/ui';
import { useAuth } from '../../context/AuthContext';
import { homeRouteForRole } from '../../types/auth';

export function ChangePasswordPage() {
  const { session } = useAuth();
  const navigate = useNavigate();
  const { showToast } = useToast();

  const [currentPassword, setCurrentPassword] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);

  if (!session) return null;

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    setErrorMessage(null);
    setSuccessMessage(null);

    if (currentPassword.length < 8) {
      setErrorMessage('Current password must be at least 8 characters long.');
      return;
    }
    if (newPassword.length < 8) {
      setErrorMessage('New password must be at least 8 characters long.');
      return;
    }
    if (newPassword === currentPassword) {
      setErrorMessage('New password must be different from the current password.');
      return;
    }
    if (newPassword !== confirmPassword) {
      setErrorMessage('Confirm password must match the new password.');
      return;
    }

    setSubmitting(true);
    try {
      await apiRequest<void>('/api/auth/change-password', {
        method: 'POST',
        body: { currentPassword, newPassword },
        skipAuthRedirect: true,
      });
      setCurrentPassword('');
      setNewPassword('');
      setConfirmPassword('');
      setSuccessMessage('Your password has been updated successfully.');
      showToast('Password updated successfully.', 'success');
    } catch (err) {
      if (err instanceof ApiError) {
        setErrorMessage(err.message);
      } else {
        setErrorMessage('Failed to update password. Please try again.');
      }
    } finally {
      setSubmitting(false);
    }
  }

  const backLabel =
    session.role === 'Cashier'
      ? 'Back to POS'
      : session.role === 'Pharmacist'
        ? 'Back to Workspace'
        : 'Back to Dashboard';

  return (
    <div style={{ maxWidth: 520 }}>
      <div className="card form-stack">
        <div>
          <h2 className="section-title" style={{ marginBottom: 4 }}>
            Change Your Password
          </h2>
          <p className="text-muted">
            Signed in as <strong>{session.fullName}</strong> (<span className="mono">{session.username}</span>)
          </p>
        </div>

        {errorMessage && (
          <AlertBanner tone="danger" title="Password update failed">
            {errorMessage}
          </AlertBanner>
        )}

        {successMessage && (
          <AlertBanner tone="success" title="Password changed">
            {successMessage}
          </AlertBanner>
        )}

        <form className="form-stack" onSubmit={(e) => void handleSubmit(e)} noValidate>
          <InputField
            label="Current Password"
            type="password"
            autoComplete="current-password"
            value={currentPassword}
            onChange={(e) => setCurrentPassword(e.target.value)}
            helperText="Verified against your current account password"
            disabled={submitting}
          />

          <InputField
            label="New Password"
            type="password"
            autoComplete="new-password"
            value={newPassword}
            onChange={(e) => setNewPassword(e.target.value)}
            helperText="Minimum 8 characters, different from current"
            disabled={submitting}
          />

          <InputField
            label="Confirm New Password"
            type="password"
            autoComplete="new-password"
            value={confirmPassword}
            onChange={(e) => setConfirmPassword(e.target.value)}
            helperText="Must match new password"
            error={
              confirmPassword.length > 0 && confirmPassword !== newPassword
                ? 'Passwords do not match'
                : undefined
            }
            disabled={submitting}
          />

          <div style={{ display: 'flex', gap: 10, paddingTop: 4 }}>
            <Button type="submit" variant="primary" disabled={submitting}>
              {submitting ? 'Updating…' : 'Update Password'}
            </Button>
            <Button
              variant="secondary"
              onClick={() => navigate(homeRouteForRole(session.role))}
              disabled={submitting}
            >
              {backLabel}
            </Button>
          </div>
        </form>
      </div>
    </div>
  );
}

export function ForbiddenPage() {
  const { session } = useAuth();
  if (!session) return null;
  return <ForbiddenView requiredRoles={['Administrator']} role={session.role} />;
}
