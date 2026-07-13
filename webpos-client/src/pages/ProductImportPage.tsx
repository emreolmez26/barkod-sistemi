import { useMemo, useState, type ChangeEvent } from 'react';
import * as XLSX from 'xlsx';
import { Link } from 'react-router-dom';
import { productImportApi } from '../api/endpoints';
import type { ProductImportDuplicateStrategy, ProductImportRow } from '../types/api';

type ImportField = keyof Omit<ProductImportRow, 'rowNumber' | 'isActive'> | 'isActive';
type RawRow = Record<string, unknown>;

const fields: { key: ImportField; label: string; required: boolean }[] = [
  { key: 'productCode', label: 'ProductCode', required: false },
  { key: 'barcode', label: 'Barcode', required: true },
  { key: 'barcode2', label: 'Additional Barcode 1', required: false },
  { key: 'barcode3', label: 'Additional Barcode 2', required: false },
  { key: 'packageBarcode', label: 'Package Barcode', required: false },
  { key: 'packageMultiplier', label: 'Package Unit Multiplier', required: false },
  { key: 'supplierBarcode', label: 'Supplier Barcode', required: false },
  { key: 'name', label: 'Name', required: true },
  { key: 'brand', label: 'Brand', required: false },
  { key: 'category', label: 'Category', required: true },
  { key: 'purchasePrice', label: 'PurchasePrice', required: false },
  { key: 'salePrice', label: 'SalePrice', required: true },
  { key: 'stockQuantity', label: 'StockQuantity', required: false },
  { key: 'minimumStockQuantity', label: 'MinimumStockQuantity', required: false },
  { key: 'unit', label: 'Unit', required: false },
  { key: 'isActive', label: 'IsActive', required: false },
];

const headerAliases: Record<ImportField, string[]> = {
  productCode: ['productcode', 'ürünkodu', 'urunkodu', 'stok_kodu', 'stokkodu', 'kod'],
  barcode: ['barcode', 'barkod', 'barkodno', 'barkod_no', 'ean'],
  barcode2: ['barcode2', 'barkod2', 'ekbarkod1', 'additionalbarcode'],
  barcode3: ['barcode3', 'barkod3', 'ekbarkod2'],
  packageBarcode: ['packagebarcode', 'paketbarkodu', 'kolibarkodu', 'koli_barkodu'],
  packageMultiplier: ['packagemultiplier', 'paketcarpani', 'kolicarpani', 'koli_adedi'],
  supplierBarcode: ['supplierbarcode', 'tedarikcibarkodu', 'tedarikci_barkodu'],
  name: ['name', 'ürünadı', 'urunadi', 'malzeme_adi', 'malzemeadı', 'ad'],
  brand: ['brand', 'marka'],
  category: ['category', 'kategori', 'grup'],
  purchasePrice: ['purchaseprice', 'alışfiyatı', 'alisfiyati', 'alis_fiyati', 'alış_fiyatı'],
  salePrice: ['saleprice', 'satışfiyatı', 'satisfiyati', 'satis_fiyat_1', 'satış_fiyatı'],
  stockQuantity: ['stockquantity', 'stok', 'miktar', 'quantity'],
  minimumStockQuantity: ['minimumstockquantity', 'minimumstok', 'minstok'],
  unit: ['unit', 'birim'],
  isActive: ['isactive', 'aktif'],
};

function normalizeHeader(value: string) {
  return value.toLocaleLowerCase('tr-TR').replace(/\s|-/g, '').replaceAll('ı', 'i');
}

function guessMapping(headers: string[]) {
  const mapping: Partial<Record<ImportField, string>> = {};
  for (const field of fields) {
    const match = headers.find((header) => headerAliases[field.key].includes(normalizeHeader(header)));
    if (match) mapping[field.key] = match;
  }
  return mapping;
}

function parseDecimal(value: unknown) {
  if (value == null || value === '') return 0;
  if (typeof value === 'number') return value;
  const text = String(value).trim().replace(/\s/g, '');
  const normalized = text.includes(',') && text.includes('.')
    ? text.replace(/\./g, '').replace(',', '.')
    : text.replace(',', '.');
  const result = Number(normalized);
  return Number.isFinite(result) ? result : Number.NaN;
}

