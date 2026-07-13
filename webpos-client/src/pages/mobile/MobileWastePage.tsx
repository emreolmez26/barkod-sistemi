import { useState, type FormEvent } from 'react';
import { PackageCheck, Trash2 } from 'lucide-react';
import { productApi, wasteApi } from '../../api/endpoints';
import { MobileBarcodeScanner } from '../../components/MobileBarcodeScanner';
import { quantity } from '../../features/mobile/format';
import { useMobileConnection } from '../../layouts/MobileLayout';
import type { MobileProductLookup, WasteReason } from '../../types/api';

const reasons: { value: WasteReason; label: string }[] = [
  { value: 'Spoiled', label: 'Bozuldu' }, { value: 'Broken', label: 'Kırıldı' },
  { value: 'Expired', label: 'SKT geçti' }, { value: 'Lost', label: 'Kayıp' }, { value: 'Other', label: 'Diğer' },
];

export function MobileWastePage() {
  const { isOnline } = useMobileConnection();
  const [product, setProduct] = useState<MobileProductLookup | null>(null);
  const [message, setMessage] = useState('');
  const [busy, setBusy] = useState(false);
  const [resumeSignal, setResumeSignal] = useState(0);

  async function scan(barcode: string) {
    setMessage('');
    try { setProduct(await productApi.mobileByBarcode(barcode)); }
    catch { setProduct(null); setMessage('Ürün bulunamadı.'); }
  }

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!product) return;
    const form = new FormData(event.currentTarget);
    setBusy(true);
    try {
      const result = await wasteApi.create({
        barcode: product.barcode,
        quantity: Number(form.get('quantity')),
        reason: String(form.get('reason')) as WasteReason,
        note: String(form.get('note') || ''),
      });
      setMessage(`${result.productName}: ${quantity(result.quantity)} ${product.unit} fire/zayi kaydedildi.`);
      setProduct(null);
      setResumeSignal((value) => value + 1);
    } catch {
      setMessage('Fire/zayi kaydedilemedi. Miktarı ve stoğu kontrol edin.');
    } finally { setBusy(false); }
  }

  return (
    <section className="mobile-page">
      <div className="mobile-page-title"><span>Fire / Zayi</span><h1>Ürünü okut</h1></div>
      <MobileBarcodeScanner onScan={scan} isOnline={isOnline} resumeSignal={resumeSignal} />
      {message && <div className="mobile-feedback">{message}</div>}
      {product && <form className="mobile-operation-form" onSubmit={save}>
        <div className="mobile-result-heading"><Trash2 /><div><h2>{product.productName}</h2><span>Stok: {quantity(product.stockQuantity)} {product.unit}</span></div></div>
        {product.barcodeType === 'Package' && <div className="package-notice"><PackageCheck /> 1 paket = {quantity(product.unitMultiplier)} {product.unit}</div>}
        <label>Miktar<input name="quantity" type="number" inputMode="decimal" min="0.001" step="0.001" defaultValue="1" required /></label>
        <label>Sebep<select name="reason" defaultValue="Spoiled">{reasons.map((reason) => <option key={reason.value} value={reason.value}>{reason.label}</option>)}</select></label>
        <label>Not<textarea name="note" rows={3} placeholder="İsteğe bağlı" /></label>
        <button className="mobile-danger-button" type="submit" disabled={!isOnline || busy}>{busy ? 'Kaydediliyor...' : 'Fire / Zayi Kaydet'}</button>
      </form>}
    </section>
  );
}
