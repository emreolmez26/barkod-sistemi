import { useLowStock, useTodayReport, useTopProducts } from '../features/reports/queries';
import { money } from '../utils/money';

export function DashboardPage() {
  const today = useTodayReport();
  const lowStock = useLowStock();
  const topProducts = useTopProducts();
  const report = today.data;

  return (
    <section className="page-stack">
      <h1>Dashboard</h1>
      <div className="metric-grid">
        <div className="metric"><span>Bugünkü Ciro</span><strong>{money(report?.totalRevenue ?? 0)}</strong></div>
        <div className="metric"><span>Satış Sayısı</span><strong>{report?.saleCount ?? 0}</strong></div>
        <div className="metric"><span>Nakit</span><strong>{money(report?.cashTotal ?? 0)}</strong></div>
        <div className="metric"><span>Kart</span><strong>{money(report?.cardTotal ?? 0)}</strong></div>
      </div>
      <div className="split">
        <section>
          <h2>En Çok Satanlar</h2>
          {topProducts.isError && <p className="empty-inline">En çok satanlar yüklenemedi</p>}
          {topProducts.isSuccess && topProducts.data.length === 0 && <p className="empty-inline">Satış verisi yok</p>}
          {topProducts.data?.map((item) => <div className="list-row" key={item.productId}><span>{item.productName}</span><strong>{item.quantitySold} adet</strong></div>)}
        </section>
        <section>
          <h2>Kritik Stoklar</h2>
          {lowStock.isError && <p className="empty-inline">Kritik stoklar yüklenemedi</p>}
          {lowStock.isSuccess && lowStock.data.length === 0 && <p className="empty-inline">Kritik stokta ürün yok</p>}
          {lowStock.data?.map((item) => <div className="list-row" key={item.productId}><span>{item.name}</span><strong>{item.stockQuantity}</strong></div>)}
        </section>
      </div>
    </section>
  );
}
