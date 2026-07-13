import { useRef, useState, type FormEvent } from 'react';
import { useCreateSupplier, useSupplier, useSupplierPayment, useSuppliers, useUpdateSupplier } from '../features/suppliers/queries';
import { getApiErrorMessage } from '../api/client';
import { money } from '../utils/money';
import type { SupplierPaymentMethod } from '../types/api';

export function SuppliersPage() {
  const [search, setSearch] = useState('');
  const [selectedId, setSelectedId] = useState<number>();
  const [message, setMessage] = useState('');
  const suppliers = useSuppliers(search);
  const detail = useSupplier(selectedId);
  const createSupplier = useCreateSupplier();
  const updateSupplier = useUpdateSupplier();
  const supplierPayment = useSupplierPayment();
  const paymentRequestKey = useRef<string | null>(null);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setMessage('');
    const form = new FormData(event.currentTarget);
    try {
      await createSupplier.mutateAsync({
        code: String(form.get('code')),
        name: String(form.get('name')),
        contactPerson: String(form.get('contactPerson') || ''),
        phone: String(form.get('phone') || ''),
        email: String(form.get('email') || ''),
        taxOffice: String(form.get('taxOffice') || ''),
        taxNumber: String(form.get('taxNumber') || ''),
        address: String(form.get('address') || ''),
        notes: String(form.get('notes') || ''),
      });
      event.currentTarget.reset();
      setMessage('Tedarikçi eklendi.');
    } catch (error) {
      setMessage(getApiErrorMessage(error, 'Tedarikçi kaydedilemedi.'));
    }
  }

  async function toggleActive(id: number) {
    const supplier = suppliers.data?.items.find((item) => item.id === id);
    if (!supplier) return;
    try {
      await updateSupplier.mutateAsync({
        id,
        payload: {
          code: supplier.code,
          name: supplier.name,
          contactPerson: supplier.contactPerson,
          phone: supplier.phone,
          email: supplier.email,
          taxOffice: supplier.taxOffice,
          taxNumber: supplier.taxNumber,
          address: supplier.address,
          notes: supplier.notes,
          isActive: !supplier.isActive,
        },
      });
      setMessage(!supplier.isActive ? 'Tedarikçi aktif yapıldı.' : 'Tedarikçi pasif yapıldı.');
    } catch (error) {
      setMessage(getApiErrorMessage(error, 'Tedarikçi güncellenemedi.'));
    }
  }

  async function pay(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!selectedId) return;
    setMessage('');
    const form = new FormData(event.currentTarget);
    try {
      paymentRequestKey.current ??= crypto.randomUUID();
      await supplierPayment.mutateAsync({
        supplierId: selectedId,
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
      setMessage('Ödeme kaydedildi.');
    } catch (error) {
      setMessage(getApiErrorMessage(error, 'Ödeme kaydedilemedi.'));
    }
  }

  return (
    <section className="page-stack">
      <h1>Tedarikçiler</h1>
      {message && <p className="notice">{message}</p>}

      <form className="inline-form" onSubmit={submit}>
        <input name="code" placeholder="Kod" required />
        <input name="name" placeholder="Tedarikçi adı" required />
        <input name="contactPerson" placeholder="Yetkili" />
        <input name="phone" placeholder="Telefon" />
        <input name="email" placeholder="E-posta" />
        <input name="taxOffice" placeholder="Vergi dairesi" />
        <input name="taxNumber" placeholder="Vergi no" />
        <input name="address" placeholder="Adres" />
        <input name="notes" placeholder="Not" />
        <button className="primary-button" type="submit">Ekle</button>
      </form>

      <input className="search-input" value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Tedarikçi adı veya kod ara" />
      <div className="data-table">
        <div className="data-head supplier-cols"><span>Kod</span><span>Tedarikçi</span><span>Telefon</span><span>Vergi No</span><span>Güncel Borç</span><span>Durum</span><span>İşlemler</span></div>
        {suppliers.data?.items.map((supplier) => (
          <div className="data-row supplier-cols" key={supplier.id}>
            <strong>{supplier.code}</strong>
            <span>{supplier.name}</span>
            <span>{supplier.phone || '-'}</span>
            <span>{supplier.taxNumber || '-'}</span>
            <span>{money(supplier.currentBalance)}</span>
            <span>{supplier.isActive ? 'Aktif' : 'Pasif'}</span>
            <span className="row-actions">
              <button className="ghost-button" type="button" onClick={() => setSelectedId(supplier.id)}>Detay</button>
              <button className="ghost-button" type="button" onClick={() => toggleActive(supplier.id)}>{supplier.isActive ? 'Pasif' : 'Aktif'}</button>
            </span>
          </div>
        ))}
      </div>

      {detail.data && (
        <section className="detail-panel">
          <h2>{detail.data.supplier.name}</h2>
          <div className="metric-grid">
            <div className="metric"><span>Güncel Borç</span><strong>{money(detail.data.summary.currentBalance)}</strong></div>
            <div className="metric"><span>Toplam Alış</span><strong>{money(detail.data.summary.totalPurchases)}</strong></div>
            <div className="metric"><span>Toplam Ödeme</span><strong>{money(detail.data.summary.totalPayments)}</strong></div>
            <div className="metric"><span>Toplam Alış İadesi</span><strong>{money(detail.data.summary.totalReturns)}</strong></div>
          </div>

          <div className="split">
            <form className="cash-form" onSubmit={pay}>
              <h2>Ödeme Yap</h2>
              <input name="amount" type="number" min="0.01" step="0.01" placeholder="Tutar" required />
              <select name="paymentMethod" defaultValue="Cash">
                <option value="Cash">Nakit</option>
                <option value="BankTransfer">Havale</option>
                <option value="Card">Kart</option>
                <option value="Other">Diğer</option>
              </select>
              <input name="paymentDate" type="date" />
              <input name="referenceNumber" placeholder="Referans no" />
              <input name="description" placeholder="Açıklama" />
              <button className="primary-button" type="submit" disabled={supplierPayment.isPending}>{supplierPayment.isPending ? 'Kaydediliyor...' : 'Ödeme Kaydet'}</button>
            </form>
            <div className="data-table">
              <div className="data-head supplier-tx-cols"><span>Tarih</span><span>Tür</span><span>Borç</span><span>Alacak</span><span>Bakiye</span></div>
              {detail.data.transactions.map((tx) => (
                <div className="data-row supplier-tx-cols" key={tx.id}>
                  <span>{new Date(tx.createdAt).toLocaleDateString('tr-TR')}</span>
                  <strong>{tx.transactionType}</strong>
                  <span>{money(tx.debit)}</span>
                  <span>{money(tx.credit)}</span>
                  <span>{money(tx.balanceAfter)}</span>
                </div>
              ))}
            </div>
          </div>
        </section>
      )}
    </section>
  );
}
