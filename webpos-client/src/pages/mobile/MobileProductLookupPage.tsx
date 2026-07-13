import { Boxes, ExternalLink, PackageCheck, RotateCcw } from 'lucide-react';
import { useState } from 'react';
import { Link } from 'react-router-dom';
import { productApi } from '../../api/endpoints';
import { MobileBarcodeScanner } from '../../components/MobileBarcodeScanner';
import { getStoredUser } from '../../features/auth/authStore';
import { currency, quantity } from '../../features/mobile/format';
import { hasMobilePermission } from '../../features/mobile/permissions';
import { useMobileConnection } from '../../layouts/MobileLayout';
import type { MobileProductLookup } from '../../types/api';

export function MobileProductLookupPage() {
  const { isOnline } = useMobileConnection();
  const user = getStoredUser();
  const [product, setProduct] = useState<MobileProductLookup | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [resumeSignal, setResumeSignal] = useState(0);

  async function lookup(barcode: string) {
    setLoading(true);
    setError('');
    setProduct(null);
    try {
      setProduct(await productApi.mobileByBarcode(barcode));
    } catch {
      setError('Ürün bulunamadı. Barkodu kontrol edin veya hızlı ürün oluşturun.');
    } finally {
      setLoading(false);
    }
  }

  return (
    <section className="mobile-page">
      <div className="mobile-page-title"><span>Ürün Sorgula</span><h1>Barkod okut</h1></div>
      <MobileBarcodeScanner onScan={lookup} isOnline={isOnline} resumeSignal={resumeSignal} />
      {loading && <div className="mobile-feedback">Ürün aranıyor...</div>}
      {error && <div className="mobile-feedback error"><span>{error}</span>{hasMobilePermission(user?.role, 'CanUseMobileProductOnboarding') && <Link to="/mobile/product-onboarding">Hızlı ürün oluştur</Link>}</div>}
      {product && (
        <article className="mobile-result-card">
          <div className="mobile-result-heading"><Boxes /><div><h2>{product.productName}</h2><span>{product.brand || product.categoryName}</span></div><span className={product.isActive ? 'state-active' : 'state-passive'}>{product.isActive ? 'Aktif' : 'Pasif'}</span></div>
          {product.barcodeType === 'Package' && <div className="package-notice"><PackageCheck /> Paket barkodu: 1 paket = {quantity(product.unitMultiplier)} {product.unit}</div>}
          <dl className="mobile-detail-list">
            <div><dt>Barkod</dt><dd>{product.barcode}</dd></div>
            <div><dt>Barkod tipi</dt><dd>{product.barcodeType}</dd></div>
            <div><dt>Kategori</dt><dd>{product.categoryName}</dd></div>
            <div><dt>Satış fiyatı</dt><dd>{currency(product.salePrice)}</dd></div>
            {product.purchasePrice != null && <div><dt>Alış fiyatı</dt><dd>{currency(product.purchasePrice)}</dd></div>}
            <div><dt>Mevcut stok</dt><dd>{quantity(product.stockQuantity)} {product.unit}</dd></div>
            <div><dt>Minimum stok</dt><dd>{quantity(product.minimumStockQuantity)} {product.unit}</dd></div>
          </dl>
          <div className="mobile-action-row">
            <button className="mobile-secondary-button" type="button" onClick={() => setResumeSignal((value) => value + 1)}><RotateCcw /> Yeni Barkod</button>
            {user?.role !== 'Cashier' && <Link className="mobile-primary-link" to="/products"><ExternalLink /> Ürün Yönetimi</Link>}
          </div>
        </article>
      )}
    </section>
  );
}
