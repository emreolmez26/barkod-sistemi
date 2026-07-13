import type { UserRole } from '../../types/api';

export type MobilePermission =
  | 'CanUseMobileApp'
  | 'CanUseMobileScanner'
  | 'CanUseMobileProductOnboarding'
  | 'CanUseMobileStockCount'
  | 'CanUseMobilePurchaseReceiving'
  | 'CanUseMobileWaste'
  | 'CanUseMobileCustomerCollection'
  | 'CanUseMobileDashboard';

export function hasMobilePermission(role: UserRole | undefined, permission: MobilePermission) {
  if (role === 'Admin' || role === 'Manager') return true;
  if (role !== 'Cashier') return false;
  return permission === 'CanUseMobileApp'
    || permission === 'CanUseMobileScanner'
    || permission === 'CanUseMobileCustomerCollection';
}
