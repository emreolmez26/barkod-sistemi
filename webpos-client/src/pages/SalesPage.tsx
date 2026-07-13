import { useMemo, useRef, useState, type FormEvent } from 'react';
import { Printer, RotateCcw, X } from 'lucide-react';
import { useCreateRefund, useSales } from '../features/sales/queries';
import type { PaymentMethod, Sale } from '../types/api';
import { money } from '../utils/money';

function paymentLabel(method: PaymentMethod) {
  if (method === 'Cash') return 'Nakit';
  if (method === 'Card') return 'Kart';
  if (method === 'OnAccount') return 'Cari';
  return 'Parçalı';
}

export function SalesPage() {
  const sales = useSales();
  const createRefund = useCreateRefund();
  const [selectedSale, setSelectedSale] = useState<Sale | null>(null);
  const [refundOpen, setRefundOpen] = useState(false);
  const [quantities, setQuantities] = useState<Record<number, string>>({});
  const [returnToStock, setReturnToStock] = useState(true);
  const [reason, setReason] = useState('');
  const [paymentMethod, setPaymentMethod] = useState<PaymentMethod>('Cash');
  const [error, setError] = useState('');
  const refundRequestKey = useRef<string | null>(null);

  const refundTotal = useMemo(() => {
    if (!selectedSale) return 0;
    return selectedSale.items.reduce((sum, item) => sum + (Number(quantities[item.id] || 0) * item.unitPrice), 0);
  }, [quantities, selectedSale]);

  function openRefund(sale: Sale) {
    setSelectedSale(sale);
    setRefundOpen(true);
    setQuantities({});
    setReason('');
    setReturnToStock(true);
    setPaymentMethod(sale.paymentMethod);
    setError('');
  }

  async function submitRefund(event: FormEvent) {
    event.preventDefault();
    if (!selectedSale) return;
    const items = selectedSale.items
      .map((item) => ({ saleItemId: item.id, quantity: Number(quantities[item.id] || 0), returnToStock }))
      .filter((item) => item.quantity > 0);

    if (items.length === 0) {
      setError('İade edilecek ürün seçin.');
      return;
    }

    try {
      refundRequestKey.current ??= crypto.randomUUID();
      await createRefund.mutateAsync({ saleId: selectedSale.id, payload: { reason, paymentMethod, items, idempotencyKey: refundRequestKey.current } });
      refundRequestKey.current = null;
      setRefundOpen(false);
      setSelectedSale(null);
    } catch {
      setError('İade tamamlanamadı. Miktarları ve yetkinizi kontrol edin.');
    }
  }

  return (
    <section className="page-stack">
      <h1>Satış Geçmişi</h1>
      <div className="data-table">
        <div className="data-head sale-cols"><span>No</span><span>Tarih</span><span>Kasiyer</span><span>Ödeme</span><span>Tutar</span></div>
        {sales.data?.map((sale) => (
          <button className="data-row sale-cols row-button" key={sale.id} type="button" onClick={() => setSelectedSale(sale)}>
            <strong>{sale.saleNumber}</strong>
            <span>{new Date(sale.saleDate).toLocaleString('tr-TR')}</span>
            <span>{sale.cashier}</span>
            <span>{paymentLabel(sale.paymentMethod)}</span>
            <span>{money(sale.totalAmount)}</span>
          </button>
        ))}
      </div>

      {selectedSale && (
        <div className="modal-backdrop" onClick={() => { setSelectedSale(null); setRefundOpen(false); }}>
          <section className="sale-detail-modal" onClick={(event) => event.stopPropagation()}>
            <header className="modal-header">
              <div>
                <h2>{selectedSale.saleNumber}</h2>
                <span>{new Date(selectedSale.saleDate).toLocaleString('tr-TR')} - {selectedSale.cashier}</span>
              </div>
              <button className="icon-button" type="button" onClick={() => { setSelectedSale(null); setRefundOpen(false); }}><X size={18} /></button>
            </header>

            <div className="detail-grid">
              <div><span>Ara Toplam</span><strong>{money(selectedSale.subtotal)}</strong></div>
              <div><span>İndirim</span><strong>{money(selectedSale.discountAmount)}</strong></div>
              <div><span>Genel Toplam</span><strong>{money(selectedSale.totalAmount)}</strong></div>
              <div><span>Durum</span><strong>{selectedSale.status}</strong></div>
              <div><span>Müşteri</span><strong>{selectedSale.customerName ?? 'Perakende'}</strong></div>
            </div>

            <h3>Ürünler</h3>
            <div className="detail-table">
              <div className="detail-head"><span>Ürün</span><span>Adet</span><span>İade</span><span>Kalan</span><span>Toplam</span></div>
              {selectedSale.items.map((item) => (
                <div className="detail-row" key={item.id}>
                  <strong>{item.productName}</strong>
                  <span>{item.quantity}</span>
                  <span>{item.refundedQuantity}</span>
                  <span>{item.refundableQuantity}</span>
                  <span>{money(item.lineTotal)}</span>
                </div>
              ))}
            </div>

            <h3>Ödemeler</h3>
            {selectedSale.payments.map((payment, index) => (
              <div className="list-row" key={`${payment.paymentMethod}-${index}`}>
                <span>{paymentLabel(payment.paymentMethod)}</span>
                <strong>{money(payment.amount)}</strong>
              </div>
            ))}

            <h3>İadeler</h3>
            {selectedSale.refunds.length === 0 && <p className="empty-inline">İade yok</p>}
            {selectedSale.refunds.map((refund) => (
              <div className="list-row" key={refund.id}>
                <span>{refund.refundNumber} - {refund.reason}</span>
                <strong>{money(refund.totalAmount)}</strong>
              </div>
            ))}

            {!refundOpen && (
              <div className="modal-actions">
                <button className="print-button" type="button" onClick={() => window.print()}><Printer size={18} />Fiş Yazdır</button>
                <button className="primary-button" type="button" onClick={() => openRefund(selectedSale)}><RotateCcw size={18} />İade Başlat</button>
              </div>
            )}

            {refundOpen && (
              <form className="refund-form" onSubmit={submitRefund}>
                <h3>İade</h3>
                {selectedSale.items.map((item) => (
                  <label className="refund-line" key={item.id}>
                    <span>{item.productName} <small>Kalan: {item.refundableQuantity}</small></span>
                    <input
                      min={0}
                      max={item.refundableQuantity}
                      step="0.001"
                      type="number"
                      value={quantities[item.id] ?? ''}
                      onChange={(event) => setQuantities((current) => ({ ...current, [item.id]: event.target.value }))}
                      disabled={item.refundableQuantity <= 0}
                    />
                  </label>
                ))}
                <label>
                  İade sebebi
                  <input value={reason} onChange={(event) => setReason(event.target.value)} required />
                </label>
                <label className="checkbox-line">
                  <input type="checkbox" checked={returnToStock} onChange={(event) => setReturnToStock(event.target.checked)} />
                  Stoğa geri dönsün
                </label>
                <select value={paymentMethod} onChange={(event) => setPaymentMethod(event.target.value as PaymentMethod)}>
                  <option value="Cash">Nakit</option>
                  <option value="Card">Kart</option>
                  <option value="OnAccount">Cari</option>
                </select>
                <div className="summary"><strong>Toplam iade {money(refundTotal)}</strong></div>
                {error && <p className="notice">{error}</p>}
                <div className="modal-actions">
                  <button className="primary-button" type="submit" disabled={createRefund.isPending}>İadeyi Tamamla</button>
                  <button className="ghost-light-button" type="button" onClick={() => setRefundOpen(false)}>Vazgeç</button>
                </div>
              </form>
            )}
          </section>
        </div>
      )}
    </section>
  );
}
