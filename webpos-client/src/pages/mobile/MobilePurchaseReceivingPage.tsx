import { useEffect, useState, type FormEvent } from 'react';
import { PackageCheck, PackagePlus, ReceiptText, Trash2 } from 'lucide-react';
import { Link } from 'react-router-dom';
import { productApi, purchaseApi, supplierApi } from '../../api/endpoints';
import { MobileBarcodeScanner } from '../../components/MobileBarcodeScanner';
import { currency, quantity } from '../../features/mobile/format';
import { useMobileConnection } from '../../layouts/MobileLayout';
import type { MobileProductLookup, Supplier } from '../../types/api';

type DraftItem = {
  key: string;
  productId: number;
  productName: string;
  quantity: number;
  unitCost: number;
  scannedBarcode: string;
  unitMultiplier: number;
  unit: string;
};

export function MobilePurchaseReceivingPage() {
  const { isOnline } = useMobileConnection();
  const [suppliers, setSuppliers] = useState<Supplier[]>([]);
  const [supplierId, setSupplierId] = useState('');
  const [pendingProduct, setPendingProduct] = useState<MobileProductLookup | null>(null);
  const [items, setItems] = useState<DraftItem[]>([]);
  const [documentNumber, setDocumentNumber] = useState('');
  const [notes, setNotes] = useState('');
  const [message, setMessage] = useState('');
  const [busy, setBusy] = useState(false);
  const [resumeSignal, setResumeSignal] = useState(0);
  const [draftQuantity, setDraftQuantity] = useState(1);
  const [draftUnitCost, setDraftUnitCost] = useState(0);

  useEffect(() => {
    if (!isOnline) return;
    supplierApi.active().then(setSuppliers).catch(() => setMessage('Tedarikçiler alınamadı.'));
  }, [isOnline]);

  async function scan(barcode: string) {
    setMessage('');
    try {
      const product = await productApi.mobileByBarcode(barcode);
      setPendingProduct(product);
      setDraftQuantity(1);
      setDraftUnitCost(product.purchasePrice ?? 0);
    }
    catch { setPendingProduct(null); setMessage('Ürün bulunamadı. Hızlı ürün kurulumunu kullanın.'); }
  }

  function addItem(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!pendingProduct) return;
    setItems((current) => [...current, {
      key: crypto.randomUUID(),
      productId: pendingProduct.productId,
      productName: pendingProduct.productName,
      quantity: draftQuantity,
      unitCost: draftUnitCost,
      scannedBarcode: pendingProduct.barcode,
      unitMultiplier: pendingProduct.unitMultiplier,
      unit: pendingProduct.unit,
    }]);
    setPendingProduct(null);
    setMessage('Ürün alış taslağına eklendi. Stok henüz değişmedi.');
    setResumeSignal((value) => value + 1);
  }

  async function completePurchase() {
    if (!supplierId || items.length === 0) return;
    setBusy(true);
    setMessage('');
    try {
      const purchase = await purchaseApi.create({
        supplierId: Number(supplierId), documentNumber, notes,
        initialPaymentAmount: 0,
        items: items.map((item) => ({
          productId: item.productId, quantity: item.quantity, unitCost: item.unitCost,
          discountAmount: 0, taxRate: 0, scannedBarcode: item.scannedBarcode, unitMultiplier: item.unitMultiplier,
        })),
      });
      setItems([]);
      setDocumentNumber('');
      setNotes('');
      setMessage(`${purchase.purchaseNumber} tamamlandı. Stoklar şimdi güncellendi.`);
      setResumeSignal((value) => value + 1);
    } catch {
      setMessage('Alış tamamlanamadı. Tedarikçi ve ürün bilgilerini kontrol edin.');
    } finally { setBusy(false); }
  }

  const total = items.reduce((sum, item) => sum + item.quantity * item.unitMultiplier * item.unitCost, 0);
  return (
    <section className="mobile-page">
      <div className="mobile-page-title"><span>Mal Kabul</span><h1>Alış taslağı</h1></div>
      <div className="mobile-operation-form">
        <label>Tedarikçi<select value={supplierId} onChange={(event) => setSupplierId(event.target.value)} required><option value="">Tedarikçi seçin</option>{suppliers.map((supplier) => <option key={supplier.id} value={supplier.id}>{supplier.name}</option>)}</select></label>
        <label>Belge numarası<input value={documentNumber} onChange={(event) => setDocumentNumber(event.target.value)} /></label>
      </div>
      <MobileBarcodeScanner onScan={scan} isOnline={isOnline} resumeSignal={resumeSignal} />
      {message && <div className="mobile-feedback">{message}</div>}
      {!pendingProduct && message.includes('bulunamadı') && <Link className="mobile-primary-link full" to="/mobile/product-onboarding"><PackagePlus /> Hızlı Ürün Oluştur</Link>}
      {pendingProduct && <form className="mobile-operation-form" onSubmit={addItem}>
        <div className="mobile-result-heading"><ReceiptText /><div><h2>{pendingProduct.productName}</h2><span>{pendingProduct.barcode}</span></div></div>
        {pendingProduct.barcodeType === 'Package' && <div className="package-notice"><PackageCheck /> 1 paket = {quantity(pendingProduct.unitMultiplier)} {pendingProduct.unit}</div>}
        <label>{pendingProduct.barcodeType === 'Package' ? 'Paket miktarı' : 'Miktar'}<input name="quantity" type="number" inputMode="decimal" min="0.001" step="0.001" value={draftQuantity} onChange={(event) => setDraftQuantity(Number(event.target.value))} required /></label>
        <div className="mobile-calculation"><span>Base miktar</span><strong>{quantity(draftQuantity * pendingProduct.unitMultiplier)} {pendingProduct.unit}</strong></div>
        <label>Birim alış fiyatı ({pendingProduct.unit})<input name="unitCost" type="number" inputMode="decimal" min="0" step="0.01" value={draftUnitCost} onChange={(event) => setDraftUnitCost(Number(event.target.value))} required /></label>
        <button className="mobile-secondary-button" type="submit"><PackagePlus /> Alış Taslağına Ekle</button>
      </form>}
      {items.length > 0 && <section className="mobile-list-section">
        <div className="mobile-section-heading"><h2>Alış Satırları</h2><strong>{currency(total)}</strong></div>
        {items.map((item) => <div className="mobile-list-row" key={item.key}><div><strong>{item.productName}</strong><span>{quantity(item.quantity)} × {quantity(item.unitMultiplier)} = {quantity(item.quantity * item.unitMultiplier)} {item.unit}</span></div><button className="mobile-icon-button light danger-text" type="button" title="Satırı sil" onClick={() => setItems((current) => current.filter((row) => row.key !== item.key))}><Trash2 /></button></div>)}
        <label>Not<textarea rows={2} value={notes} onChange={(event) => setNotes(event.target.value)} /></label>
        <button className="mobile-primary-button" type="button" onClick={completePurchase} disabled={!isOnline || busy || !supplierId}>{busy ? 'Tamamlanıyor...' : 'Alışı Tamamla ve Stoğa İşle'}</button>
      </section>}
    </section>
  );
}
