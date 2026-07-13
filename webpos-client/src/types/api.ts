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

export type PaymentMethod = 'Cash' | 'Card' | 'Split' | 'OnAccount';
export type SaleStatus = 'Completed' | 'Cancelled' | 'Refunded';
export type UserRole = 'Admin' | 'Manager' | 'Cashier';
export type CashTransactionType = 'Opening' | 'CashSale' | 'CashRefund' | 'CashIn' | 'CashOut' | 'ClosingAdjustment';
export type CashSessionStatus = 'Open' | 'Closed';
export type CustomerType = 'Individual' | 'Corporate';
export type CustomerCollectionMethod = 'Cash' | 'BankTransfer' | 'Card' | 'Other';
export type CustomerTransactionType = 'CreditSale' | 'Collection' | 'SaleRefund' | 'AdjustmentDebit' | 'AdjustmentCredit';
export type SupplierPaymentMethod = 'Cash' | 'BankTransfer' | 'Card' | 'Other';
export type PurchasePaymentStatus = 'Unpaid' | 'PartiallyPaid' | 'Paid';
export type PurchaseStatus = 'Completed' | 'PartiallyReturned' | 'FullyReturned' | 'Cancelled';
export type SupplierTransactionType = 'Purchase' | 'Payment' | 'PurchaseReturn' | 'AdjustmentDebit' | 'AdjustmentCredit';
export type ProductImportDuplicateStrategy = 'Skip' | 'PriceUpdate' | 'PriceAndStockUpdate' | 'UpdateAllowedFields';
export type BarcodeType = 'Retail' | 'Package' | 'Internal' | 'Weighted' | 'Supplier' | 'Other';
export type StockCountStatus = 'Open' | 'Completed' | 'Cancelled';
export type WasteReason = 'Spoiled' | 'Broken' | 'Expired' | 'Lost' | 'Other';

export type Product = {
  id: number;
  name: string;
  barcode: string;
  brand: string;
  unit: string;
  purchasePrice: number;
  salePrice: number;
  stockQuantity: number;
  minimumStockQuantity: number;
  categoryId: number;
  categoryName: string;
  catalogProductId?: number | null;
  isActive: boolean;
};

export type BarcodeLookup = Product & {
  productId: number;
  productName: string;
  barcodeType: BarcodeType;
  unitMultiplier: number;
  isPrimary: boolean;
};

export type MobileProductLookup = {
  productId: number;
  productName: string;
  barcode: string;
  barcodeType: BarcodeType;
  unitMultiplier: number;
  isPrimary: boolean;
  salePrice: number;
  purchasePrice?: number | null;
  stockQuantity: number;
  minimumStockQuantity: number;
  categoryName: string;
  isActive: boolean;
  brand: string;
  unit: string;
};

export type StockCountItem = {
  id: number;
  productId: number;
  productName: string;
  expectedQuantity: number;
  countedQuantity: number;
  enteredQuantity: number;
  scannedBarcode: string;
  barcodeType: BarcodeType;
  unitMultiplier: number;
  unit: string;
  updatedAt: string;
};

export type StockCount = {
  id: number;
  name: string;
  status: StockCountStatus;
  startedAt: string;
  completedAt?: string | null;
  totalItems: number;
  items: StockCountItem[];
};

export type WasteRecord = {
  id: number;
  productId: number;
  productName: string;
  quantity: number;
  enteredQuantity: number;
  scannedBarcode: string;
  barcodeType: BarcodeType;
  unitMultiplier: number;
  reason: WasteReason;
  note?: string | null;
  createdAt: string;
};

export type MobileDashboard = {
  todayRevenue: number;
  todaySaleCount: number;
  cashSales: number;
  cardSales: number;
  creditSales: number;
  todayCollections: number;
  criticalStockCount: number;
  overdueReceivable: number;
  totalSupplierDebt: number;
};

export type ProductBarcode = {
  id: number;
  productId: number;
  barcode: string;
  barcodeType: BarcodeType;
  unitMultiplier: number;
  isPrimary: boolean;
  isActive: boolean;
  description?: string | null;
  createdAt: string;
  updatedAt?: string | null;
};

export type CatalogProduct = {
  id: number;
  barcode: string;
  name: string;
  brand: string;
  defaultCategoryName: string;
  unit: string;
  packageInfo?: string | null;
  imageUrl?: string | null;
  dataSource: string;
  verificationStatus: string;
};

export type ProductImportRow = {
  rowNumber: number;
  productCode?: string | null;
  barcode: string;
  name: string;
  brand?: string | null;
  category?: string | null;
  purchasePrice: number;
  salePrice: number;
  stockQuantity: number;
  minimumStockQuantity: number;
  unit?: string | null;
  isActive: boolean;
  barcode2?: string | null;
  barcode3?: string | null;
  packageBarcode?: string | null;
  packageMultiplier?: number | null;
  supplierBarcode?: string | null;
};

export type ProductImportJob = {
  id: number;
  importKey: string;
  fileName: string;
  status: string;
  totalRows: number;
  successfulRows: number;
  failedRows: number;
  skippedRows: number;
  updatedRows: number;
  createdAt: string;
  completedAt?: string | null;
  errors: { rowNumber: number; barcode: string; productName: string; errorCode: string; errorMessage: string }[];
};

