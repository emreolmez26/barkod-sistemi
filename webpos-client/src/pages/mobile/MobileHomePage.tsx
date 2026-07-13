import { ClipboardCheck, Gauge, PackagePlus, ReceiptText, ScanBarcode, Trash2, UserRoundCheck } from 'lucide-react';
import { Link } from 'react-router-dom';
import { getStoredUser } from '../../features/auth/authStore';
import { hasMobilePermission, type MobilePermission } from '../../features/mobile/permissions';

const operations: { to: string; label: string; detail: string; permission: MobilePermission; icon: typeof ScanBarcode }[] = [
  { to: '/mobile/product-lookup', label: 'Ürün Sorgula', detail: 'Barkod, fiyat ve stok', permission: 'CanUseMobileScanner', icon: ScanBarcode },
  { to: '/mobile/product-onboarding', label: 'Hızlı Ürün Kurulumu', detail: 'Raf raf ürün ekle', permission: 'CanUseMobileProductOnboarding', icon: PackagePlus },
  { to: '/mobile/stock-count', label: 'Stok Sayım', detail: 'Barkodla hızlı sayım', permission: 'CanUseMobileStockCount', icon: ClipboardCheck },
  { to: '/mobile/purchase-receiving', label: 'Mal Kabul', detail: 'Alış taslağı oluştur', permission: 'CanUseMobilePurchaseReceiving', icon: ReceiptText },
  { to: '/mobile/waste', label: 'Fire / Zayi', detail: 'Stok kaybı kaydet', permission: 'CanUseMobileWaste', icon: Trash2 },
  { to: '/mobile/customer-collection', label: 'Tahsilat', detail: 'Müşteri ödemesi al', permission: 'CanUseMobileCustomerCollection', icon: UserRoundCheck },
  { to: '/mobile/dashboard', label: 'Mini Dashboard', detail: 'Günün hızlı özeti', permission: 'CanUseMobileDashboard', icon: Gauge },
];

export function MobileHomePage() {
  const user = getStoredUser();
  return (
    <section className="mobile-page">
      <div className="mobile-page-title"><span>Operasyonlar</span><h1>Bugün ne yapacağız?</h1></div>
      <div className="mobile-operation-grid">
        {operations.filter((item) => hasMobilePermission(user?.role, item.permission)).map((item) => {
          const Icon = item.icon;
          return <Link key={item.to} className="mobile-operation-card" to={item.to}><Icon /><strong>{item.label}</strong><span>{item.detail}</span></Link>;
        })}
      </div>
    </section>
  );
}
