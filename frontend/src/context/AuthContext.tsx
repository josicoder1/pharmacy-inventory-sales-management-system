import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useRef,
  useState,
  type ReactNode,
} from 'react';
import { useNavigate } from 'react-router-dom';
import { apiRequest, registerUnauthorizedHandler, STORAGE_KEY } from '../api/client';
import type {
  AuthSession,
  CurrentUserResponse,
  LoginRequest,
  LoginResponse,
} from '../types/auth';
import type { SystemSettingsResponse } from '../types/admin';

interface AuthContextValue {
  session: AuthSession | null;
  isLoading: boolean;
  pharmacyHeader: string;
  login: (payload: LoginRequest) => Promise<AuthSession>;
  logout: () => Promise<void>;
  refreshPharmacyHeader: () => Promise<void>;
}

const AuthContext = createContext<AuthContextValue | null>(null);

function readStoredSession(): AuthSession | null {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    if (!raw) return null;
    const parsed = JSON.parse(raw) as AuthSession;
    if (!parsed?.accessToken || !parsed?.role) return null;
    return parsed;
  } catch {
    return null;
  }
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const navigate = useNavigate();
  const [session, setSession] = useState<AuthSession | null>(() => readStoredSession());
  const [isLoading, setIsLoading] = useState<boolean>(() => Boolean(readStoredSession()));
  const [pharmacyHeader, setPharmacyHeader] = useState<string>('Haramaya Pharmacy');
  const redirectingRef = useRef(false);

  const clearSession = useCallback(() => {
    localStorage.removeItem(STORAGE_KEY);
    setSession(null);
  }, []);

  const refreshPharmacyHeader = useCallback(async () => {
    try {
      const settings = await apiRequest<SystemSettingsResponse>('/api/settings', {
        skipAuthRedirect: true,
      });
      if (settings.receiptHeader?.trim()) {
        setPharmacyHeader(settings.receiptHeader.trim());
      }
    } catch {
      // Non-critical display label; retain fallback
    }
  }, []);

  useEffect(() => {
    registerUnauthorizedHandler(() => {
      if (redirectingRef.current) return;
      redirectingRef.current = true;
      clearSession();
      navigate('/login?reason=expired', { replace: true });
      window.setTimeout(() => {
        redirectingRef.current = false;
      }, 300);
    });
    return () => registerUnauthorizedHandler(null);
  }, [clearSession, navigate]);

  useEffect(() => {
    const existing = readStoredSession();
    if (!existing) {
      setIsLoading(false);
      return;
    }

    let active = true;
    (async () => {
      try {
        const me = await apiRequest<CurrentUserResponse>('/api/auth/me', {
          skipAuthRedirect: true,
        });
        if (!active) return;
        const hydrated: AuthSession = {
          accessToken: existing.accessToken,
          expiresAtUtc: existing.expiresAtUtc,
          userId: me.userId,
          username: me.username,
          fullName: me.fullName,
          role: me.role,
        };
        localStorage.setItem(STORAGE_KEY, JSON.stringify(hydrated));
        setSession(hydrated);
        await refreshPharmacyHeader();
      } catch {
        if (!active) return;
        clearSession();
        navigate('/login?reason=expired', { replace: true });
      } finally {
        if (active) setIsLoading(false);
      }
    })();

    return () => {
      active = false;
    };
  }, [clearSession, navigate, refreshPharmacyHeader]);

  const login = useCallback(
    async (payload: LoginRequest): Promise<AuthSession> => {
      const res = await apiRequest<LoginResponse>('/api/auth/login', {
        method: 'POST',
        body: payload,
        skipAuthRedirect: true,
      });
      const nextSession: AuthSession = {
        accessToken: res.accessToken,
        expiresAtUtc: res.expiresAtUtc,
        userId: res.userId,
        username: res.username,
        fullName: res.fullName,
        role: res.role,
      };
      localStorage.setItem(STORAGE_KEY, JSON.stringify(nextSession));
      setSession(nextSession);
      void refreshPharmacyHeader();
      return nextSession;
    },
    [refreshPharmacyHeader],
  );

  const logout = useCallback(async () => {
    try {
      await apiRequest<void>('/api/auth/logout', {
        method: 'POST',
        skipAuthRedirect: true,
      });
    } catch {
      // Clear local session even if server session already expired
    } finally {
      clearSession();
      navigate('/login', { replace: true });
    }
  }, [clearSession, navigate]);

  return (
    <AuthContext.Provider
      value={{ session, isLoading, pharmacyHeader, login, logout, refreshPharmacyHeader }}
    >
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used within AuthProvider');
  return ctx;
}
