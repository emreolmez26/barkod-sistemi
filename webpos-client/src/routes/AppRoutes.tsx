import type { ReactNode } from 'react';
import { Navigate, Route, Routes, useLocation } from 'react-router-dom';
import { AppLayout } from '../layouts/AppLayout';
import { MobileLayout } from '../layouts/MobileLayout';
import { getStoredUser } from '../features/auth/authStore';
import { hasMobilePermission, type MobilePermission } from '../features/mobile/permissions';
import { LoginPage } from '../pages/LoginPage';
import { PosPage } from '../pages/PosPage';
import { DashboardPage } from '../pages/DashboardPage';
import { ProductsPage } from '../pages/ProductsPage';
import { ProductImportPage } from '../pages/ProductImportPage';
import { ProductLabelsPage } from '../pages/ProductLabelsPage';
import { ProductOnboardingPage } from '../pages/ProductOnboardingPage';
import { CategoriesPage } from '../pages/CategoriesPage';
import { SalesPage } from '../pages/SalesPage';
import { CashPage } from '../pages/CashPage';
import { ReportsPage } from '../pages/ReportsPage';
import { UsersPage } from '../pages/UsersPage';
import { SuppliersPage } from '../pages/SuppliersPage';
import { PurchasesPage } from '../pages/PurchasesPage';
import { CustomersPage } from '../pages/CustomersPage';
import { MobileHomePage } from '../pages/mobile/MobileHomePage';
import { MobileProductLookupPage } from '../pages/mobile/MobileProductLookupPage';
import { MobileStockCountPage } from '../pages/mobile/MobileStockCountPage';
import { MobilePurchaseReceivingPage } from '../pages/mobile/MobilePurchaseReceivingPage';
import { MobileWastePage } from '../pages/mobile/MobileWastePage';
import { MobileCustomerCollectionPage } from '../pages/mobile/MobileCustomerCollectionPage';
import { MobileDashboardPage } from '../pages/mobile/MobileDashboardPage';

function ProtectedRoute() {
  const location = useLocation();
  return getStoredUser() ? <AppLayout /> : <Navigate to={`/login?returnUrl=${encodeURIComponent(location.pathname)}`} replace />;
}

function ProtectedMobileRoute() {
  const location = useLocation();
  const user = getStoredUser();
  return user && hasMobilePermission(user.role, 'CanUseMobileApp')
    ? <MobileLayout />
    : <Navigate to={`/login?returnUrl=${encodeURIComponent(location.pathname)}`} replace />;
}

function MobilePermissionRoute({ permission, children }: { permission: MobilePermission; children: ReactNode }) {
  const user = getStoredUser();
  return hasMobilePermission(user?.role, permission) ? children : <Navigate to="/mobile" replace />;
}

export function AppRoutes() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route element={<ProtectedRoute />}>
        <Route path="/" element={<PosPage />} />
        <Route path="/dashboard" element={<DashboardPage />} />
        <Route path="/products" element={<ProductsPage />} />
        <Route path="/products/import" element={<ProductImportPage />} />
        <Route path="/products/labels" element={<ProductLabelsPage />} />
        <Route path="/categories" element={<CategoriesPage />} />
        <Route path="/customers" element={<CustomersPage />} />
        <Route path="/suppliers" element={<SuppliersPage />} />
        <Route path="/purchases" element={<PurchasesPage />} />
        <Route path="/sales" element={<SalesPage />} />
        <Route path="/cash" element={<CashPage />} />
        <Route path="/reports" element={<ReportsPage />} />
        <Route path="/users" element={<UsersPage />} />
      </Route>
      <Route path="/mobile" element={<ProtectedMobileRoute />}>
        <Route index element={<MobileHomePage />} />
        <Route path="product-lookup" element={<MobilePermissionRoute permission="CanUseMobileScanner"><MobileProductLookupPage /></MobilePermissionRoute>} />
        <Route path="product-onboarding" element={<MobilePermissionRoute permission="CanUseMobileProductOnboarding"><ProductOnboardingPage /></MobilePermissionRoute>} />
        <Route path="stock-count" element={<MobilePermissionRoute permission="CanUseMobileStockCount"><MobileStockCountPage /></MobilePermissionRoute>} />
        <Route path="purchase-receiving" element={<MobilePermissionRoute permission="CanUseMobilePurchaseReceiving"><MobilePurchaseReceivingPage /></MobilePermissionRoute>} />
        <Route path="waste" element={<MobilePermissionRoute permission="CanUseMobileWaste"><MobileWastePage /></MobilePermissionRoute>} />
        <Route path="customer-collection" element={<MobilePermissionRoute permission="CanUseMobileCustomerCollection"><MobileCustomerCollectionPage /></MobilePermissionRoute>} />
        <Route path="dashboard" element={<MobilePermissionRoute permission="CanUseMobileDashboard"><MobileDashboardPage /></MobilePermissionRoute>} />
      </Route>
    </Routes>
  );
}
