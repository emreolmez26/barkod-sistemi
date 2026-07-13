import { useState, type FormEvent } from 'react';
import { Barcode, Pencil, Power, Star, X } from 'lucide-react';
import { Link } from 'react-router-dom';
import { productApi, productImportApi } from '../api/endpoints';
import { getApiErrorMessage } from '../api/client';
import { getStoredUser } from '../features/auth/authStore';
import { useCategories, useCreateProduct, useProducts } from '../features/products/queries';
import type { BarcodeType, Product, ProductBarcode } from '../types/api';
import { money } from '../utils/money';

const barcodeTypes: { value: BarcodeType; label: string }[] = [
  { value: 'Retail', label: 'Tekli satış' },
  { value: 'Package', label: 'Koli / paket' },
  { value: 'Internal', label: 'Dahili' },
  { value: 'Weighted', label: 'Terazi / gramaj' },
  { value: 'Supplier', label: 'Tedarikçi' },
  { value: 'Other', label: 'Diğer' },
];

export function ProductsPage() {
  const [search, setSearch] = useState('');
  const products = useProducts(search);
  const categories = useCategories();
  const createProduct = useCreateProduct();
  const [generatedBarcode, setGeneratedBarcode] = useState('');
  const [selectedProduct, setSelectedProduct] = useState<Product | null>(null);
  const [barcodes, setBarcodes] = useState<ProductBarcode[]>([]);
  const [editing, setEditing] = useState<ProductBarcode | null>(null);
  const [message, setMessage] = useState('');
  const user = getStoredUser();
  const canManageBarcodes = user?.role === 'Admin' || user?.role === 'Manager';

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    await createProduct.mutateAsync({
      name: String(form.get('name')),
      barcode: String(form.get('barcode') || ''),
      brand: String(form.get('brand') || ''),
      unit: String(form.get('unit') || 'Adet'),
      purchasePrice: Number(form.get('purchasePrice')),
      salePrice: Number(form.get('salePrice')),
      stockQuantity: Number(form.get('stockQuantity')),
      minimumStockQuantity: Number(form.get('minimumStockQuantity')),
      categoryId: Number(form.get('categoryId')),
      catalogProductId: null,
    });
    event.currentTarget.reset();
    setGeneratedBarcode('');
  }

  async function generateBarcode() {
    const result = await productApi.generateBarcode();
    setGeneratedBarcode(result.barcode);
  }

  async function openBarcodes(product: Product) {
    setSelectedProduct(product);
    setEditing(null);
    setMessage('');
    setBarcodes(await productApi.barcodes(product.id));
  }

  async function refreshBarcodes() {
    if (!selectedProduct) return;
    setBarcodes(await productApi.barcodes(selectedProduct.id));
    await products.refetch();
  }

  async function saveBarcode(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!selectedProduct) return;
    const form = new FormData(event.currentTarget);
    const payload = {
      barcode: String(form.get('barcode')),
      barcodeType: String(form.get('barcodeType')) as BarcodeType,
      unitMultiplier: Number(form.get('unitMultiplier') || 1),
      isPrimary: form.get('isPrimary') === 'on',
      isActive: editing?.isActive ?? true,
      description: String(form.get('description') || '') || null,
    };
    try {
      if (editing) await productApi.updateBarcode(selectedProduct.id, editing.id, payload);
      else await productApi.addBarcode(selectedProduct.id, payload);
      setEditing(null);
      event.currentTarget.reset();
      setMessage('Barkod kaydedildi.');
      await refreshBarcodes();
    } catch (error) {
      setMessage(getApiErrorMessage(error, 'Barkod kaydedilemedi.'));
    }
  }

  async function setPrimary(barcodeId: number) {
    if (!selectedProduct) return;
    await productApi.setPrimaryBarcode(selectedProduct.id, barcodeId);
    setMessage('Primary barkod değiştirildi.');
    await refreshBarcodes();
  }

  async function deactivate(barcodeId: number) {
    if (!selectedProduct) return;
    try {
      await productApi.deactivateBarcode(selectedProduct.id, barcodeId);
      setMessage('Barkod pasife alındı.');
      await refreshBarcodes();
    } catch (error) {
      setMessage(getApiErrorMessage(error, 'Barkod pasife alınamadı.'));
    }
  }

  async function generateForProduct() {
    if (!selectedProduct) return;
    const created = await productApi.generateProductBarcode(selectedProduct.id);
    setMessage(`Dahili barkod üretildi: ${created.barcode}`);
    await refreshBarcodes();
  }

  async function downloadBlob(blobPromise: Promise<Blob>, fileName: string) {
    const blob = await blobPromise;
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = fileName;
    link.click();
    URL.revokeObjectURL(url);
  }

  return (
    <section className="page-stack">
      <div className="page-actions">
        <h1>Ürünler</h1>
        <Link className="ghost-button" to="/products/import">Excel'den Aktar</Link>
        <Link className="ghost-button" to="/products/labels">Barkod Etiketi</Link>
        <button className="ghost-button" type="button" onClick={() => downloadBlob(productImportApi.template(), 'webpos-urun-import-sablonu.csv')}>Şablon İndir</button>
        <button className="ghost-button" type="button" onClick={() => downloadBlob(productImportApi.exportProducts(), 'webpos-urunler.csv')}>Export</button>
      </div>

      <form className="inline-form" onSubmit={submit}>
        <input name="name" placeholder="Ürün adı" required />
        <input key={generatedBarcode} name="barcode" placeholder="Barkod (opsiyonel)" defaultValue={generatedBarcode} />
        <button className="ghost-button" type="button" onClick={generateBarcode}>Barkod Üret</button>
        <input name="brand" placeholder="Marka" />
        <input name="unit" placeholder="Birim" defaultValue="Adet" />
        <input name="purchasePrice" type="number" min="0" step="0.01" placeholder="Alış" required />
        <input name="salePrice" type="number" min="0.01" step="0.01" placeholder="Satış" required />
        <input name="stockQuantity" type="number" min="0" step="0.001" placeholder="Stok" required />
        <input name="minimumStockQuantity" type="number" min="0" step="0.001" placeholder="Min stok" required />
        <select name="categoryId" required>
          <option value="">Kategori</option>
          {categories.data?.map((category) => <option key={category.id} value={category.id}>{category.name}</option>)}
        </select>
        <button className="primary-button" type="submit" disabled={createProduct.isPending}>{createProduct.isPending ? 'Ekleniyor...' : 'Ekle'}</button>
      </form>

      <input className="search-input" value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Ürün, marka veya barkod ara" />
      {products.isError && (
        <div className="notice error-notice">
          <span>{getApiErrorMessage(products.error, 'Ürünler backend üzerinden alınamadı.')}</span>
          <button className="ghost-button" type="button" onClick={() => products.refetch()}>Tekrar Dene</button>
        </div>
      )}
      <div className="data-table">
        <div className="data-head product-cols"><span>Ürün</span><span>Barkod</span><span>Marka</span><span>Kategori</span><span>Stok</span><span>Maliyet</span><span>Satış</span><span>Kâr</span><span></span></div>
        {products.data?.items.map((product) => (
          <div className="data-row product-cols" key={product.id}>
            <strong>{product.name}</strong>
            <span>{product.barcode || '-'}</span>
            <span>{product.brand || '-'}</span>
            <span>{product.categoryName}</span>
            <span>{product.stockQuantity} {product.unit}</span>
            <span>{money(product.purchasePrice)}</span>
            <span>{money(product.salePrice)}</span>
            <span>{money(product.salePrice - product.purchasePrice)} / %{product.purchasePrice > 0 ? (((product.salePrice - product.purchasePrice) / product.purchasePrice) * 100).toFixed(1) : '0.0'}</span>
            {canManageBarcodes && <button className="icon-button" type="button" title="Barkodları yönet" onClick={() => openBarcodes(product)}><Barcode size={18} /></button>}
          </div>
        ))}
      </div>

      {selectedProduct && (
        <div className="modal-backdrop" onClick={() => setSelectedProduct(null)}>
          <section className="barcode-manager" onClick={(event) => event.stopPropagation()}>
            <header className="modal-header">
              <div><h2>{selectedProduct.name}</h2><span>Barkodlar</span></div>
              <button className="icon-button" type="button" title="Kapat" onClick={() => setSelectedProduct(null)}><X size={18} /></button>
            </header>
            {message && <p className="notice">{message}</p>}
            <div className="page-actions">
              <button className="ghost-button" type="button" onClick={generateForProduct}>Dahili Barkod Üret</button>
              <Link className="ghost-button" to="/products/labels">Etiket Hazırla</Link>
            </div>
            <form className="barcode-edit-form" onSubmit={saveBarcode}>
              <input name="barcode" placeholder="Barkod" defaultValue={editing?.barcode ?? ''} key={`barcode-${editing?.id ?? 0}`} required />
              <select name="barcodeType" defaultValue={editing?.barcodeType ?? 'Retail'} key={`type-${editing?.id ?? 0}`}>
                {barcodeTypes.map((type) => <option key={type.value} value={type.value}>{type.label}</option>)}
              </select>
              <input name="unitMultiplier" type="number" min="0.001" step="0.001" defaultValue={editing?.unitMultiplier ?? 1} key={`multiplier-${editing?.id ?? 0}`} />
              <input name="description" placeholder="Açıklama" defaultValue={editing?.description ?? ''} key={`description-${editing?.id ?? 0}`} />
              <label className="checkbox-label"><input name="isPrimary" type="checkbox" defaultChecked={editing?.isPrimary ?? false} key={`primary-${editing?.id ?? 0}`} />Primary</label>
              <button className="primary-button" type="submit">{editing ? 'Güncelle' : 'Barkod Ekle'}</button>
            </form>
            <div className="data-table">
              <div className="data-head barcode-cols"><span>Barkod</span><span>Tip</span><span>Çarpan</span><span>Primary</span><span>Durum</span><span>İşlemler</span></div>
              {barcodes.map((item) => (
                <div className="data-row barcode-cols" key={item.id}>
                  <strong>{item.barcode}</strong><span>{item.barcodeType}</span><span>{item.unitMultiplier}</span>
                  <span>{item.isPrimary ? 'Evet' : '-'}</span><span>{item.isActive ? 'Aktif' : 'Pasif'}</span>
                  <div className="row-actions">
                    <button className="icon-button" type="button" title="Düzenle" onClick={() => setEditing(item)}><Pencil size={16} /></button>
                    {!item.isPrimary && item.isActive && <button className="icon-button" type="button" title="Primary yap" onClick={() => setPrimary(item.id)}><Star size={16} /></button>}
                    {!item.isPrimary && item.isActive && <button className="icon-button danger" type="button" title="Pasife al" onClick={() => deactivate(item.id)}><Power size={16} /></button>}
                  </div>
                </div>
              ))}
            </div>
          </section>
        </div>
      )}
    </section>
  );
}
