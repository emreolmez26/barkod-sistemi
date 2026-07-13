import type { User } from '../../types/api';

const tokenKey = 'webpos.token';
const userKey = 'webpos.user';
const expiresAtKey = 'webpos.expiresAt';

function jwtExpiresAt(token: string): number | null {
  try {
    const payload = token.split('.')[1];
    if (!payload) return null;
    const base64 = payload.replace(/-/g, '+').replace(/_/g, '/');
    const normalized = base64.padEnd(Math.ceil(base64.length / 4) * 4, '=');
    const decoded = JSON.parse(atob(normalized)) as { exp?: number };
    return decoded.exp ? decoded.exp * 1000 : null;
  } catch {
    return null;
  }
}

export function getStoredToken(): string | null {
  const token = localStorage.getItem(tokenKey);
  if (!token) return null;

  const storedExpiry = Date.parse(localStorage.getItem(expiresAtKey) ?? '');
  const expiresAt = Number.isFinite(storedExpiry) ? storedExpiry : jwtExpiresAt(token);
  if (!expiresAt || expiresAt <= Date.now() + 5_000) {
    clearSession();
    return null;
  }

  return token;
}

export function getStoredUser(): User | null {
  if (!getStoredToken()) return null;
  try {
    const raw = localStorage.getItem(userKey);
    return raw ? (JSON.parse(raw) as User) : null;
  } catch {
    clearSession();
    return null;
  }
}

export function storeSession(token: string, user: User, expiresAt?: string): void {
  localStorage.setItem(tokenKey, token);
  localStorage.setItem(userKey, JSON.stringify(user));
  const tokenExpiry = jwtExpiresAt(token);
  localStorage.setItem(expiresAtKey, expiresAt ?? (tokenExpiry ? new Date(tokenExpiry).toISOString() : ''));
}

export function clearSession(): void {
  localStorage.removeItem(tokenKey);
  localStorage.removeItem(userKey);
  localStorage.removeItem(expiresAtKey);
}