export type ProductOnboardingSession = {
  id: number;
  name: string;
  status: string;
  startedAt: string;
  completedAt?: string | null;
  totalEntries: number;
};

export type ProductOnboardingEntry = {
  id: number;
  productId?: number | null;
  barcode: string;
  quantity: number;
  salePrice: number;
  createdAt: string;
  unitMultiplier: number;
  barcodeType: string;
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
  customerId?: number | null;
  customerName?: string | null;
  dueDate?: string | null;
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
export type PurchaseReport = {
  startDate: string;
  endDate: string;
  totalPurchases: number;
  supplierPayments: number;
  purchaseReturns: number;
  totalSupplierDebt: number;
  supplierPurchases: { supplierId: number; supplierName: string; totalAmount: number }[];
  topPurchasedProducts: { productId: number; productName: string; quantityPurchased: number; totalAmount: number }[];
};
export type CustomerReport = {
  totalReceivable: number;
  overdueReceivable: number;
  todayCollections: number;
  customerBalances: { customerId: number; customerName: string; phone: string; balance: number }[];
  overdueReceivables: { customerId: number; customerName: string; amount: number; dueDate: string }[];
};
export type User = { id: number; fullName: string; email: string; role: UserRole; isActive: boolean };
export type AuthResponse = { token: string; expiresAt: string; user: User };

export type Customer = {
  id: number;
  code: string;
  name: string;
  customerType: CustomerType;
  phone?: string | null;
  email?: string | null;
  taxOffice?: string | null;
  taxNumber?: string | null;
  address?: string | null;
  notes?: string | null;
  creditLimit?: number | null;
  isActive: boolean;
  currentBalance: number;
  availableLimit: number;
};

export type CustomerCollection = {
  id: number;
  customerId: number;
  collectionDate: string;
  paymentMethod: CustomerCollectionMethod;
  amount: number;
  referenceNumber?: string | null;
  description?: string | null;
};

export type CustomerTransaction = {
  id: number;
  transactionType: CustomerTransactionType;
  debit: number;
  credit: number;
  balanceAfter: number;
  referenceType: string;
  referenceId?: number | null;
  description: string;
  dueDate?: string | null;
  createdAt: string;
};

export type CustomerDetail = {
  customer: Customer;
  summary: {
    id: number;
    code: string;
    name: string;
    currentBalance: number;
    totalSales: number;
    totalCreditSales: number;
    totalCollections: number;
    totalRefunds: number;
    overdueBalance: number;
  };
  sales: Sale[];
  collections: CustomerCollection[];
  transactions: CustomerTransaction[];
};

export type Supplier = {
  id: number;
  code: string;
  name: string;
  contactPerson?: string | null;
  phone?: string | null;
  email?: string | null;
  taxOffice?: string | null;
  taxNumber?: string | null;
  address?: string | null;
  notes?: string | null;
  isActive: boolean;
  currentBalance: number;
};

export type SupplierPayment = {
  id: number;
  supplierId: number;
  purchaseId?: number | null;
  paymentDate: string;
  paymentMethod: SupplierPaymentMethod;
  amount: number;
  referenceNumber?: string | null;
  description?: string | null;
};

export type SupplierTransaction = {
  id: number;
  transactionType: SupplierTransactionType;
  debit: number;
  credit: number;
  balanceAfter: number;
  referenceType: string;
  referenceId?: number | null;
  description: string;
  createdAt: string;
};

export type SupplierDetail = {
  supplier: Supplier;
  summary: {
    id: number;
    code: string;
    name: string;
    currentBalance: number;
    totalPurchases: number;
    totalPayments: number;
    totalReturns: number;
  };
  purchases: PurchaseList[];
  payments: SupplierPayment[];
  transactions: SupplierTransaction[];
};

export type PurchaseList = {
  id: number;
  purchaseNumber: string;
  purchaseDate: string;
  supplierId: number;
  supplierName: string;
  documentNumber?: string | null;
  totalAmount: number;
  paidAmount: number;
  remainingAmount: number;
  paymentStatus: PurchasePaymentStatus;
  purchaseStatus: PurchaseStatus;
};

export type PurchaseItem = {
  id: number;
  productId: number;
  productName: string;
  quantity: number;
  unitCost: number;
  discountAmount: number;
  taxRate: number;
  taxAmount: number;
  lineTotal: number;
  returnedQuantity: number;
  returnableQuantity: number;
  enteredQuantity: number;
  scannedBarcode?: string | null;
  unitMultiplier?: number | null;
};

export type PurchaseReturn = {
  id: number;
  returnNumber: string;
  purchaseId: number;
  returnDate: string;
  totalAmount: number;
  reason: string;
  items: {
    id: number;
    purchaseItemId: number;
    productId: number;
    productName: string;
    quantity: number;
    unitCost: number;
    lineTotal: number;
  }[];
};

export type Purchase = PurchaseList & {
  subtotal: number;
  discountAmount: number;
  taxAmount: number;
  notes?: string | null;
  cashier: string;
  items: PurchaseItem[];
  payments: SupplierPayment[];
  returns: PurchaseReturn[];
};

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
