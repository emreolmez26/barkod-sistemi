import { useState, type FormEvent } from 'react';
import { CheckCircle2, PackageCheck, ScanBarcode } from 'lucide-react';
import { catalogProductApi, productApi, productOnboardingApi } from '../api/endpoints';
import { MobileBarcodeScanner } from '../components/MobileBarcodeScanner';
import { quantity } from '../features/mobile/format';
import { useCategories } from '../features/products/queries';
import { useMobileConnection } from '../layouts/MobileLayout';
import type { CatalogProduct, MobileProductLookup, ProductOnboardingSession } from '../types/api';

type SessionEntry = { product: MobileProductLookup; quantity: number };

export function ProductOnboardingPage() {
  const { isOnline } = useMobileConnection();
  const categories = useCategories();
  const [session, setSession] = useState<ProductOnboardingSession | null>(null);
  const [entries, setEntries] = useState<Record<string, SessionEntry>>({});
  const [barcode, setBarcode] = useState('');
  const [existingProduct, setExistingProduct] = useState<MobileProductLookup | null>(null);
  const [catalog, setCatalog] = useState<CatalogProduct | null>(null);
  const [message, setMessage] = useState('');
  const [isSaving, setIsSaving] = useState(false);
  const [resumeSignal, setResumeSignal] = useState(0);
  const [enteredQuantity, setEnteredQuantity] = useState(1);

  async function ensureSession() {
    if (session) return session;
    const created = await productOnboardingApi.createSession({ name: `Hızlı Kurulum ${new Date().toLocaleString('tr-TR')}` });
    setSession(created);
    return created;
  }

  async function scan(value: string) {
    const normalized = value.trim().toUpperCase();
    setMessage('');
    setBarcode(normalized);
    setCatalog(null);
    try {
      const product = await productApi.mobileByBarcode(normalized);
      setExistingProduct(product);
      setEnteredQuantity(1);
      setMessage(entries[normalized]
        ? 'Bu ürün zaten oturumda var. Eklenecek miktarı onaylayın.'
        : 'Ürün kayıtlı. Sayım miktarını girin.');
      return;
    } catch {
      setExistingProduct(null);
    }

    try {
      setCatalog(await catalogProductApi.byBarcode(normalized));
      setMessage('Katalog önerisi bulundu. Fiyat ve başlangıç stoğunu girin.');
    } catch {
      setCatalog(null);
      setMessage('Ürün bulunamadı. Hızlı ürün bilgilerini girin.');
    }
  }

  async function saveExisting(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!existingProduct) return;
    const baseQuantity = enteredQuantity * existingProduct.unitMultiplier;
    const current = entries[barcode]?.quantity ?? 0;
    setIsSaving(true);
    try {
      const activeSession = await ensureSession();
      await productOnboardingApi.addEntry(activeSession.id, {
        productId: existingProduct.productId,
        barcode,
        quantity: baseQuantity,
        salePrice: existingProduct.salePrice,
        unitMultiplier: existingProduct.unitMultiplier,
        barcodeType: existingProduct.barcodeType,
      });
      setEntries((value) => ({ ...value, [barcode]: { product: existingProduct, quantity: current + baseQuantity } }));
      setMessage(`${existingProduct.productName}: yeni toplam ${quantity(current + baseQuantity)} ${existingProduct.unit}.`);
      resetForNextScan();
    } catch {
      setMessage('Ürün kurulum oturumuna eklenemedi.');
    } finally { setIsSaving(false); }
  }

  async function saveNew(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    setIsSaving(true);
    try {
      const activeSession = await ensureSession();
      const product = await productApi.quickCreate({
        name: String(form.get('name')),
        barcode,
        brand: String(form.get('brand') || ''),
        unit: String(form.get('unit') || 'Adet'),
        purchasePrice: Number(form.get('purchasePrice') || 0),
        salePrice: Number(form.get('salePrice')),
        stockQuantity: Number(form.get('stockQuantity') || 0),
        minimumStockQuantity: Number(form.get('minimumStockQuantity') || 0),
        categoryId: Number(form.get('categoryId')),
        catalogProductId: catalog?.id ?? null,
      });
      await productOnboardingApi.addEntry(activeSession.id, {
        productId: product.id, barcode, quantity: product.stockQuantity,
        salePrice: product.salePrice, unitMultiplier: 1, barcodeType: 'Retail',
      });
      setMessage('Ürün kaydedildi. Sonraki ürünü tarayın.');
      resetForNextScan();
    } catch {
      setMessage('Ürün kaydedilemedi. Barkod ve zorunlu alanları kontrol edin.');
    } finally { setIsSaving(false); }
  }

  function resetForNextScan() {
    setBarcode('');
    setExistingProduct(null);
    setCatalog(null);
    setResumeSignal((value) => value + 1);
  }

  async function completeSession() {
    if (!session) return;
    setIsSaving(true);
    try {
      const completed = await productOnboardingApi.complete(session.id);
      setSession(completed);
      setMessage('Kurulum oturumu tamamlandı.');
    } catch { setMessage('Kurulum oturumu tamamlanamadı.'); }
    finally { setIsSaving(false); }
  }

  const currentEntry = entries[barcode];
  return (
    <section className="mobile-page">
      <div className="mobile-page-title"><span>Hızlı Ürün Kurulumu</span><h1>Raf raf ürün ekle</h1></div>
      {session && <div className="mobile-session-line"><span>{session.name}</span><b>{Object.keys(entries).length} ürün</b></div>}
      <MobileBarcodeScanner onScan={scan} isOnline={isOnline} resumeSignal={resumeSignal} />
      {message && <div className="mobile-feedback">{message}</div>}

      {barcode && existingProduct && <form className="mobile-operation-form" onSubmit={saveExisting}>
        <div className="mobile-result-heading"><ScanBarcode /><div><h2>{existingProduct.productName}</h2><span>{barcode}</span></div></div>
        {existingProduct.barcodeType === 'Package' && <div className="package-notice"><PackageCheck /> 1 paket = {quantity(existingProduct.unitMultiplier)} {existingProduct.unit}</div>}
        {currentEntry && <div className="mobile-calculation"><span>Mevcut sayım</span><strong>{quantity(currentEntry.quantity)} {existingProduct.unit}</strong></div>}
        <label>{existingProduct.barcodeType === 'Package' ? 'Eklenecek paket' : 'Eklenecek miktar'}<input name="quantity" type="number" inputMode="decimal" min="0.001" step="0.001" value={enteredQuantity} onChange={(event) => setEnteredQuantity(Number(event.target.value))} required /></label>
        <div className="mobile-calculation"><span>Yeni toplam</span><strong>{quantity((currentEntry?.quantity ?? 0) + enteredQuantity * existingProduct.unitMultiplier)} {existingProduct.unit}</strong></div>
        <button className="mobile-primary-button" type="submit" disabled={!isOnline || isSaving}>{isSaving ? 'Kaydediliyor...' : 'Onayla ve Sonrakini Tara'}</button>
      </form>}

      {barcode && !existingProduct && <form className="mobile-operation-form" onSubmit={saveNew}>
        <h2>{barcode}</h2>
        <label>Ürün adı<input name="name" defaultValue={catalog?.name ?? ''} required /></label>
        <label>Marka<input name="brand" defaultValue={catalog?.brand ?? ''} /></label>
        <label>Birim<input name="unit" defaultValue={catalog?.unit ?? 'Adet'} required /></label>
        <label>Kategori<select name="categoryId" required defaultValue=""><option value="">Kategori seçin</option>{categories.data?.map((category) => <option key={category.id} value={category.id}>{category.name}</option>)}</select></label>
        <label>Alış fiyatı<input name="purchasePrice" type="number" inputMode="decimal" min="0" step="0.01" defaultValue="0" /></label>
        <label>Satış fiyatı<input name="salePrice" type="number" inputMode="decimal" min="0.01" step="0.01" required /></label>
        <label>Başlangıç stoğu<input name="stockQuantity" type="number" inputMode="decimal" min="0" step="0.001" defaultValue="0" /></label>
        <label>Minimum stok<input name="minimumStockQuantity" type="number" inputMode="decimal" min="0" step="0.001" defaultValue="0" /></label>
        <button className="mobile-primary-button" type="submit" disabled={!isOnline || isSaving}>{isSaving ? 'Kaydediliyor...' : 'Kaydet ve Sonrakini Tara'}</button>
      </form>}

      {session?.status === 'Active' && Object.keys(entries).length > 0 && <button className="mobile-secondary-button full" type="button" onClick={completeSession} disabled={!isOnline || isSaving}><CheckCircle2 /> Kurulum Oturumunu Tamamla</button>}
    </section>
  );
}
