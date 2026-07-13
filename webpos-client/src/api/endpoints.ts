import { api, unwrap } from './client';
import type { AuthResponse, BarcodeLookup, BarcodeType, CashRegister, CashSession, CatalogProduct, Category, Customer, CustomerCollection, CustomerCollectionMethod, CustomerDetail, CustomerReport, DailyReport, HeldSale, LowStockProduct, MobileDashboard, MobileProductLookup, PagedResult, PaymentMethod, Product, ProductBarcode, ProductImportDuplicateStrategy, ProductImportJob, ProductImportRow, ProductOnboardingEntry, ProductOnboardingSession, Purchase, PurchaseList, PurchaseReport, PurchaseReturn, Refund, Sale, StockCount, StockCountItem, Supplier, SupplierDetail, SupplierPayment, SupplierPaymentMethod, TopProduct, User, UserRole, WasteReason, WasteRecord } from '../types/api';

type IdempotentPayload = { idempotencyKey?: string };

function newIdempotencyKey() {
  return crypto.randomUUID();
}

function idempotencyConfig(key?: string) {
  return { headers: { 'Idempotency-Key': key ?? newIdempotencyKey() } };
}

const healthBaseUrl = (api.defaults.baseURL ?? '').replace(/\/api\/?$/, '');

export const healthApi = {
  ready: async () => {
    const response = await fetch(`${healthBaseUrl}/health/ready`);
    if (response.status === 503) return 'NotReady' as const;
    if (!response.ok) return 'Disconnected' as const;
    return 'Ready' as const;
  },
};

export const authApi = {
  login: (email: string, password: string) => unwrap<AuthResponse>(api.post('/auth/login', { email, password })),
};

export const productApi = {
  list: (params?: Record<string, string | number | boolean | undefined>) => unwrap<PagedResult<Product>>(api.get('/products', { params })),
  byId: (id: number) => unwrap<Product>(api.get(`/products/${id}`)),
  byBarcode: (barcode: string) => unwrap<BarcodeLookup>(api.get(`/products/barcode/${encodeURIComponent(barcode)}`)),
  mobileByBarcode: (barcode: string) => unwrap<MobileProductLookup>(api.get(`/products/mobile/barcode/${encodeURIComponent(barcode)}`)),
  create: (payload: Omit<Product, 'id' | 'categoryName' | 'isActive'>) => unwrap<Product>(api.post('/products', payload)),
  quickCreate: (payload: Omit<Product, 'id' | 'categoryName' | 'isActive'>) => unwrap<Product>(api.post('/products/quick-create-from-barcode', payload)),
  generateBarcode: () => unwrap<{ barcode: string }>(api.get('/products/generate-barcode')),
  barcodes: (productId: number) => unwrap<ProductBarcode[]>(api.get(`/products/${productId}/barcodes`)),
  addBarcode: (productId: number, payload: { barcode: string; barcodeType: BarcodeType; unitMultiplier: number; isPrimary: boolean; description?: string | null }) =>
    unwrap<ProductBarcode>(api.post(`/products/${productId}/barcodes`, payload)),
  updateBarcode: (productId: number, barcodeId: number, payload: { barcode: string; barcodeType: BarcodeType; unitMultiplier: number; isPrimary: boolean; isActive: boolean; description?: string | null }) =>
    unwrap<ProductBarcode>(api.put(`/products/${productId}/barcodes/${barcodeId}`, payload)),
  deactivateBarcode: (productId: number, barcodeId: number) => unwrap<{ id: number }>(api.patch(`/products/${productId}/barcodes/${barcodeId}/deactivate`)),
  setPrimaryBarcode: (productId: number, barcodeId: number) => unwrap<ProductBarcode>(api.patch(`/products/${productId}/barcodes/${barcodeId}/set-primary`)),
  generateProductBarcode: (productId: number) => unwrap<ProductBarcode>(api.post(`/products/${productId}/generate-barcode`)),
  recordLabelsGenerated: (productIds: number[]) => unwrap<{ count: number }>(api.post('/products/barcode-labels/generated', productIds)),
};

export const catalogProductApi = {
  list: (params?: Record<string, string | number | undefined>) => unwrap<PagedResult<CatalogProduct>>(api.get('/catalog-products', { params })),
  byBarcode: (barcode: string) => unwrap<CatalogProduct>(api.get(`/catalog-products/barcode/${encodeURIComponent(barcode)}`)),
};

