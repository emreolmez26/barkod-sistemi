export type ApiResponse<T> = {
  success: boolean;
  message: string;
  data: T;
  errors: string[];
};

export type PagedResult<T> = {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
};

export type PaymentMethod = 'Cash' | 'Card' | 'Split';
export type SaleStatus = 'Completed' | 'Cancelled' | 'Refunded';
export type UserRole = 'Admin' | 'Manager' | 'Cashier';
export type CashTransactionType = 'Opening' | 'CashSale' | 'CashRefund' | 'CashIn' | 'CashOut' | 'ClosingAdjustment';
export type CashSessionStatus = 'Open' | 'Closed';

export type Product = {
  id: number;
  name: string;
  barcode: string;
  purchasePrice: number;
  salePrice: number;
  stockQuantity: number;
  minimumStockQuantity: number;
  categoryId: number;
  categoryName: string;
  isActive: boolean;
};

export type Category = { id: number; name: string; isActive: boolean };
export type SaleItem = {
  id: number;
  productId: number;
  productName: string;
  quantity: number;
  unitPrice: number;
  lineTotal: number;
  refundedQuantity: number;
  refundableQuantity: number;
};

export type Payment = { paymentMethod: PaymentMethod; amount: number; createdAt: string };
export type RefundItem = {
  id: number;
  saleItemId: number;
  productId: number;
  productName: string;
  quantity: number;
  unitPrice: number;
  lineTotal: number;
  returnToStock: boolean;
};
export type Refund = {
  id: number;
  refundNumber: string;
  saleId: number;
  refundDate: string;
  userFullName: string;
  totalAmount: number;
  reason: string;
  paymentMethod: PaymentMethod;
  items: RefundItem[];
  payments: { paymentMethod: PaymentMethod; amount: number }[];
};

export type Sale = {
  id: number;
  saleNumber: string;
  saleDate: string;
  subtotal: number;
  discountAmount: number;
  totalAmount: number;
  paymentMethod: PaymentMethod;
  status: SaleStatus;
  cashier: string;
  items: SaleItem[];
  payments: Payment[];
  refunds: Refund[];
};

export type DailyReport = {
  saleCount: number;
  totalRevenue: number;
  cashTotal: number;
  cardTotal: number;
  averageBasket: number;
  totalProductsSold: number;
};

export type TopProduct = { productId: number; productName: string; quantitySold: number; revenue: number };
export type LowStockProduct = { productId: number; name: string; barcode: string; stockQuantity: number; minimumStockQuantity: number };
export type User = { id: number; fullName: string; email: string; role: UserRole; isActive: boolean };
export type AuthResponse = { token: string; expiresAt: string; user: User };

export type CashRegister = { id: number; name: string; isActive: boolean };
export type CashTransaction = {
  id: number;
  type: CashTransactionType;
  amount: number;
  description: string;
  referenceType?: string | null;
  referenceId?: number | null;
  createdAt: string;
};
export type CashSession = {
  id: number;
  cashRegisterId: number;
  cashRegisterName: string;
  userId: number;
  userFullName: string;
  openedAt: string;
  openingBalance: number;
  closedAt?: string | null;
  expectedCash: number;
  countedCash?: number | null;
  difference?: number | null;
  status: CashSessionStatus;
  cashSales: number;
  cashRefunds: number;
  cashIn: number;
  cashOut: number;
  transactions: CashTransaction[];
};

export type HeldSale = {
  id: number;
  holdNumber: string;
  heldAt: string;
  note?: string | null;
  status: 'Held' | 'Recalled' | 'Cancelled';
  items: {
    productId: number;
    productName: string;
    quantity: number;
    currentStock: number;
    isProductActive: boolean;
  }[];
};
