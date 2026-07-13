import { useEffect, useMemo, useRef, useState, type FormEvent } from 'react';
import { Minus, Plus, Printer, Search, Trash2, X } from 'lucide-react';
import { getApiErrorMessage } from '../api/client';
import { catalogProductApi, healthApi, productApi } from '../api/endpoints';
import { useActiveCustomers } from '../features/customers/queries';
import { getStoredUser } from '../features/auth/authStore';
import { useCategories, useProducts } from '../features/products/queries';
import { useHeldSales, useHoldSale, useRecallHeldSale } from '../features/pos/heldSaleQueries';
import { useCreateSale } from '../features/sales/queries';
import type { Customer, PaymentMethod, Product } from '../types/api';
import { money } from '../utils/money';

type CartLine = { product: Product; quantity: number; scannedBarcode?: string | null; unitMultiplier?: number | null };
type PosCommand = 'quantity' | 'discountAmount' | 'discountRate' | 'received';

const keypad = ['7', '8', '9', '4', '5', '6', '1', '2', '3', '0', '00', ','];

export function PosPage() {
  const [barcode, setBarcode] = useState('');
  const barcodeInputRef = useRef<HTMLInputElement | null>(null);
  const [search, setSearch] = useState('');
  const [discount, setDiscount] = useState(0);
  const [paymentMethod, setPaymentMethod] = useState<PaymentMethod>('Cash');
  const [received, setReceived] = useState('');
  const [splitCash, setSplitCash] = useState('');
  const [splitCard, setSplitCard] = useState('');
  const [splitOnAccount, setSplitOnAccount] = useState('');
  const [customerSearch, setCustomerSearch] = useState('');
  const [selectedCustomer, setSelectedCustomer] = useState<Customer | null>(null);
  const [dueDate, setDueDate] = useState('');
  const [cart, setCart] = useState<CartLine[]>([]);
  const [selectedProductId, setSelectedProductId] = useState<number | null>(null);
  const [activeCommand, setActiveCommand] = useState<PosCommand>('received');
  const [commandValue, setCommandValue] = useState('');
  const [heldOpen, setHeldOpen] = useState(false);
  const [splitOpen, setSplitOpen] = useState(false);
  const [message, setMessage] = useState('');
  const [apiStatus, setApiStatus] = useState<'checking' | 'ready' | 'not-ready' | 'down'>('checking');
  const [quickCreateBarcode, setQuickCreateBarcode] = useState('');
  const [quickCatalog, setQuickCatalog] = useState<{ id: number; name: string; brand: string; unit: string } | null>(null);
  const [isQuickCreating, setIsQuickCreating] = useState(false);
  const saleRequestKey = useRef<string | null>(null);
  const products = useProducts(search);
  const categories = useCategories();
  const user = getStoredUser();
  const customers = useActiveCustomers(customerSearch);
  const heldSales = useHeldSales();
  const holdSale = useHoldSale();
  const recallHeldSale = useRecallHeldSale();
  const createSale = useCreateSale();

  const subtotal = useMemo(() => cart.reduce((sum, line) => sum + line.product.salePrice * line.quantity, 0), [cart]);
  const safeDiscount = Math.min(Math.max(discount, 0), subtotal);
  const total = Math.max(0, subtotal - safeDiscount);
  const receivedAmount = Number(received.replace(',', '.') || 0);
  const remaining = Math.max(0, total - receivedAmount);
  const change = Math.max(0, receivedAmount - total);
  const splitCashAmount = Number(splitCash || 0);
  const splitCardAmount = Number(splitCard || 0);
  const splitOnAccountAmount = Number(splitOnAccount || 0);
  const splitTotal = splitCashAmount + splitCardAmount + splitOnAccountAmount;
  const splitRemaining = Math.max(0, total - splitTotal);
  const selectedLine = cart.find((line) => line.product.id === selectedProductId) ?? cart[cart.length - 1];

  function focusBarcodeInput() {
    window.setTimeout(() => barcodeInputRef.current?.focus(), 0);
  }

  useEffect(() => {
    let cancelled = false;

    async function checkHealth() {
      try {
        const status = await healthApi.ready();
        if (!cancelled) {
          setApiStatus(status === 'Ready' ? 'ready' : status === 'NotReady' ? 'not-ready' : 'down');
        }
      } catch {
        if (!cancelled) {
          setApiStatus('down');
        }
      }
    }

    checkHealth();
    const timer = window.setInterval(checkHealth, 15000);
    return () => {
      cancelled = true;
      window.clearInterval(timer);
    };
  }, []);

  function addProduct(product: Product, increment = 1, scannedBarcode?: string | null, unitMultiplier?: number | null) {
    setMessage('');
    setSelectedProductId(product.id);
    setCart((current) => {
      const existing = current.find((line) => line.product.id === product.id);
      if (existing) {
        return current.map((line) => (line.product.id === product.id
          ? { ...line, quantity: Math.min(line.quantity + increment, product.stockQuantity), scannedBarcode: scannedBarcode ?? line.scannedBarcode, unitMultiplier: unitMultiplier ?? line.unitMultiplier }
          : line));
      }
      return [...current, { product, quantity: Math.min(increment, product.stockQuantity), scannedBarcode, unitMultiplier }];
    });
  }

  async function scanBarcode() {
    if (!barcode.trim()) return;
    try {
      const product = await productApi.byBarcode(barcode.trim());
      addProduct(product, product.unitMultiplier, product.barcode, product.unitMultiplier);
      if (product.barcodeType === 'Package') setMessage(`Koli/paket barkodu: 1 paket = ${product.unitMultiplier} ${product.unit}.`);
      setBarcode('');
      focusBarcodeInput();
    } catch {
      const missingBarcode = barcode.trim();
      if (user?.role === 'Cashier') {
        setBarcode('');
        setMessage('Barkod bulunamadı. Yeni ürün oluşturmak için yönetici yetkisi gerekir.');
        focusBarcodeInput();
        return;
      }
      setQuickCreateBarcode(missingBarcode);
      setBarcode('');
      setMessage('Barkoda ait aktif ürün bulunamadı. Hızlı ürün oluşturabilirsin.');
      try {
        const catalog = await catalogProductApi.byBarcode(missingBarcode);
        setQuickCatalog({ id: catalog.id, name: catalog.name, brand: catalog.brand, unit: catalog.unit });
      } catch {
        setQuickCatalog(null);
      }
    }
  }

  function setQuantity(productId: number, quantity: number) {
    setCart((current) =>
      current
        .map((line) => (line.product.id === productId ? { ...line, quantity: Math.max(0, Math.min(line.product.stockQuantity, quantity)) } : line))
        .filter((line) => line.quantity > 0),
    );
  }

  function changeQuantity(productId: number, delta: number) {
    const line = cart.find((item) => item.product.id === productId);
    if (!line) return;
    setQuantity(productId, line.quantity + delta);
  }

  function removeSelectedLine() {
    if (!selectedLine) return;
    setCart((current) => current.filter((line) => line.product.id !== selectedLine.product.id));
    setSelectedProductId(null);
  }

  function appendKey(value: string) {
    setMessage('');
    setCommandValue((current) => {
      if (value === ',' && current.includes(',')) return current;
      return `${current}${value}`;
    });
  }

  function applyCommand(command: PosCommand = activeCommand) {
    const raw = commandValue.trim();
    const numericValue = Number(raw.replace(',', '.'));
    if (!raw || Number.isNaN(numericValue)) {
      setMessage('Geçerli bir değer girin.');
      return;
    }

    if (command === 'quantity') {
      if (!selectedLine) {
        setMessage('Miktar değiştirmek için satır seçin.');
        return;
      }
      if (numericValue <= 0) {
        setMessage('Miktar sıfırdan büyük olmalıdır.');
        return;
      }
      if (numericValue > selectedLine.product.stockQuantity) {
        setMessage('Yeterli stok bulunmamaktadır.');
        return;
      }
      setQuantity(selectedLine.product.id, numericValue);
    }

    if (command === 'discountAmount') {
      setDiscount(Math.min(Math.max(numericValue, 0), subtotal));
    }

    if (command === 'discountRate') {
      setDiscount(Math.min(subtotal, subtotal * Math.max(numericValue, 0) / 100));
    }

    if (command === 'received') {
      setPaymentMethod('Cash');
      setReceived(raw.replace(',', '.'));
    }

    setCommandValue('');
  }

  function selectCommand(command: PosCommand) {
    setActiveCommand(command);
    setCommandValue('');
    setMessage('');
  }

  function clearCart() {
    setCart([]);
    setDiscount(0);
    setReceived('');
    setSplitCash('');
    setSplitCard('');
    setSplitOnAccount('');
    setDueDate('');
    setSelectedProductId(null);
    setCommandValue('');
    setMessage('Satış iptal edildi.');
  }

  async function holdCurrentSale() {
    if (cart.length === 0) {
      setMessage('Bekletilecek sepet boş.');
      return;
    }

    const note = window.prompt('Bekleyen satış notu');
    if (note === null) return;

    await holdSale.mutateAsync({
      note,
      items: cart.map((line) => ({ productId: line.product.id, quantity: line.quantity })),
    });
    setCart([]);
    setDiscount(0);
    setReceived('');
    setSelectedProductId(null);
    setMessage('Satış beklemeye alındı.');
  }

  async function recallSale(id: number) {
    try {
      const heldSale = await recallHeldSale.mutateAsync(id);
      const recalledProducts = await Promise.all(heldSale.items.map((item) => productApi.byId(item.productId)));
      setCart(heldSale.items.map((item, index) => ({ product: recalledProducts[index], quantity: item.quantity })));
      setSelectedProductId(heldSale.items[0]?.productId ?? null);
      setHeldOpen(false);
      setMessage('Bekleyen satış sepete alındı.');
    } catch {
      setMessage('Bekleyen satış geri çağrılamadı. Ürün veya stok durumunu kontrol edin.');
    }
  }

  async function completeSale(printAfterSale = false) {
    if (cart.length === 0) {
      setMessage('Sepet boş.');
      return;
    }

    if (safeDiscount > subtotal) {
      setMessage('İndirim ara toplamdan büyük olamaz.');
      return;
    }

    if (paymentMethod === 'Cash' && receivedAmount < total) {
      setMessage(`Eksik ödeme var. Kalan tutar: ${money(remaining)}.`);
      return;
    }

    if (paymentMethod === 'Split' && splitTotal !== total) {
      setMessage(`Parçalı ödeme toplamı genel toplamla eşleşmeli. Kalan: ${money(splitRemaining)}.`);
      return;
    }

    if (paymentMethod === 'OnAccount' && !selectedCustomer) {
      setMessage('Cari satış için müşteri seçin.');
      return;
    }

    if (paymentMethod === 'Split' && splitOnAccountAmount > 0 && !selectedCustomer) {
      setMessage('Parçalı ödemede cari tutar için müşteri seçin.');
      return;
    }

    try {
      saleRequestKey.current ??= crypto.randomUUID();
      const payments = paymentMethod === 'Split'
        ? [
            ...(splitCashAmount > 0 ? [{ paymentMethod: 'Cash' as const, amount: splitCashAmount }] : []),
            ...(splitCardAmount > 0 ? [{ paymentMethod: 'Card' as const, amount: splitCardAmount }] : []),
            ...(splitOnAccountAmount > 0 ? [{ paymentMethod: 'OnAccount' as const, amount: splitOnAccountAmount }] : []),
          ]
        : undefined;

      await createSale.mutateAsync({
        paymentMethod,
        discountAmount: safeDiscount,
        items: cart.map((line) => ({ productId: line.product.id, quantity: line.quantity, scannedBarcode: line.scannedBarcode, unitMultiplier: line.unitMultiplier })),
        payments,
        customerId: selectedCustomer?.id ?? null,
        dueDate: dueDate || null,
        idempotencyKey: saleRequestKey.current,
      });
      saleRequestKey.current = null;
      setCart([]);
      setDiscount(0);
      setReceived('');
      setSplitCash('');
      setSplitCard('');
      setSplitOnAccount('');
      setDueDate('');
      setSelectedProductId(null);
      setCommandValue('');
      setMessage(printAfterSale ? 'Satış tamamlandı. Yazdırma ekranı açılıyor.' : 'Satış tamamlandı.');
      focusBarcodeInput();
      if (printAfterSale) {
        window.print();
      }
    } catch (error) {
      setMessage(getApiErrorMessage(error, 'Satış tamamlanamadı. Stok, ödeme ve bağlantı durumunu kontrol edin.'));
    }
  }

  async function quickCreateProduct(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    setIsQuickCreating(true);
    try {
      const product = await productApi.quickCreate({
        name: String(form.get('name')),
        barcode: quickCreateBarcode,
        brand: String(form.get('brand') || ''),
        unit: String(form.get('unit') || 'Adet'),
        purchasePrice: Number(form.get('purchasePrice') || 0),
        salePrice: Number(form.get('salePrice')),
        stockQuantity: Number(form.get('stockQuantity') || 0),
        minimumStockQuantity: Number(form.get('minimumStockQuantity') || 0),
        categoryId: Number(form.get('categoryId')),
        catalogProductId: quickCatalog?.id ?? null,
      });
      addProduct(product, 1, quickCreateBarcode, 1);
      setQuickCreateBarcode('');
      setQuickCatalog(null);
      setMessage('Ürün oluşturuldu ve sepete eklendi.');
      focusBarcodeInput();
    } finally {
      setIsQuickCreating(false);
    }
  }

  const commandLabel = {
    quantity: 'Miktar değiştir',
    discountAmount: 'İndirim TL',
    discountRate: 'İndirim %',
    received: 'Alınan tutar',
  }[activeCommand];

  return (
    <section className="pos-grid">
      <header className="pos-header">
        <form onSubmit={(event) => { event.preventDefault(); void scanBarcode(); }} className="barcode-form">
          <Search size={20} />
          <input
            ref={barcodeInputRef}
            autoFocus
            value={barcode}
            onChange={(event) => setBarcode(event.target.value)}
            onKeyDown={(event) => {
              if (event.key === 'Enter') {
                event.preventDefault();
                void scanBarcode();
              }
            }}
            placeholder="Barkod okutun veya yazın"
          />
        </form>
        <div className="status">
          {apiStatus === 'ready' && 'Bağlı'}
          {apiStatus === 'not-ready' && 'Sunucu Hazır Değil'}
          {apiStatus === 'down' && 'Bağlantı Yok'}
          {apiStatus === 'checking' && 'Kontrol Ediliyor'}
        </div>
        <div className="clock">{new Date().toLocaleString('tr-TR')}</div>
      </header>
      {quickCreateBarcode && (
        <div className="modal-backdrop" onClick={() => { setQuickCreateBarcode(''); focusBarcodeInput(); }}>
          <form className="quick-create-modal" onSubmit={quickCreateProduct} onClick={(event) => event.stopPropagation()}>
            <header className="modal-header">
              <div>
                <h2>Hızlı Ürün Oluştur</h2>
                <span>{quickCreateBarcode}</span>
              </div>
              <button className="icon-button" type="button" onClick={() => { setQuickCreateBarcode(''); focusBarcodeInput(); }}><X size={18} /></button>
            </header>
            <input name="name" placeholder="Ürün adı" defaultValue={quickCatalog?.name ?? ''} required />
            <input name="brand" placeholder="Marka" defaultValue={quickCatalog?.brand ?? ''} />
            <input name="unit" placeholder="Birim" defaultValue={quickCatalog?.unit ?? 'Adet'} />
            <select name="categoryId" required defaultValue="">
              <option value="">Kategori seç</option>
              {categories.data?.map((category) => <option key={category.id} value={category.id}>{category.name}</option>)}
            </select>
            <input name="purchasePrice" type="number" min="0" step="0.01" placeholder="Alış fiyatı" />
            <input name="salePrice" type="number" min="0.01" step="0.01" placeholder="Satış fiyatı" required />
            <input name="stockQuantity" type="number" min="0" step="0.001" placeholder="Başlangıç stoku" />
            <input name="minimumStockQuantity" type="number" min="0" step="0.001" placeholder="Minimum stok" />
            <button className="primary-button" type="submit" disabled={isQuickCreating}>{isQuickCreating ? 'Kaydediliyor...' : 'Kaydet ve Sepete Ekle'}</button>
          </form>
        </div>
      )}

      <section className="cart-panel">
        <div className="table-head">
          <span>Ürün</span>
          <span>Adet</span>
          <span>Birim</span>
          <span>Toplam</span>
          <span></span>
        </div>
        {cart.length === 0 && <div className="empty">Sepet boş</div>}
        {cart.map((line) => (
          <button
            className={`cart-row cart-row-button ${selectedProductId === line.product.id ? 'selected-row' : ''}`}
            key={line.product.id}
            type="button"
            onClick={() => setSelectedProductId(line.product.id)}
          >
            <strong>{line.product.name}</strong>
            <div className="qty">
              <span className="qty-control" onClick={(event) => { event.stopPropagation(); changeQuantity(line.product.id, -1); }}><Minus size={16} /></span>
              <span>{line.quantity}</span>
              <span className="qty-control" onClick={(event) => { event.stopPropagation(); changeQuantity(line.product.id, 1); }}><Plus size={16} /></span>
            </div>
            <span>{money(line.product.salePrice)}</span>
            <span>{money(line.product.salePrice * line.quantity)}</span>
            <span className="icon-button" onClick={(event) => { event.stopPropagation(); setQuantity(line.product.id, 0); }}><Trash2 size={18} /></span>
          </button>
        ))}
      </section>

      <section className="actions-panel">
        <label>
          Müşteri Seç
          <input value={customerSearch} onChange={(event) => setCustomerSearch(event.target.value)} placeholder="Ad, telefon veya kod" />
        </label>
        {customerSearch && (
          <div className="customer-pick-list">
            {customers.data?.slice(0, 4).map((customer) => (
              <button type="button" key={customer.id} onClick={() => { setSelectedCustomer(customer); setCustomerSearch(''); }}>
                <strong>{customer.name}</strong>
                <span>{money(customer.currentBalance)} borç</span>
              </button>
            ))}
          </div>
        )}
        {selectedCustomer && (
          <div className="selected-customer">
            <strong>{selectedCustomer.name}</strong>
            <span>Bakiye {money(selectedCustomer.currentBalance)}</span>
            <span>Limit {selectedCustomer.creditLimit == null ? 'Limitsiz' : money(selectedCustomer.creditLimit)}</span>
            <button type="button" onClick={() => setSelectedCustomer(null)}>Kaldır</button>
          </div>
        )}

        <div className="command-display">
          <span>{commandLabel}</span>
          <strong>{commandValue || (activeCommand === 'received' ? received || '0' : '0')}</strong>
        </div>

        <div className="pos-keypad">
          {keypad.map((key) => (
            <button key={key} type="button" onClick={() => appendKey(key)}>{key}</button>
          ))}
          <button type="button" onClick={() => setCommandValue((current) => current.slice(0, -1))}>Sil</button>
          <button type="button" onClick={() => setCommandValue('')}>C</button>
          <button className="accent" type="button" onClick={() => applyCommand()}>Enter</button>
        </div>

        <div className="pos-command-grid">
          <button type="button" onClick={() => selectCommand('quantity')}>Miktar Değiştir</button>
          <button type="button" onClick={() => selectCommand('discountAmount')}>İndirim TL</button>
          <button type="button" onClick={() => selectCommand('discountRate')}>İndirim %</button>
          <button type="button" onClick={removeSelectedLine}>Satır Sil</button>
        </div>

        <div className="segmented">
          <button className={paymentMethod === 'Cash' ? 'selected' : ''} type="button" onClick={() => { setPaymentMethod('Cash'); selectCommand('received'); }}>Nakit</button>
          <button className={paymentMethod === 'Card' ? 'selected' : ''} type="button" onClick={() => setPaymentMethod('Card')}>Kart</button>
        </div>
        <button className={`ghost-light-button ${paymentMethod === 'OnAccount' ? 'selected-outline' : ''}`} type="button" onClick={() => setPaymentMethod('OnAccount')}>Cari</button>
        <button className={`ghost-light-button ${paymentMethod === 'Split' ? 'selected-outline' : ''}`} type="button" onClick={() => { setPaymentMethod('Split'); setSplitOpen(true); }}>Parçalı Ödeme</button>

        <label>
          Alınan
          <input type="number" value={received} min={0} onChange={(e) => setReceived(e.target.value)} disabled={paymentMethod !== 'Cash'} />
        </label>
        {(paymentMethod === 'OnAccount' || splitOnAccountAmount > 0) && (
          <label>
            Vade
            <input type="date" value={dueDate} onChange={(event) => setDueDate(event.target.value)} />
          </label>
        )}

        <div className={`summary ${paymentMethod === 'Cash' && receivedAmount < total && total > 0 ? 'summary-warning' : ''}`}>
          <span>Ara toplam {money(subtotal)}</span>
          <span>İndirim {money(safeDiscount)}</span>
          <strong>Genel toplam {money(total)}</strong>
          {paymentMethod === 'Cash' && receivedAmount < total && <span>Kalan {money(remaining)}</span>}
          {paymentMethod === 'Cash' && receivedAmount >= total && <span>Para üstü {money(change)}</span>}
          {paymentMethod === 'Split' && <span>Parçalı ödeme kalan {money(splitRemaining)}</span>}
          {(paymentMethod === 'OnAccount' || splitOnAccountAmount > 0) && <span>Cari vade {dueDate || 'Seçilmedi'}</span>}
        </div>

        {message && <p className="notice">{message}</p>}

        <div className="sale-button-grid">
          <button className="primary-button big" type="button" disabled={createSale.isPending} onClick={() => completeSale(false)}>Kaydet (F2)</button>
          <button className="print-button big" type="button" disabled={createSale.isPending} onClick={() => completeSale(true)}><Printer size={18} />Kaydet Yazdır</button>
          <button className="ghost-light-button" type="button" onClick={holdCurrentSale}>Satışı Beklet</button>
          <button className="ghost-light-button" type="button" onClick={() => setHeldOpen(true)}>Bekleyenler ({heldSales.data?.length ?? 0})</button>
          <button className="danger-button" type="button" onClick={removeSelectedLine}>Satır Sil</button>
          <button className="danger-button" type="button" onClick={clearCart}><X size={18} />İptal</button>
        </div>
      </section>

      <section className="quick-panel">
        <input value={search} onChange={(e) => setSearch(e.target.value)} placeholder="Ürün ara" />
        {products.isError && (
          <div className="notice error-notice">
            <span>{getApiErrorMessage(products.error, 'Ürünler backend üzerinden alınamadı.')}</span>
            <button className="ghost-button" type="button" onClick={() => products.refetch()}>Tekrar Dene</button>
          </div>
        )}
        <div className="quick-products">
          {products.data?.items.map((product) => (
            <button className="product-tile" type="button" key={product.id} onClick={() => addProduct(product)}>
              <strong>{product.name}</strong>
              <span>{product.categoryName}</span>
              <b>{money(product.salePrice)}</b>
              <small>Stok {product.stockQuantity}</small>
            </button>
          ))}
        </div>
      </section>

      {heldOpen && (
        <div className="modal-backdrop" onClick={() => setHeldOpen(false)}>
          <section className="sale-detail-modal" onClick={(event) => event.stopPropagation()}>
            <header className="modal-header">
              <h2>Bekleyen Satışlar</h2>
              <button className="icon-button" type="button" onClick={() => setHeldOpen(false)}><X size={18} /></button>
            </header>
            {heldSales.data?.length === 0 && <p className="empty-inline">Bekleyen satış yok</p>}
            {heldSales.data?.map((heldSale) => (
              <div className="held-sale-row" key={heldSale.id}>
                <div>
                  <strong>{heldSale.holdNumber}</strong>
                  <span>{new Date(heldSale.heldAt).toLocaleString('tr-TR')}</span>
                  {heldSale.note && <small>{heldSale.note}</small>}
                </div>
                <span>{heldSale.items.length} kalem</span>
                <button className="primary-button" type="button" onClick={() => recallSale(heldSale.id)}>Geri Çağır</button>
              </div>
            ))}
          </section>
        </div>
      )}

      {splitOpen && (
        <div className="modal-backdrop" onClick={() => setSplitOpen(false)}>
          <section className="split-payment-modal" onClick={(event) => event.stopPropagation()}>
            <header className="modal-header">
              <h2>Parçalı Ödeme</h2>
              <button className="icon-button" type="button" onClick={() => setSplitOpen(false)}><X size={18} /></button>
            </header>
            <div className="summary">
              <span>Toplam {money(total)}</span>
              <strong>Kalan {money(splitRemaining)}</strong>
            </div>
            <label>
              Nakit
              <input type="number" min="0" step="0.01" value={splitCash} onChange={(event) => setSplitCash(event.target.value)} />
            </label>
            <label>
              Kart
              <input type="number" min="0" step="0.01" value={splitCard} onChange={(event) => setSplitCard(event.target.value)} />
            </label>
            <label>
              Cari
              <input type="number" min="0" step="0.01" value={splitOnAccount} onChange={(event) => setSplitOnAccount(event.target.value)} />
            </label>
            <label>
              Vade
              <input type="date" value={dueDate} onChange={(event) => setDueDate(event.target.value)} />
            </label>
            <button className="primary-button" type="button" onClick={() => setSplitOpen(false)}>Uygula</button>
          </section>
        </div>
      )}
    </section>
  );
}
