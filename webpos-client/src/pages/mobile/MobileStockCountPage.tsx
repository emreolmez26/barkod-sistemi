import { useEffect, useState, type FormEvent } from 'react';
import { CheckCircle2, ClipboardCheck, PackageCheck, Plus } from 'lucide-react';
import { productApi, stockCountApi } from '../../api/endpoints';
import { MobileBarcodeScanner } from '../../components/MobileBarcodeScanner';
import { quantity } from '../../features/mobile/format';
import { useMobileConnection } from '../../layouts/MobileLayout';
import type { MobileProductLookup, StockCount } from '../../types/api';

export function MobileStockCountPage() {
  const { isOnline } = useMobileConnection();
  const [counts, setCounts] = useState<StockCount[]>([]);
  const [selected, setSelected] = useState<StockCount | null>(null);
  const [pendingProduct, setPendingProduct] = useState<MobileProductLookup | null>(null);
  const [message, setMessage] = useState('');
  const [busy, setBusy] = useState(false);
  const [resumeSignal, setResumeSignal] = useState(0);
  const [enteredQuantity, setEnteredQuantity] = useState(1);

  async function loadCounts(preferredId?: number) {
    if (!isOnline) return;
    try {
      const open = await stockCountApi.open();
      setCounts(open);
      const id = preferredId ?? selected?.id;
      setSelected(open.find((item) => item.id === id) ?? open[0] ?? null);
    } catch {
      setMessage('Açık stok sayımları alınamadı.');
    }
  }

  useEffect(() => { void loadCounts(); }, [isOnline]);

  async function createCount() {
    setBusy(true);
    setMessage('');
    try {
      const created = await stockCountApi.create(`Mobil Sayım ${new Date().toLocaleString('tr-TR')}`);
      await loadCounts(created.id);
      setMessage('Yeni stok sayımı başlatıldı.');
    } catch {
      setMessage('Stok sayımı başlatılamadı.');
    } finally {
      setBusy(false);
    }
  }

  async function scan(barcode: string) {
    setMessage('');
    try {
      const product = await productApi.mobileByBarcode(barcode);
      setPendingProduct(product);
      setEnteredQuantity(product.barcodeType === 'Package' ? 1 : product.stockQuantity);
    } catch {
      setPendingProduct(null);
      setMessage('Ürün bulunamadı. Barkodu kontrol edin.');
    }
  }

  async function saveCount(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!selected || !pendingProduct) return;
    setBusy(true);
    try {
      await stockCountApi.countByBarcode(selected.id, pendingProduct.barcode, enteredQuantity);
      const refreshed = await stockCountApi.byId(selected.id);
      setSelected(refreshed);
      setCounts((items) => items.map((item) => item.id === refreshed.id ? refreshed : item));
      setPendingProduct(null);
      setMessage('Sayım kaydedildi. Sonraki ürünü okutun.');
      setResumeSignal((value) => value + 1);
    } catch {
      setMessage('Sayım satırı kaydedilemedi.');
    } finally {
      setBusy(false);
    }
  }

  async function complete() {
    if (!selected || !window.confirm('Sayım tamamlanacak ve stok farkları uygulanacak. Devam edilsin mi?')) return;
    setBusy(true);
    try {
      await stockCountApi.complete(selected.id);
      setMessage('Stok sayımı tamamlandı ve farklar stoklara işlendi.');
      setSelected(null);
      await loadCounts();
    } catch {
      setMessage('Stok sayımı tamamlanamadı.');
    } finally {
      setBusy(false);
    }
  }

  return (
    <section className="mobile-page">
      <div className="mobile-page-title"><span>Stok Sayım</span><h1>Aktif sayımı seç</h1></div>
      <div className="mobile-session-picker">
        <select value={selected?.id ?? ''} onChange={(event) => setSelected(counts.find((item) => item.id === Number(event.target.value)) ?? null)}>
          <option value="">Açık sayım seçin</option>
          {counts.map((count) => <option key={count.id} value={count.id}>{count.name} ({count.totalItems})</option>)}
        </select>
        <button className="mobile-secondary-button" type="button" onClick={createCount} disabled={!isOnline || busy}><Plus /> Yeni Sayım</button>
      </div>
      {message && <div className="mobile-feedback">{message}</div>}
      {selected && <MobileBarcodeScanner onScan={scan} isOnline={isOnline} resumeSignal={resumeSignal} />}
      {pendingProduct && (
        <form className="mobile-operation-form" onSubmit={saveCount}>
          <div className="mobile-result-heading"><ClipboardCheck /><div><h2>{pendingProduct.productName}</h2><span>Beklenen: {quantity(pendingProduct.stockQuantity)} {pendingProduct.unit}</span></div></div>
          {pendingProduct.barcodeType === 'Package' && <div className="package-notice"><PackageCheck /> 1 paket = {quantity(pendingProduct.unitMultiplier)} {pendingProduct.unit}</div>}
          <label>{pendingProduct.barcodeType === 'Package' ? 'Sayılan paket' : 'Sayılan miktar'}<input name="quantity" type="number" inputMode="decimal" min="0" step="0.001" value={enteredQuantity} onChange={(event) => setEnteredQuantity(Number(event.target.value))} required /></label>
          <div className="mobile-calculation">Toplam: <strong>{quantity(enteredQuantity * pendingProduct.unitMultiplier)} {pendingProduct.unit}</strong></div>
          <button className="mobile-primary-button" type="submit" disabled={!isOnline || busy}>Kaydet ve Sonraki Ürüne Geç</button>
        </form>
      )}
      {selected && selected.items.length > 0 && (
        <section className="mobile-list-section">
          <div className="mobile-section-heading"><h2>Sayılanlar</h2><button className="mobile-primary-button compact" type="button" onClick={complete} disabled={!isOnline || busy}><CheckCircle2 /> Sayımı Tamamla</button></div>
          {selected.items.map((item) => <div className="mobile-list-row" key={item.id}><div><strong>{item.productName}</strong><span>{item.scannedBarcode}</span></div><b>{quantity(item.countedQuantity)} {item.unit}</b></div>)}
        </section>
      )}
    </section>
  );
}
