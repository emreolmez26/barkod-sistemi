import { useLowStock, useTodayReport, useTopProducts } from '../features/reports/queries';
import { money } from '../utils/money';

export function ReportsPage() {
  const today = useTodayReport();
  const top = useTopProducts();
  const low = useLowStock();

  return (
    <section className="page-stack">
      <h1>Raporlar</h1>
      <div className="metric-grid">
        <div className="metric"><span>Ortalama Sepet</span><strong>{money(today.data?.averageBasket ?? 0)}</strong></div>
        <div className="metric"><span>Satılan Ürün</span><strong>{today.data?.totalProductsSold ?? 0}</strong></div>
        <div className="metric"><span>Toplam Ciro</span><strong>{money(today.data?.totalRevenue ?? 0)}</strong></div>
      </div>
      <div className="split">
        <section>
          <h2>Adet Bazında En Çok Satanlar</h2>
          {top.isError && <p className="empty-inline">En çok satanlar yüklenemedi</p>}
          {top.isSuccess && top.data.length === 0 && <p className="empty-inline">Satış verisi yok</p>}
          {top.data?.map((item) => <div className="list-row" key={item.productId}><span>{item.productName}</span><strong>{item.quantitySold} / {money(item.revenue)}</strong></div>)}
        </section>
        <section>
          <h2>Kritik Stok</h2>
          {low.isError && <p className="empty-inline">Kritik stoklar yüklenemedi</p>}
          {low.isSuccess && low.data.length === 0 && <p className="empty-inline">Kritik stokta ürün yok</p>}
          {low.data?.map((item) => <div className="list-row" key={item.productId}><span>{item.name}</span><strong>{item.stockQuantity} ≤ {item.minimumStockQuantity}</strong></div>)}
        </section>
      </div>
    </section>
  );
}
