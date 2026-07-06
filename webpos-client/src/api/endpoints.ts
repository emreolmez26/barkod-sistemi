import { api, unwrap } from './client';
import type { AuthResponse, CashRegister, CashSession, Category, DailyReport, HeldSale, LowStockProduct, PagedResult, PaymentMethod, Product, Refund, Sale, TopProduct, User, UserRole } from '../types/api';

export const authApi = {
  login: (email: string, password: string) => unwrap<AuthResponse>(api.post('/auth/login', { email, password })),
};

export const productApi = {
  list: (params?: Record<string, string | number | boolean | undefined>) => unwrap<PagedResult<Product>>(api.get('/products', { params })),
  byId: (id: number) => unwrap<Product>(api.get(`/products/${id}`)),
  byBarcode: (barcode: string) => unwrap<Product>(api.get(`/products/barcode/${encodeURIComponent(barcode)}`)),
  create: (payload: Omit<Product, 'id' | 'categoryName' | 'isActive'>) => unwrap<Product>(api.post('/products', payload)),
};

export const categoryApi = {
  list: () => unwrap<Category[]>(api.get('/categories')),
  create: (name: string) => unwrap<Category>(api.post('/categories', { name })),
};

export const saleApi = {
  list: () => unwrap<Sale[]>(api.get('/sales')),
  create: (payload: {
    paymentMethod: PaymentMethod;
    discountAmount: number;
    items: { productId: number; quantity: number }[];
    payments?: { paymentMethod: 'Cash' | 'Card'; amount: number }[];
  }) => unwrap<Sale>(api.post('/sales', payload)),
  refund: (saleId: number, payload: { reason: string; paymentMethod: PaymentMethod; items: { saleItemId: number; quantity: number; returnToStock: boolean }[] }) =>
    unwrap<Refund>(api.post(`/sales/${saleId}/refund`, payload)),
};

export const reportApi = {
  today: () => unwrap<DailyReport>(api.get('/reports/today')),
  topProducts: () => unwrap<TopProduct[]>(api.get('/reports/top-products')),
  lowStock: () => unwrap<LowStockProduct[]>(api.get('/reports/low-stock')),
};

export const userApi = {
  list: () => unwrap<User[]>(api.get('/users')),
  create: (payload: { fullName: string; email: string; password: string; role: UserRole }) => unwrap<User>(api.post('/users', payload)),
};

export const cashApi = {
  registers: () => unwrap<CashRegister[]>(api.get('/cash-sessions/registers')),
  active: () => unwrap<CashSession | null>(api.get('/cash-sessions/active')),
  open: (payload: { cashRegisterId: number; openingBalance: number }) => unwrap<CashSession>(api.post('/cash-sessions/open', payload)),
  close: (payload: { countedCash: number }) => unwrap<CashSession>(api.post('/cash-sessions/close', payload)),
  cashIn: (payload: { amount: number; description: string }) => unwrap<CashSession>(api.post('/cash-sessions/cash-in', payload)),
  cashOut: (payload: { amount: number; description: string }) => unwrap<CashSession>(api.post('/cash-sessions/cash-out', payload)),
};

export const heldSaleApi = {
  list: () => unwrap<HeldSale[]>(api.get('/held-sales')),
  hold: (payload: { note?: string | null; items: { productId: number; quantity: number }[] }) => unwrap<HeldSale>(api.post('/held-sales', payload)),
  recall: (id: number) => unwrap<HeldSale>(api.post(`/held-sales/${id}/recall`)),
};
