import type { User } from '../../types/api';

export function getStoredUser(): User | null {
  const raw = localStorage.getItem('webpos.user');
  return raw ? (JSON.parse(raw) as User) : null;
}

export function storeSession(token: string, user: User): void {
  localStorage.setItem('webpos.token', token);
  localStorage.setItem('webpos.user', JSON.stringify(user));
}

export function clearSession(): void {
  localStorage.removeItem('webpos.token');
  localStorage.removeItem('webpos.user');
}