export const productImportApi = {
  template: async () => (await api.get('/product-imports/template', { responseType: 'blob' })).data as Blob,
  exportProducts: async () => (await api.get('/product-imports/export', { responseType: 'blob' })).data as Blob,
  finalize: (payload: { importKey: string; fileName: string; duplicateStrategy: ProductImportDuplicateStrategy; rows: ProductImportRow[] }) =>
    unwrap<ProductImportJob>(api.post('/product-imports/finalize', payload, idempotencyConfig(payload.importKey))),
};

export const productOnboardingApi = {
  sessions: () => unwrap<ProductOnboardingSession[]>(api.get('/product-onboarding/sessions')),
  createSession: (payload: { name: string }) => unwrap<ProductOnboardingSession>(api.post('/product-onboarding/sessions', payload)),
  addEntry: (sessionId: number, payload: { productId?: number | null; barcode: string; quantity: number; salePrice: number; unitMultiplier?: number; barcodeType?: string }) =>
    unwrap<ProductOnboardingEntry>(api.post(`/product-onboarding/sessions/${sessionId}/entries`, payload)),
  complete: (sessionId: number) => unwrap<ProductOnboardingSession>(api.post(`/product-onboarding/sessions/${sessionId}/complete`)),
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
    items: { productId: number; quantity: number; scannedBarcode?: string | null; unitMultiplier?: number | null }[];
    payments?: { paymentMethod: 'Cash' | 'Card' | 'OnAccount'; amount: number }[];
    customerId?: number | null;
    dueDate?: string | null;
  } & IdempotentPayload) => {
    const { idempotencyKey, ...body } = payload;
    return unwrap<Sale>(api.post('/sales', body, idempotencyConfig(idempotencyKey)));
  },
  refund: (saleId: number, payload: { reason: string; paymentMethod: PaymentMethod; items: { saleItemId: number; quantity: number; returnToStock: boolean }[] } & IdempotentPayload) => {
    const { idempotencyKey, ...body } = payload;
    return unwrap<Refund>(api.post(`/sales/${saleId}/refund`, body, idempotencyConfig(idempotencyKey)));
  },
};

export const reportApi = {
  mobileDashboard: () => unwrap<MobileDashboard>(api.get('/reports/mobile-dashboard')),
  today: () => unwrap<DailyReport>(api.get('/reports/today')),
  topProducts: () => unwrap<TopProduct[]>(api.get('/reports/top-products')),
  lowStock: () => unwrap<LowStockProduct[]>(api.get('/reports/low-stock')),
  purchasesSummary: () => unwrap<PurchaseReport>(api.get('/reports/purchases-summary')),
  customersSummary: () => unwrap<CustomerReport>(api.get('/reports/customers-summary')),
};

export const stockCountApi = {
  open: () => unwrap<StockCount[]>(api.get('/stock-counts/open')),
  byId: (id: number) => unwrap<StockCount>(api.get(`/stock-counts/${id}`)),
  create: (name: string) => unwrap<StockCount>(api.post('/stock-counts', { name })),
  countByBarcode: (id: number, barcode: string, quantity: number) =>
    unwrap<StockCountItem>(api.put(`/stock-counts/${id}/items/by-barcode`, { barcode, quantity })),
  complete: (id: number) => unwrap<StockCount>(api.post(`/stock-counts/${id}/complete`)),
};

export const wasteApi = {
  create: (payload: { barcode: string; quantity: number; reason: WasteReason; note?: string | null } & IdempotentPayload) => {
    const { idempotencyKey, ...body } = payload;
    return unwrap<WasteRecord>(api.post('/waste', body, idempotencyConfig(idempotencyKey)));
  },
};

export const userApi = {
  list: () => unwrap<User[]>(api.get('/users')),
  create: (payload: { fullName: string; email: string; password: string; role: UserRole }) => unwrap<User>(api.post('/users', payload)),
};

export const supplierApi = {
  list: (params?: Record<string, string | number | boolean | undefined>) => unwrap<PagedResult<Supplier>>(api.get('/suppliers', { params })),
  active: () => unwrap<Supplier[]>(api.get('/suppliers/active')),
  byId: (id: number) => unwrap<SupplierDetail>(api.get(`/suppliers/${id}`)),
  create: (payload: Omit<Supplier, 'id' | 'currentBalance' | 'isActive'>) => unwrap<Supplier>(api.post('/suppliers', payload)),
  update: (id: number, payload: Omit<Supplier, 'id' | 'currentBalance'>) => unwrap<Supplier>(api.put(`/suppliers/${id}`, payload)),
  payment: (id: number, payload: { purchaseId?: number | null; paymentDate?: string | null; paymentMethod: SupplierPaymentMethod; amount: number; referenceNumber?: string | null; description?: string | null } & IdempotentPayload) => {
    const { idempotencyKey, ...body } = payload;
    return unwrap<SupplierPayment>(api.post(`/suppliers/${id}/payments`, body, idempotencyConfig(idempotencyKey)));
  },
};

