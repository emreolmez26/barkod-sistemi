import { useRef, useState, type FormEvent } from 'react';
import { getApiErrorMessage } from '../api/client';
import { productApi } from '../api/endpoints';
import { useCategories, useProducts } from '../features/products/queries';
import { useActiveSuppliers } from '../features/suppliers/queries';
import { useCreatePurchase, usePurchase, usePurchasePayment, usePurchaseReturn, usePurchases } from '../features/purchases/queries';
import { money } from '../utils/money';
import type { SupplierPaymentMethod } from '../types/api';

type DraftItem = { productId: number; quantity: number; unitCost: number; discountAmount: number; taxRate: number; scannedBarcode?: string | null; unitMultiplier: number };

export function PurchasesPage() {
  const [search, setSearch] = useState('');
  const [selectedId, setSelectedId] = useState<number>();
  const [items, setItems] = useState<DraftItem[]>([]);
  const [returnQuantities, setReturnQuantities] = useState<Record<number, number>>({});
  const [missingBarcode, setMissingBarcode] = useState('');
  const [message, setMessage] = useState('');
  const [isQuickCreating, setIsQuickCreating] = useState(false);
  const suppliers = useActiveSuppliers();
  const products = useProducts('');
  const categories = useCategories();
  const purchases = usePurchases(search);
  const detail = usePurchase(selectedId);
  const createPurchase = useCreatePurchase();
  const purchasePayment = usePurchasePayment();
  const purchaseReturn = usePurchaseReturn();
  const purchaseRequestKey = useRef<string | null>(null);
  const paymentRequestKey = useRef<string | null>(null);
  const returnRequestKey = useRef<string | null>(null);

  const subtotal = items.reduce((sum, item) => sum + item.quantity * item.unitMultiplier * item.unitCost, 0);
  const discount = items.reduce((sum, item) => sum + item.discountAmount, 0);
  const tax = items.reduce((sum, item) => sum + ((item.quantity * item.unitMultiplier * item.unitCost - item.discountAmount) * item.taxRate / 100), 0);
  const total = subtotal - discount + tax;

  function addItem(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    const item = {
      productId: Number(form.get('productId')),
      quantity: Number(form.get('quantity')),
      unitCost: Number(form.get('unitCost')),
      discountAmount: Number(form.get('discountAmount') || 0),
      taxRate: Number(form.get('taxRate') || 0),
      unitMultiplier: 1,
    };
    if (item.productId && item.quantity > 0) {
      setItems((current) => [...current, item]);
      event.currentTarget.reset();
    }
  }

  async function addBarcodeItem(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    const barcode = String(form.get('barcode') || '').trim();
    const quantity = Number(form.get('quantity') || 1);
    if (!barcode || quantity <= 0) return;

    setMessage('');
    setMissingBarcode('');
    try {
      const product = await productApi.byBarcode(barcode);
      setItems((current) => [...current, {
        productId: product.id,
        quantity,
        unitCost: product.purchasePrice,
        discountAmount: 0,
        taxRate: 0,
        scannedBarcode: product.barcode,
        unitMultiplier: product.unitMultiplier,
      }]);
      event.currentTarget.reset();
      setMessage(product.barcodeType === 'Package'
        ? `${product.name}: ${quantity} paket x ${product.unitMultiplier} = ${quantity * product.unitMultiplier} ${product.unit}.`
        : `${product.name} alış satırına eklendi.`);
    } catch {
      setMissingBarcode(barcode);
      setMessage('Barkod bulunamadı. Hızlı ürün oluşturup alış satırına ekleyebilirsin.');
    }
  }

  async function quickCreateFromBarcode(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    const purchasePrice = Number(form.get('purchasePrice') || 0);
    setIsQuickCreating(true);
    try {
      const product = await productApi.quickCreate({
        name: String(form.get('name')),
        barcode: missingBarcode,
        brand: String(form.get('brand') || ''),
        unit: String(form.get('unit') || 'Adet'),
        purchasePrice,
        salePrice: Number(form.get('salePrice')),
        stockQuantity: 0,
        minimumStockQuantity: Number(form.get('minimumStockQuantity') || 0),
        categoryId: Number(form.get('categoryId')),
        catalogProductId: null,
      });
      setItems((current) => [...current, {
        productId: product.id, quantity: 1, unitCost: purchasePrice, discountAmount: 0, taxRate: 0,
        scannedBarcode: missingBarcode, unitMultiplier: 1,
      }]);
      setMissingBarcode('');
      event.currentTarget.reset();
      setMessage(`${product.name} oluşturuldu ve alış satırına eklendi.`);
    } finally {
      setIsQuickCreating(false);
    }
  }

  async function create(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setMessage('');
    const form = new FormData(event.currentTarget);
    const initialPaymentAmount = Number(form.get('initialPaymentAmount') || 0);
    try {
      purchaseRequestKey.current ??= crypto.randomUUID();
      const result = await createPurchase.mutateAsync({
        supplierId: Number(form.get('supplierId')),
        purchaseDate: String(form.get('purchaseDate') || '') || null,
        documentNumber: String(form.get('documentNumber') || ''),
        notes: String(form.get('notes') || ''),
        initialPaymentAmount,
        initialPaymentMethod: initialPaymentAmount > 0 ? String(form.get('initialPaymentMethod')) as SupplierPaymentMethod : null,
        items,
        idempotencyKey: purchaseRequestKey.current,
      });
      purchaseRequestKey.current = null;
      setItems([]);
      setSelectedId(result.id);
      event.currentTarget.reset();
      setMessage('Alış tamamlandı.');
    } catch (error) {
      setMessage(getApiErrorMessage(error, 'Alış kaydedilemedi.'));
    }
  }

  async function pay(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!selectedId) return;
    setMessage('');
    const form = new FormData(event.currentTarget);
    try {
      paymentRequestKey.current ??= crypto.randomUUID();
      await purchasePayment.mutateAsync({
        purchaseId: selectedId,
        payload: {
          amount: Number(form.get('amount')),
          paymentMethod: String(form.get('paymentMethod')) as SupplierPaymentMethod,
          paymentDate: String(form.get('paymentDate') || '') || null,
          referenceNumber: String(form.get('referenceNumber') || ''),
          description: String(form.get('description') || ''),
          idempotencyKey: paymentRequestKey.current,
        },
      });
      paymentRequestKey.current = null;
      event.currentTarget.reset();
      setMessage('Alış ödemesi kaydedildi.');
    } catch (error) {
      setMessage(getApiErrorMessage(error, 'Ödeme kaydedilemedi.'));
    }
  }

  async function submitReturn(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!selectedId) return;
    setMessage('');
    const form = new FormData(event.currentTarget);
    const returnItems = Object.entries(returnQuantities)
      .map(([purchaseItemId, quantity]) => ({ purchaseItemId: Number(purchaseItemId), quantity }))
      .filter((item) => item.quantity > 0);

    try {
      returnRequestKey.current ??= crypto.randomUUID();
      await purchaseReturn.mutateAsync({
        purchaseId: selectedId,
        payload: {
          reason: String(form.get('reason')),
          returnDate: String(form.get('returnDate') || '') || null,
          items: returnItems,
          idempotencyKey: returnRequestKey.current,
        },
      });
      returnRequestKey.current = null;
      setReturnQuantities({});
      event.currentTarget.reset();
      setMessage('Alış iadesi tamamlandı.');
    } catch (error) {
      setMessage(getApiErrorMessage(error, 'Alış iadesi yapılamadı.'));
    }
  }

  return (
    <section className="page-stack">
      <h1>Alışlar</h1>
      {message && <p className="notice">{message}</p>}

      <form className="inline-form compact" onSubmit={addBarcodeItem}>
        <input name="barcode" placeholder="Mal kabul barkodu okut" autoComplete="off" />
        <input name="quantity" type="number" min="0.001" step="0.001" placeholder="Miktar" defaultValue="1" />
        <button className="primary-button" type="submit">Barkodla Ekle</button>
      </form>

      {missingBarcode && (
        <form className="cash-form" onSubmit={quickCreateFromBarcode}>
          <h2>Hızlı Ürün Oluştur: {missingBarcode}</h2>
          <div className="inline-form compact">
            <input name="name" placeholder="Ürün adı" required />
            <input name="brand" placeholder="Marka" />
            <select name="categoryId" required defaultValue="">
              <option value="">Kategori seç</option>
              {categories.data?.map((category) => <option key={category.id} value={category.id}>{category.name}</option>)}
            </select>
            <input name="unit" placeholder="Birim" defaultValue="Adet" />
            <input name="purchasePrice" type="number" min="0" step="0.01" placeholder="Alış fiyatı" required />
            <input name="salePrice" type="number" min="0.01" step="0.01" placeholder="Satış fiyatı" required />
            <input name="minimumStockQuantity" type="number" min="0" step="0.001" placeholder="Minimum stok" />
            <button className="primary-button" type="submit" disabled={isQuickCreating}>{isQuickCreating ? 'Kaydediliyor...' : 'Oluştur ve Ekle'}</button>
          </div>
        </form>
      )}

      <form className="inline-form compact" onSubmit={addItem}>
        <select name="productId" required>
          <option value="">Ürün seç</option>
          {products.data?.items.map((product) => <option key={product.id} value={product.id}>{product.name} - {product.barcode}</option>)}
        </select>
        <input name="quantity" type="number" min="0.001" step="0.001" placeholder="Miktar" required />
        <input name="unitCost" type="number" min="0" step="0.01" placeholder="Birim alış" required />
        <input name="discountAmount" type="number" min="0" step="0.01" placeholder="İskonto" />
        <input name="taxRate" type="number" min="0" step="0.01" placeholder="Vergi %" />
        <button className="primary-button" type="submit">Satır Ekle</button>
      </form>

      <form className="page-stack" onSubmit={create}>
        <div className="inline-form compact">
          <select name="supplierId" required>
            <option value="">Tedarikçi seç</option>
            {suppliers.data?.map((supplier) => <option key={supplier.id} value={supplier.id}>{supplier.code} - {supplier.name}</option>)}
          </select>
          <input name="purchaseDate" type="date" />
          <input name="documentNumber" placeholder="Belge/Fatura no" />
          <input name="notes" placeholder="Not" />
          <input name="initialPaymentAmount" type="number" min="0" step="0.01" placeholder="İlk ödeme" />
          <select name="initialPaymentMethod" defaultValue="Cash">
            <option value="Cash">Nakit</option>
            <option value="BankTransfer">Havale</option>
            <option value="Card">Kart</option>
            <option value="Other">Diğer</option>
          </select>
          <button className="primary-button" type="submit" disabled={items.length === 0 || createPurchase.isPending}>{createPurchase.isPending ? 'Kaydediliyor...' : 'ALIŞI TAMAMLA'}</button>
        </div>

        <div className="data-table">
          <div className="data-head purchase-item-cols"><span>Ürün</span><span>Miktar</span><span>Birim Maliyet</span><span>İskonto</span><span>Vergi</span><span>Satır Toplam</span></div>
          {items.map((item, index) => {
            const product = products.data?.items.find((candidate) => candidate.id === item.productId);
            const baseQuantity = item.quantity * item.unitMultiplier;
            const lineTax = (baseQuantity * item.unitCost - item.discountAmount) * item.taxRate / 100;
            return (
              <div className="data-row purchase-item-cols" key={`${item.productId}-${index}`}>
                <strong>{product?.name ?? item.productId}</strong>
                <span>{item.unitMultiplier > 1 ? `${item.quantity} paket = ${baseQuantity}` : item.quantity}</span>
                <span>{money(item.unitCost)}</span>
                <span>{money(item.discountAmount)}</span>
                <span>{money(lineTax)}</span>
                <span>{money(baseQuantity * item.unitCost - item.discountAmount + lineTax)}</span>
              </div>
            );
          })}
        </div>
        <div className="summary">
          <span>Ara toplam {money(subtotal)}</span>
          <span>İskonto {money(discount)}</span>
          <span>Vergi {money(tax)}</span>
          <strong>Genel toplam {money(total)}</strong>
        </div>
      </form>

      <input className="search-input" value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Alış no, tedarikçi veya belge ara" />
      <div className="data-table">
        <div className="data-head purchase-cols"><span>Alış No</span><span>Tarih</span><span>Tedarikçi</span><span>Belge No</span><span>Toplam</span><span>Ödenen</span><span>Kalan</span><span>Durum</span><span>İşlemler</span></div>
        {purchases.data?.items.map((purchase) => (
          <div className="data-row purchase-cols" key={purchase.id}>
            <strong>{purchase.purchaseNumber}</strong>
            <span>{new Date(purchase.purchaseDate).toLocaleDateString('tr-TR')}</span>
            <span>{purchase.supplierName}</span>
            <span>{purchase.documentNumber || '-'}</span>
            <span>{money(purchase.totalAmount)}</span>
            <span>{money(purchase.paidAmount)}</span>
            <span>{money(purchase.remainingAmount)}</span>
            <span>{purchase.paymentStatus} / {purchase.purchaseStatus}</span>
            <button className="ghost-button" type="button" onClick={() => setSelectedId(purchase.id)}>Detay</button>
          </div>
        ))}
      </div>

      {detail.data && (
        <section className="detail-panel">
          <h2>{detail.data.purchaseNumber}</h2>
          <div className="metric-grid">
            <div className="metric"><span>Toplam</span><strong>{money(detail.data.totalAmount)}</strong></div>
            <div className="metric"><span>Ödenen</span><strong>{money(detail.data.paidAmount)}</strong></div>
            <div className="metric"><span>Kalan</span><strong>{money(detail.data.remainingAmount)}</strong></div>
            <div className="metric"><span>İade</span><strong>{money(detail.data.returns.reduce((sum, item) => sum + item.totalAmount, 0))}</strong></div>
          </div>

          <div className="data-table">
            <div className="data-head purchase-detail-cols"><span>Ürün</span><span>Miktar</span><span>Birim</span><span>Toplam</span><span>İade Edilen</span><span>İade Edilebilir</span></div>
            {detail.data.items.map((item) => (
              <div className="data-row purchase-detail-cols" key={item.id}>
                <strong>{item.productName}</strong>
                <span>{item.quantity}</span>
                <span>{money(item.unitCost)}</span>
                <span>{money(item.lineTotal)}</span>
                <span>{item.returnedQuantity}</span>
                <span>{item.returnableQuantity}</span>
              </div>
            ))}
          </div>

          <div className="split">
            <form className="cash-form" onSubmit={pay}>
              <h2>Ödeme Yap</h2>
              <input name="amount" type="number" min="0.01" step="0.01" max={detail.data.remainingAmount} placeholder="Tutar" required />
              <select name="paymentMethod" defaultValue="Cash">
                <option value="Cash">Nakit</option>
                <option value="BankTransfer">Havale</option>
                <option value="Card">Kart</option>
                <option value="Other">Diğer</option>
              </select>
              <input name="paymentDate" type="date" />
              <input name="referenceNumber" placeholder="Referans no" />
              <input name="description" placeholder="Açıklama" />
              <button className="primary-button" type="submit" disabled={purchasePayment.isPending}>{purchasePayment.isPending ? 'Kaydediliyor...' : 'Ödeme Kaydet'}</button>
            </form>

            <form className="cash-form" onSubmit={submitReturn}>
              <h2>Alış İadesi</h2>
              {detail.data.items.map((item) => (
                <label key={item.id}>
                  {item.productName}
                  <input
                    type="number"
                    min="0"
                    max={item.returnableQuantity}
                    step="0.001"
                    value={returnQuantities[item.id] ?? ''}
                    onChange={(event) => setReturnQuantities((current) => ({ ...current, [item.id]: Number(event.target.value || 0) }))}
                    placeholder={`İade edilebilir ${item.returnableQuantity}`}
                  />
                </label>
              ))}
              <input name="returnDate" type="date" />
              <input name="reason" placeholder="Sebep" required />
              <button className="danger-button" type="submit" disabled={purchaseReturn.isPending}>{purchaseReturn.isPending ? 'Kaydediliyor...' : 'İadeyi Onayla'}</button>
            </form>
          </div>
        </section>
      )}
    </section>
  );
}
