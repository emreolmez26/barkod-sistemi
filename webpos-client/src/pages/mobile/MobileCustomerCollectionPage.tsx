import { useState, type FormEvent } from 'react';
import { Search, UserRoundCheck } from 'lucide-react';
import { customerApi } from '../../api/endpoints';
import { currency } from '../../features/mobile/format';
import { useMobileConnection } from '../../layouts/MobileLayout';
import type { Customer, CustomerCollectionMethod } from '../../types/api';

export function MobileCustomerCollectionPage() {
  const { isOnline } = useMobileConnection();
  const [search, setSearch] = useState('');
  const [customers, setCustomers] = useState<Customer[]>([]);
  const [selected, setSelected] = useState<Customer | null>(null);
  const [message, setMessage] = useState('');
  const [busy, setBusy] = useState(false);

  async function findCustomers(event: FormEvent) {
    event.preventDefault();
    if (!isOnline) return;
    setBusy(true);
    try {
      const result = await customerApi.active(search);
      setCustomers(result);
      setMessage(result.length ? '' : 'Müşteri bulunamadı.');
    } catch { setMessage('Müşteriler alınamadı.'); }
    finally { setBusy(false); }
  }

  async function collect(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!selected) return;
    const form = new FormData(event.currentTarget);
    setBusy(true);
    try {
      const amount = Number(form.get('amount'));
      const method = String(form.get('paymentMethod')) as CustomerCollectionMethod;
      await customerApi.collection(selected.id, { paymentMethod: method, amount, description: String(form.get('description') || '') });
      setMessage(`${selected.name} için ${currency(amount)} tahsilat kaydedildi.`);
      setSelected(null);
      setCustomers([]);
      event.currentTarget.reset();
    } catch { setMessage('Tahsilat kaydedilemedi. Nakit işlemde açık kasa gerektiğini kontrol edin.'); }
    finally { setBusy(false); }
  }

  return (
    <section className="mobile-page">
      <div className="mobile-page-title"><span>Müşteri Tahsilat</span><h1>Müşteri ara</h1></div>
      <form className="mobile-search-form" onSubmit={findCustomers}><input value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Ad, telefon veya kod" /><button className="mobile-secondary-button" type="submit" disabled={!isOnline || busy}><Search /> Ara</button></form>
      {customers.length > 0 && !selected && <div className="mobile-customer-list">{customers.map((customer) => <button key={customer.id} type="button" onClick={() => setSelected(customer)}><div><strong>{customer.name}</strong><span>{customer.code} · {customer.phone || 'Telefon yok'}</span></div><b>{currency(customer.currentBalance)}</b></button>)}</div>}
      {message && <div className="mobile-feedback">{message}</div>}
      {selected && <form className="mobile-operation-form" onSubmit={collect}>
        <div className="mobile-result-heading"><UserRoundCheck /><div><h2>{selected.name}</h2><span>Güncel borç: {currency(selected.currentBalance)}</span></div></div>
        <label>Tahsilat tutarı<input name="amount" type="number" inputMode="decimal" min="0.01" max={selected.currentBalance} step="0.01" required /></label>
        <label>Ödeme yöntemi<select name="paymentMethod" defaultValue="Cash"><option value="Cash">Nakit</option><option value="BankTransfer">Banka Transferi</option><option value="Card">Kart</option><option value="Other">Diğer</option></select></label>
        <label>Açıklama<textarea name="description" rows={3} /></label>
        <button className="mobile-primary-button" type="submit" disabled={!isOnline || busy}>{busy ? 'Kaydediliyor...' : 'Tahsilatı Kaydet'}</button>
      </form>}
    </section>
  );
}
