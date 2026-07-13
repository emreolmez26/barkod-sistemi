import { useRef, useState, type FormEvent } from 'react';
import { getApiErrorMessage } from '../api/client';
import { useCreateCustomer, useCustomer, useCustomerCollection, useCustomers, useUpdateCustomer } from '../features/customers/queries';
import { money } from '../utils/money';
import type { CustomerCollectionMethod, CustomerType } from '../types/api';

export function CustomersPage() {
  const [search, setSearch] = useState('');
  const [selectedId, setSelectedId] = useState<number>();
  const [message, setMessage] = useState('');
  const customers = useCustomers(search);
  const detail = useCustomer(selectedId);
  const createCustomer = useCreateCustomer();
  const updateCustomer = useUpdateCustomer();
  const collection = useCustomerCollection();
  const collectionRequestKey = useRef<string | null>(null);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setMessage('');
    const form = new FormData(event.currentTarget);
    try {
      await createCustomer.mutateAsync({
        code: String(form.get('code')),
        name: String(form.get('name')),
        customerType: String(form.get('customerType')) as CustomerType,
        phone: String(form.get('phone') || ''),
        email: String(form.get('email') || ''),
        taxOffice: String(form.get('taxOffice') || ''),
        taxNumber: String(form.get('taxNumber') || ''),
        address: String(form.get('address') || ''),
        notes: String(form.get('notes') || ''),
        creditLimit: form.get('creditLimit') ? Number(form.get('creditLimit')) : null,
      });
      event.currentTarget.reset();
      setMessage('Müşteri eklendi.');
    } catch (error) {
      setMessage(getApiErrorMessage(error, 'Müşteri kaydedilemedi.'));
    }
  }

  async function toggleActive(id: number) {
    const customer = customers.data?.items.find((item) => item.id === id);
    if (!customer) return;
    try {
      await updateCustomer.mutateAsync({
        id,
        payload: {
          code: customer.code,
          name: customer.name,
          customerType: customer.customerType,
          phone: customer.phone,
          email: customer.email,
          taxOffice: customer.taxOffice,
          taxNumber: customer.taxNumber,
          address: customer.address,
          notes: customer.notes,
          creditLimit: customer.creditLimit,
          isActive: !customer.isActive,
        },
      });
      setMessage(!customer.isActive ? 'Müşteri aktif yapıldı.' : 'Müşteri pasif yapıldı.');
    } catch (error) {
      setMessage(getApiErrorMessage(error, 'Müşteri güncellenemedi.'));
    }
  }

  async function collect(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!selectedId) return;
    setMessage('');
    const form = new FormData(event.currentTarget);
    try {
      collectionRequestKey.current ??= crypto.randomUUID();
      await collection.mutateAsync({
        customerId: selectedId,
        payload: {
          amount: Number(form.get('amount')),
          paymentMethod: String(form.get('paymentMethod')) as CustomerCollectionMethod,
          collectionDate: String(form.get('collectionDate') || '') || null,
          referenceNumber: String(form.get('referenceNumber') || ''),
          description: String(form.get('description') || ''),
          idempotencyKey: collectionRequestKey.current,
        },
      });
      collectionRequestKey.current = null;
      event.currentTarget.reset();
      setMessage('Tahsilat kaydedildi.');
    } catch (error) {
      setMessage(getApiErrorMessage(error, 'Tahsilat kaydedilemedi.'));
    }
  }

  return (
    <section className="page-stack">
      <h1>Müşteriler</h1>
      {message && <p className="notice">{message}</p>}

      <form className="inline-form" onSubmit={submit}>
        <input name="code" placeholder="Kod" required />
        <input name="name" placeholder="Müşteri adı" required />
        <select name="customerType" defaultValue="Individual">
          <option value="Individual">Bireysel</option>
          <option value="Corporate">Kurumsal</option>
        </select>
        <input name="phone" placeholder="Telefon" />
        <input name="email" placeholder="E-posta" />
        <input name="taxOffice" placeholder="Vergi dairesi" />
        <input name="taxNumber" placeholder="Vergi no" />
        <input name="creditLimit" type="number" min="0" step="0.01" placeholder="Kredi limiti" />
        <input name="address" placeholder="Adres" />
        <input name="notes" placeholder="Not" />
        <button className="primary-button" type="submit">Ekle</button>
      </form>

      <input className="search-input" value={search} onChange={(event) => setSearch(event.target.value)} placeholder="İsim, kod veya telefon ara" />

      <div className="data-table">
        <div className="data-head customer-cols"><span>Kod</span><span>Müşteri</span><span>Telefon</span><span>Bakiye</span><span>Limit</span><span>Durum</span><span>İşlemler</span></div>
        {customers.data?.items.map((customer) => (
          <div className="data-row customer-cols" key={customer.id}>
            <strong>{customer.code}</strong>
            <span>{customer.name}</span>
            <span>{customer.phone || '-'}</span>
            <span>{money(customer.currentBalance)}</span>
            <span>{customer.creditLimit == null ? 'Limitsiz' : money(customer.creditLimit)}</span>
            <span>{customer.isActive ? 'Aktif' : 'Pasif'}</span>
            <span className="row-actions">
              <button className="ghost-button" type="button" onClick={() => setSelectedId(customer.id)}>Detay</button>
              <button className="ghost-button" type="button" onClick={() => toggleActive(customer.id)}>{customer.isActive ? 'Pasif' : 'Aktif'}</button>
            </span>
          </div>
        ))}
      </div>

      {detail.data && (
        <section className="detail-panel">
          <h2>{detail.data.customer.name}</h2>
          <div className="metric-grid">
            <div className="metric"><span>Güncel Borç</span><strong>{money(detail.data.summary.currentBalance)}</strong></div>
            <div className="metric"><span>Toplam Satış</span><strong>{money(detail.data.summary.totalSales)}</strong></div>
            <div className="metric"><span>Cari Satış</span><strong>{money(detail.data.summary.totalCreditSales)}</strong></div>
            <div className="metric"><span>Tahsilat</span><strong>{money(detail.data.summary.totalCollections)}</strong></div>
            <div className="metric"><span>İade</span><strong>{money(detail.data.summary.totalRefunds)}</strong></div>
            <div className="metric"><span>Vadesi Geçmiş</span><strong>{money(detail.data.summary.overdueBalance)}</strong></div>
          </div>

          <div className="split">
            <form className="cash-form" onSubmit={collect}>
              <h2>Tahsilat Al</h2>
              <input name="amount" type="number" min="0.01" step="0.01" max={detail.data.summary.currentBalance} placeholder="Tutar" required />
              <select name="paymentMethod" defaultValue="Cash">
                <option value="Cash">Nakit</option>
                <option value="BankTransfer">Havale</option>
                <option value="Card">Kart</option>
                <option value="Other">Diğer</option>
              </select>
              <input name="collectionDate" type="date" />
              <input name="referenceNumber" placeholder="Referans no" />
              <input name="description" placeholder="Açıklama" />
              <button className="primary-button" type="submit" disabled={collection.isPending}>{collection.isPending ? 'Kaydediliyor...' : 'Tahsilat Kaydet'}</button>
            </form>

            <div className="data-table">
              <div className="data-head customer-tx-cols"><span>Tarih</span><span>Tür</span><span>Borç</span><span>Alacak</span><span>Bakiye</span><span>Vade</span></div>
              {detail.data.transactions.map((tx) => (
                <div className="data-row customer-tx-cols" key={tx.id}>
                  <span>{new Date(tx.createdAt).toLocaleDateString('tr-TR')}</span>
                  <strong>{tx.transactionType}</strong>
                  <span>{money(tx.debit)}</span>
                  <span>{money(tx.credit)}</span>
                  <span>{money(tx.balanceAfter)}</span>
                  <span>{tx.dueDate ? new Date(tx.dueDate).toLocaleDateString('tr-TR') : '-'}</span>
                </div>
              ))}
            </div>
          </div>
        </section>
      )}
    </section>
  );
}
