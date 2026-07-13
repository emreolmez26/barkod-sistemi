import { useEffect, useRef, useState } from 'react';
import JsBarcode from 'jsbarcode';
import { Link } from 'react-router-dom';
import { useProducts } from '../features/products/queries';
import { productApi } from '../api/endpoints';
import { money } from '../utils/money';
import type { Product } from '../types/api';

function Barcode({ value }: { value: string }) {
  const ref = useRef<SVGSVGElement | null>(null);
  useEffect(() => {
    if (ref.current) {
      JsBarcode(ref.current, value, { format: 'CODE128', width: 1.4, height: 42, displayValue: true, fontSize: 12, margin: 0 });
    }
  }, [value]);
  return <svg ref={ref} />;
}

export function ProductLabelsPage() {
  const products = useProducts('');
  const [selected, setSelected] = useState<Record<number, number>>({});
  const [showPrice, setShowPrice] = useState(true);
  const [showBusiness, setShowBusiness] = useState(false);
  const [preset, setPreset] = useState<'40x30' | '50x30' | '58mm'>('50x30');

  const labels = (products.data?.items ?? []).flatMap((product) => {
    const count = selected[product.id] ?? 0;
    return Array.from({ length: count }, () => product);
  });

  function setCount(product: Product, count: number) {
    setSelected((current) => ({ ...current, [product.id]: Math.max(0, count) }));
  }

  async function printLabels() {
    await productApi.recordLabelsGenerated(labels.map((product) => product.id));
    window.print();
  }

  return (
    <section className="page-stack">
      <div className="page-actions no-print">
        <h1>Barkod Etiketleri</h1>
        <Link className="ghost-button" to="/products">Ürünlere Dön</Link>
      </div>

      <div className="inline-form compact no-print">
        <label className="checkbox-line">
          <input type="checkbox" checked={showPrice} onChange={(event) => setShowPrice(event.target.checked)} />
          Fiyat göster
        </label>
        <label className="checkbox-line"><input type="checkbox" checked={showBusiness} onChange={(event) => setShowBusiness(event.target.checked)} />İşletme adı</label>
        <select value={preset} onChange={(event) => setPreset(event.target.value as typeof preset)}>
          <option value="40x30">40 x 30 mm</option><option value="50x30">50 x 30 mm</option><option value="58mm">58 mm</option>
        </select>
        <button className="primary-button" type="button" disabled={labels.length === 0} onClick={printLabels}>Yazdır</button>
      </div>

      <div className="data-table no-print">
        <div className="data-head label-product-cols"><span>Ürün</span><span>Barkod</span><span>Fiyat</span><span>Adet</span></div>
        {products.data?.items.map((product) => (
          <div className="data-row label-product-cols" key={product.id}>
            <strong>{product.name}</strong>
            <span>{product.barcode}</span>
            <span>{money(product.salePrice)}</span>
            <input type="number" min="0" max="200" value={selected[product.id] ?? 0} onChange={(event) => setCount(product, Number(event.target.value || 0))} />
          </div>
        ))}
      </div>

      <section className="label-sheet">
        {labels.map((product, index) => (
          <div className={`barcode-label label-${preset}`} key={`${product.id}-${index}`}>
            {showBusiness && <small>WebPos</small>}
            <strong>{product.name}</strong>
            <Barcode value={product.barcode} />
            {showPrice && <span>{money(product.salePrice)}</span>}
          </div>
        ))}
      </section>
    </section>
  );
}
