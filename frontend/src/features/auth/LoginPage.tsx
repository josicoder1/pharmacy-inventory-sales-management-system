import { useState, type FormEvent } from 'react';
import { Navigate, useNavigate, useSearchParams } from 'react-router-dom';
import { ApiError } from '../../api/client';
import { AlertBanner, BrandLogo, Button, InputField } from '../../components/ui';
import { useAuth } from '../../context/AuthContext';
import { homeRouteForRole } from '../../types/auth';

export function LoginPage() {
  const { session, login, pharmacyHeader } = useAuth();
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const reason = searchParams.get('reason');

  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [errorKind, setErrorKind] = useState<'invalid' | 'inactive' | 'generic' | null>(null);

  if (session) {
    return <Navigate to={homeRouteForRole(session.role)} replace />;
  }

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    setErrorMessage(null);
    setErrorKind(null);

    if (!username.trim() || !password) {
      setErrorKind('generic');
      setErrorMessage('Please enter both your username and password.');
      return;
    }

    setSubmitting(true);
    try {
      const nextSession = await login({ username: username.trim(), password });
      navigate(homeRouteForRole(nextSession.role), { replace: true });
    } catch (err) {
      if (err instanceof ApiError) {
        const msg = err.message || 'Unable to sign in.';
        if (msg.toLowerCase().includes('inactive')) {
          setErrorKind('inactive');
          setErrorMessage(msg);
        } else if (err.status === 401) {
          setErrorKind('invalid');
          setErrorMessage(msg);
        } else {
          setErrorKind('generic');
          setErrorMessage(msg);
        }
      } else {
        setErrorKind('generic');
        setErrorMessage('Cannot reach the PharmaCare server. Check that the backend API is running.');
      }
    } finally {
      setSubmitting(false);
    }
  }

  function fillDemoAccount(roleUser: string) {
    setUsername(roleUser);
    setPassword('PharmaCare@123');
    setErrorMessage(null);
    setErrorKind(null);
  }

  return (
    <div className="auth-page">
      <div className="auth-card">
        <div className="auth-brand">
          <BrandLogo size={38} />
          <div>
            <div className="auth-brand-title">PharmaCare</div>
            <div className="auth-brand-sub">{pharmacyHeader}</div>
          </div>
        </div>

        <div>
          <h1 className="page-title" style={{ marginBottom: 4 }}>
            Sign in to your account
          </h1>
          <p className="text-muted">Enter your staff username and password to begin your shift.</p>
        </div>

        {reason === 'expired' && !errorMessage && (
          <AlertBanner tone="warning" title="Session expired">
            Your session ended after 30 minutes of inactivity. Please sign in again to continue.
          </AlertBanner>
        )}

        {errorMessage && errorKind === 'invalid' && (
          <AlertBanner tone="danger" title="Invalid credentials">
            {errorMessage}. Please verify your username and password and try again.
          </AlertBanner>
        )}

        {errorMessage && errorKind === 'inactive' && (
          <AlertBanner tone="warning" title="Account is inactive">
            {errorMessage}. Please contact your Pharmacy Administrator to reactivate your account.
          </AlertBanner>
        )}

        {errorMessage && errorKind === 'generic' && (
          <AlertBanner tone="danger" title="Sign in failed">
            {errorMessage}
          </AlertBanner>
        )}

        <form className="auth-form" onSubmit={(e) => void handleSubmit(e)} noValidate>
          <InputField
            label="Username"
            name="username"
            autoComplete="username"
            placeholder="e.g. admin"
            value={username}
            onChange={(e) => setUsername(e.target.value)}
            helperText="Staff username"
            disabled={submitting}
            error={errorKind === 'invalid' ? 'Check your username' : undefined}
          />

          <InputField
            label="Password"
            name="password"
            type="password"
            autoComplete="current-password"
            placeholder="Enter your password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            helperText="Minimum 8 characters"
            disabled={submitting}
            error={errorKind === 'invalid' ? 'Check your password' : undefined}
          />

          <Button type="submit" variant="primary" fullWidth disabled={submitting}>
            {submitting ? 'Signing in…' : 'Sign In'}
          </Button>
        </form>

        <div style={{ borderTop: '1px solid var(--color-surface-subtle)', paddingTop: 14 }}>
          <div className="field-helper" style={{ marginBottom: 8 }}>
            Development quick-fill accounts:
          </div>
          <div className="auth-quick-roles">
            <Button variant="secondary" size="sm" onClick={() => fillDemoAccount('admin')}>
              Administrator
            </Button>
            <Button variant="secondary" size="sm" onClick={() => fillDemoAccount('pharmacist')}>
              Pharmacist
            </Button>
            <Button variant="secondary" size="sm" onClick={() => fillDemoAccount('cashier')}>
              Cashier
            </Button>
          </div>
        </div>
      </div>
    </div>
  );
}
