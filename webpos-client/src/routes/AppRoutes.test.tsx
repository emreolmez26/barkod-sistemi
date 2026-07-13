import { beforeEach, describe, expect, it, vi } from 'vitest';
import { cleanup, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter, useLocation } from 'react-router-dom';
import { AppRoutes } from './AppRoutes';
import { storeSession } from '../features/auth/authStore';

function LocationProbe() {
  const location = useLocation();
  return <output data-testid="location">{location.pathname}{location.search}</output>;
}

function validToken() {
  const payload = btoa(JSON.stringify({ exp: Math.floor(Date.now() / 1000) + 3600 }));
  return `header.${payload}.signature`;
}

describe('mobile routes', () => {
  beforeEach(() => {
    cleanup();
    localStorage.clear();
    vi.stubGlobal('fetch', vi.fn().mockRejectedValue(new Error('offline test')));
  });

  it('redirects an unauthenticated mobile route to login with return url', async () => {
    render(<MemoryRouter initialEntries={['/mobile/stock-count']}><AppRoutes /><LocationProbe /></MemoryRouter>);

    await waitFor(() => expect(screen.getByTestId('location').textContent).toBe('/login?returnUrl=%2Fmobile%2Fstock-count'));
  });

  it('does not show manager operation cards to a cashier', () => {
    storeSession(validToken(), { id: 3, fullName: 'Mobil Kasiyer', email: 'cashier@test', role: 'Cashier', isActive: true });
    render(<MemoryRouter initialEntries={['/mobile']}><AppRoutes /></MemoryRouter>);

    expect(screen.queryByText('Fire / Zayi')).toBeNull();
    expect(screen.queryByText('Stok Sayım')).toBeNull();
    expect(screen.getByText('Ürün Sorgula')).not.toBeNull();
    expect(screen.getByText('Tahsilat')).not.toBeNull();
  });
});