function truthy(value: unknown) {
  if (value == null || value === '') return true;
  return ['true', '1', 'evet', 'aktif', 'yes'].includes(String(value).trim().toLocaleLowerCase('tr-TR'));
}

function downloadBlob(blob: Blob, fileName: string) {
  const url = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = fileName;
  link.click();
  URL.revokeObjectURL(url);
}

export function ProductImportPage() {
  const [fileName, setFileName] = useState('');
  const [headers, setHeaders] = useState<string[]>([]);
  const [rawRows, setRawRows] = useState<RawRow[]>([]);
  const [mapping, setMapping] = useState<Partial<Record<ImportField, string>>>({});
  const [strategy, setStrategy] = useState<ProductImportDuplicateStrategy>('Skip');
  const [result, setResult] = useState('');
  const [isImporting, setIsImporting] = useState(false);

  async function selectFile(event: ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0];
    if (!file) return;
    setResult('');
    setFileName(file.name);
    const buffer = await file.arrayBuffer();
    const workbook = XLSX.read(buffer, { type: 'array' });
    const sheet = workbook.Sheets[workbook.SheetNames[0]];
    const rows = XLSX.utils.sheet_to_json<RawRow>(sheet, { defval: '' }).slice(0, 5000);
    const discoveredHeaders = rows[0] ? Object.keys(rows[0]) : [];
    setHeaders(discoveredHeaders);
    setRawRows(rows);
    setMapping(guessMapping(discoveredHeaders));
  }

  const preview = useMemo(() => {
    const fileDuplicates = new Set<string>();
    const seen = new Set<string>();
    const rows = rawRows.map((row, index) => {
      const get = (field: ImportField) => mapping[field] ? row[mapping[field]!] : '';
      const barcode = String(get('barcode') ?? '').trim();
      const barcode2 = String(get('barcode2') ?? '').trim();
      const barcode3 = String(get('barcode3') ?? '').trim();
      const packageBarcode = String(get('packageBarcode') ?? '').trim();
      const supplierBarcode = String(get('supplierBarcode') ?? '').trim();
      for (const value of [barcode, barcode2, barcode3, packageBarcode, supplierBarcode].filter(Boolean)) {
        if (seen.has(value)) fileDuplicates.add(value);
        seen.add(value);
      }

      return {
        rowNumber: index + 2,
        productCode: String(get('productCode') ?? '').trim() || null,
        barcode,
        barcode2: barcode2 || null,
        barcode3: barcode3 || null,
        packageBarcode: packageBarcode || null,
        packageMultiplier: packageBarcode ? parseDecimal(get('packageMultiplier')) : null,
        supplierBarcode: supplierBarcode || null,
        name: String(get('name') ?? '').trim(),
        brand: String(get('brand') ?? '').trim() || null,
        category: String(get('category') ?? '').trim() || null,
        purchasePrice: parseDecimal(get('purchasePrice')),
        salePrice: parseDecimal(get('salePrice')),
        stockQuantity: parseDecimal(get('stockQuantity')),
        minimumStockQuantity: parseDecimal(get('minimumStockQuantity')),
        unit: String(get('unit') ?? '').trim() || 'Adet',
        isActive: truthy(get('isActive')),
      } satisfies ProductImportRow;
    });

    const errors = rows.map((row) => {
      const messages: string[] = [];
      if (!row.barcode) messages.push('Barkod eksik');
      if (!row.name) messages.push('Ürün adı eksik');
      if (!row.category) messages.push('Kategori eksik');
      if ([row.barcode, row.barcode2, row.barcode3, row.packageBarcode, row.supplierBarcode].some((value) => value && fileDuplicates.has(value))) messages.push('Dosya içi duplicate barkod');
      if (row.packageBarcode && (!Number.isFinite(row.packageMultiplier) || Number(row.packageMultiplier) <= 1)) messages.push('Paket çarpanı 1’den büyük olmalı');
      if (!Number.isFinite(row.purchasePrice) || row.purchasePrice < 0) messages.push('Alış fiyatı geçersiz');
      if (!Number.isFinite(row.salePrice) || row.salePrice <= 0) messages.push('Satış fiyatı geçersiz');
      if (!Number.isFinite(row.stockQuantity) || row.stockQuantity < 0) messages.push('Stok geçersiz');
      if (!Number.isFinite(row.minimumStockQuantity) || row.minimumStockQuantity < 0) messages.push('Minimum stok geçersiz');
      return { row, messages };
    });

    return { rows, errors, validCount: errors.filter((x) => x.messages.length === 0).length };
  }, [mapping, rawRows]);

  async function finalizeImport() {
    setIsImporting(true);
    try {
      const job = await productImportApi.finalize({
        importKey: crypto.randomUUID(),
        fileName,
        duplicateStrategy: strategy,
        rows: preview.rows,
      });
      setResult(`Import tamamlandı. Başarılı: ${job.successfulRows}, Hatalı: ${job.failedRows}, Atlanan: ${job.skippedRows}, Güncellenen: ${job.updatedRows}`);
    } finally {
      setIsImporting(false);
    }
  }

  return (
    <section className="page-stack">
      <div className="page-actions">
        <h1>Excel / CSV Ürün Import</h1>
        <Link className="ghost-button" to="/products">Ürünlere Dön</Link>
      </div>

      <div className="inline-form compact">
        <input type="file" accept=".xlsx,.xls,.csv" onChange={selectFile} />
        <button type="button" className="ghost-button" onClick={async () => downloadBlob(await productImportApi.template(), 'webpos-urun-import-sablonu.csv')}>Şablon İndir</button>
        <button type="button" className="ghost-button" onClick={async () => downloadBlob(await productImportApi.exportProducts(), 'webpos-urunler.csv')}>Ürünleri Export Et</button>
      </div>

      {headers.length > 0 && (
        <>
          <section className="detail-panel">
            <h2>Kolon Eşleştirme</h2>
            <div className="mapping-grid">
              {fields.map((field) => (
                <label key={field.key}>
                  {field.label}{field.required ? ' *' : ''}
                  <select value={mapping[field.key] ?? ''} onChange={(event) => setMapping((current) => ({ ...current, [field.key]: event.target.value || undefined }))}>
                    <option value="">Eşleşme yok</option>
                    {headers.map((header) => <option key={header} value={header}>{header}</option>)}
                  </select>
                </label>
              ))}
            </div>
          </section>

          <div className="metric-grid">
            <div className="metric"><span>Toplam Satır</span><strong>{preview.rows.length}</strong></div>
            <div className="metric"><span>Geçerli</span><strong>{preview.validCount}</strong></div>
            <div className="metric"><span>Hatalı</span><strong>{preview.errors.length - preview.validCount}</strong></div>
            <div className="metric"><span>Dosya</span><strong>{fileName}</strong></div>
          </div>

          <div className="inline-form compact">
            <select value={strategy} onChange={(event) => setStrategy(event.target.value as ProductImportDuplicateStrategy)}>
              <option value="Skip">Mevcut barkodu atla</option>
              <option value="PriceUpdate">Yalnızca fiyatları güncelle</option>
              <option value="PriceAndStockUpdate">Fiyat + stok güncelle</option>
              <option value="UpdateAllowedFields">İzin verilen tüm alanları güncelle</option>
            </select>
            <button className="primary-button" type="button" disabled={isImporting || preview.rows.length === 0} onClick={finalizeImport}>{isImporting ? 'Import ediliyor...' : 'Import Et'}</button>
          </div>

          {result && <p className="notice">{result}</p>}

          <div className="data-table">
            <div className="data-head import-cols"><span>Satır</span><span>Barkod</span><span>Ürün</span><span>Durum</span><span>Hata</span></div>
            {preview.errors.slice(0, 200).map(({ row, messages }) => (
              <div className="data-row import-cols" key={row.rowNumber}>
                <span>{row.rowNumber}</span>
                <span>{row.barcode || '-'}</span>
                <strong>{row.name || '-'}</strong>
                <span>{messages.length === 0 ? 'Geçerli' : 'Hatalı'}</span>
                <span>{messages.join(', ') || '-'}</span>
              </div>
            ))}
          </div>
        </>
      )}
    </section>
  );
}
