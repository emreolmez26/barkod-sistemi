import { useCustomerReport, useLowStock, usePurchaseReport, useTodayReport, useTopProducts } from '../features/reports/queries';
import { money } from '../utils/money';

export function ReportsPage() {
  const today = useTodayReport();
  const top = useTopProducts();
  const low = useLowStock();
  const purchaseReport = usePurchaseReport();
  const customerReport = useCustomerReport();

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
      <section className="detail-panel">
        <h2>Satın Alma</h2>
        <div className="metric-grid">
          <div className="metric"><span>Alış Toplamı</span><strong>{money(purchaseReport.data?.totalPurchases ?? 0)}</strong></div>
          <div className="metric"><span>Tedarikçi Borçları</span><strong>{money(purchaseReport.data?.totalSupplierDebt ?? 0)}</strong></div>
          <div className="metric"><span>Tedarikçi Ödemeleri</span><strong>{money(purchaseReport.data?.supplierPayments ?? 0)}</strong></div>
          <div className="metric"><span>Alış İadeleri</span><strong>{money(purchaseReport.data?.purchaseReturns ?? 0)}</strong></div>
        </div>
        <div className="split">
          <section>
            <h2>Tedarikçi Bazlı Alış</h2>
            {purchaseReport.data?.supplierPurchases.length === 0 && <p className="empty-inline">Alış verisi yok</p>}
            {purchaseReport.data?.supplierPurchases.map((item) => <div className="list-row" key={item.supplierId}><span>{item.supplierName}</span><strong>{money(item.totalAmount)}</strong></div>)}
          </section>
          <section>
            <h2>En Çok Alınan Ürünler</h2>
            {purchaseReport.data?.topPurchasedProducts.length === 0 && <p className="empty-inline">Ürün verisi yok</p>}
            {purchaseReport.data?.topPurchasedProducts.map((item) => <div className="list-row" key={item.productId}><span>{item.productName}</span><strong>{item.quantityPurchased} / {money(item.totalAmount)}</strong></div>)}
          </section>
        </div>
      </section>
      <section className="detail-panel">
        <h2>Müşteri Cari</h2>
        <div className="metric-grid">
          <div className="metric"><span>Toplam Alacak</span><strong>{money(customerReport.data?.totalReceivable ?? 0)}</strong></div>
          <div className="metric"><span>Vadesi Geçmiş</span><strong>{money(customerReport.data?.overdueReceivable ?? 0)}</strong></div>
          <div className="metric"><span>Bugünkü Tahsilat</span><strong>{money(customerReport.data?.todayCollections ?? 0)}</strong></div>
        </div>
        <div className="split">
          <section>
            <h2>Borçlu Müşteriler</h2>
            {customerReport.data?.customerBalances.length === 0 && <p className="empty-inline">Borçlu müşteri yok</p>}
            {customerReport.data?.customerBalances.map((item) => <div className="list-row" key={item.customerId}><span>{item.customerName}</span><strong>{money(item.balance)}</strong></div>)}
          </section>
          <section>
            <h2>Vadesi Geçmiş Alacaklar</h2>
            {customerReport.data?.overdueReceivables.length === 0 && <p className="empty-inline">Vadesi geçmiş alacak yok</p>}
            {customerReport.data?.overdueReceivables.map((item) => <div className="list-row" key={`${item.customerId}-${item.dueDate}`}><span>{item.customerName}</span><strong>{money(item.amount)} / {new Date(item.dueDate).toLocaleDateString('tr-TR')}</strong></div>)}
          </section>
        </div>
      </section>
    </section>
  );
}