export const customerApi = {
  list: (params?: Record<string, string | number | boolean | undefined>) => unwrap<PagedResult<Customer>>(api.get('/customers', { params })),
  active: (search?: string) => unwrap<Customer[]>(api.get('/customers/active', { params: { search } })),
  byId: (id: number) => unwrap<CustomerDetail>(api.get(`/customers/${id}`)),
  create: (payload: Omit<Customer, 'id' | 'currentBalance' | 'availableLimit' | 'isActive'>) => unwrap<Customer>(api.post('/customers', payload)),
  update: (id: number, payload: Omit<Customer, 'id' | 'currentBalance' | 'availableLimit'>) => unwrap<Customer>(api.put(`/customers/${id}`, payload)),
  collection: (id: number, payload: { collectionDate?: string | null; paymentMethod: CustomerCollectionMethod; amount: number; referenceNumber?: string | null; description?: string | null } & IdempotentPayload) => {
    const { idempotencyKey, ...body } = payload;
    return unwrap<CustomerCollection>(api.post(`/customers/${id}/collections`, body, idempotencyConfig(idempotencyKey)));
  },
};

export const purchaseApi = {
  list: (params?: Record<string, string | number | undefined>) => unwrap<PagedResult<PurchaseList>>(api.get('/purchases', { params })),
  byId: (id: number) => unwrap<Purchase>(api.get(`/purchases/${id}`)),
  create: (payload: {
    supplierId: number;
    purchaseDate?: string | null;
    documentNumber?: string | null;
    notes?: string | null;
    initialPaymentAmount: number;
    initialPaymentMethod?: SupplierPaymentMethod | null;
    items: { productId: number; quantity: number; unitCost: number; discountAmount: number; taxRate: number; scannedBarcode?: string | null; unitMultiplier?: number | null }[];
  } & IdempotentPayload) => {
    const { idempotencyKey, ...body } = payload;
    return unwrap<Purchase>(api.post('/purchases', body, idempotencyConfig(idempotencyKey)));
  },
  payment: (id: number, payload: { paymentDate?: string | null; paymentMethod: SupplierPaymentMethod; amount: number; referenceNumber?: string | null; description?: string | null } & IdempotentPayload) => {
    const { idempotencyKey, ...body } = payload;
    return unwrap<SupplierPayment>(api.post(`/purchases/${id}/payments`, body, idempotencyConfig(idempotencyKey)));
  },
  return: (id: number, payload: { reason: string; returnDate?: string | null; items: { purchaseItemId: number; quantity: number }[] } & IdempotentPayload) => {
    const { idempotencyKey, ...body } = payload;
    return unwrap<PurchaseReturn>(api.post(`/purchases/${id}/returns`, body, idempotencyConfig(idempotencyKey)));
  },
};

export const cashApi = {
  registers: () => unwrap<CashRegister[]>(api.get('/cash-sessions/registers')),
  active: () => unwrap<CashSession | null>(api.get('/cash-sessions/active')),
  open: (payload: { cashRegisterId: number; openingBalance: number }) => unwrap<CashSession>(api.post('/cash-sessions/open', payload)),
  close: (payload: { countedCash: number } & IdempotentPayload) => {
    const { idempotencyKey, ...body } = payload;
    return unwrap<CashSession>(api.post('/cash-sessions/close', body, idempotencyConfig(idempotencyKey)));
  },
  cashIn: (payload: { amount: number; description: string } & IdempotentPayload) => {
    const { idempotencyKey, ...body } = payload;
    return unwrap<CashSession>(api.post('/cash-sessions/cash-in', body, idempotencyConfig(idempotencyKey)));
  },
  cashOut: (payload: { amount: number; description: string } & IdempotentPayload) => {
    const { idempotencyKey, ...body } = payload;
    return unwrap<CashSession>(api.post('/cash-sessions/cash-out', body, idempotencyConfig(idempotencyKey)));
  },
};

export const heldSaleApi = {
  list: () => unwrap<HeldSale[]>(api.get('/held-sales')),
  hold: (payload: { note?: string | null; items: { productId: number; quantity: number }[] }) => unwrap<HeldSale>(api.post('/held-sales', payload)),
  recall: (id: number) => unwrap<HeldSale>(api.post(`/held-sales/${id}/recall`)),
};
