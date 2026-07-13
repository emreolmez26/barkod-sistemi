import { useQuery } from '@tanstack/react-query';
import { AlertTriangle, Banknote, CreditCard, Landmark, Receipt, ShoppingBag, Truck, UserRoundCheck, WalletCards } from 'lucide-react';
import { reportApi } from '../../api/endpoints';
import { currency } from '../../features/mobile/format';
import { useMobileConnection } from '../../layouts/MobileLayout';

export function MobileDashboardPage() {
  const { isOnline } = useMobileConnection();
  const report = useQuery({ queryKey: ['mobile-dashboard'], queryFn: reportApi.mobileDashboard, enabled: isOnline });
  const data = report.data;
  const metrics = data ? [
    ['Bugünkü Ciro', currency(data.todayRevenue), ShoppingBag],
    ['Satış Sayısı', String(data.todaySaleCount), Receipt],
    ['Nakit', currency(data.cashSales), Banknote],
    ['Kart', currency(data.cardSales), CreditCard],
    ['Cari Satış', currency(data.creditSales), WalletCards],
    ['Tahsilat', currency(data.todayCollections), UserRoundCheck],
    ['Kritik Stok', String(data.criticalStockCount), AlertTriangle],
    ['Vadesi Geçmiş', currency(data.overdueReceivable), Landmark],
    ['Tedarikçi Borcu', currency(data.totalSupplierDebt), Truck],
  ] as const : [];

  return (
    <section className="mobile-page">
      <div className="mobile-page-title"><span>Mini Dashboard</span><h1>Bugünün özeti</h1></div>
      {report.isLoading && <div className="mobile-feedback">Veriler yükleniyor...</div>}
      {report.isError && <div className="mobile-feedback error">Dashboard verileri alınamadı.</div>}
      <div className="mobile-kpi-grid">{metrics.map(([label, value, Icon]) => <article key={label}><Icon /><span>{label}</span><strong>{value}</strong></article>)}</div>
    </section>
  );
}
