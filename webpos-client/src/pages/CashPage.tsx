import { useRef, useState, type FormEvent } from 'react';
import { useActiveCashSession, useCashMovement, useCashRegisters, useCloseCashSession, useOpenCashSession } from '../features/cash/queries';
import { money } from '../utils/money';
import { getApiErrorMessage } from '../api/client';

export function CashPage() {
  const registers = useCashRegisters();
  const active = useActiveCashSession();
  const openSession = useOpenCashSession();
  const closeSession = useCloseCashSession();
  const cashIn = useCashMovement('in');
  const cashOut = useCashMovement('out');
  const [message, setMessage] = useState('');
  const closeRequestKey = useRef<string | null>(null);
  const cashInRequestKey = useRef<string | null>(null);
  const cashOutRequestKey = useRef<string | null>(null);

  async function open(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    await openSession.mutateAsync({
      cashRegisterId: Number(form.get('cashRegisterId')),
      openingBalance: Number(form.get('openingBalance')),
    });
    event.currentTarget.reset();
    setMessage('Vardiya açıldı.');
  }

  async function movement(event: FormEvent<HTMLFormElement>, type: 'in' | 'out') {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    const payload = { amount: Number(form.get('amount')), description: String(form.get('description')) };
    const keyRef = type === 'in' ? cashInRequestKey : cashOutRequestKey;
    keyRef.current ??= crypto.randomUUID();
    await (type === 'in' ? cashIn : cashOut).mutateAsync({ ...payload, idempotencyKey: keyRef.current });
    keyRef.current = null;
    event.currentTarget.reset();
    setMessage(type === 'in' ? 'Nakit giriş kaydedildi.' : 'Nakit çıkış kaydedildi.');
  }

  async function close(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    closeRequestKey.current ??= crypto.randomUUID();
    await closeSession.mutateAsync({ countedCash: Number(form.get('countedCash')), idempotencyKey: closeRequestKey.current });
    closeRequestKey.current = null;
    event.currentTarget.reset();
    setMessage('Vardiya kapatıldı.');
  }

  const session = active.data;

  return (
    <section className="page-stack">
      <h1>Kasa</h1>
      {message && <p className="notice">{message}</p>}
      {(registers.isError || active.isError) && (
        <div className="notice error-notice">
          <span>{getApiErrorMessage(registers.error ?? active.error, 'Kasa bilgileri backend üzerinden alınamadı.')}</span>
          <button className="ghost-button" type="button" onClick={() => { registers.refetch(); active.refetch(); }}>Tekrar Dene</button>
        </div>
      )}

      {!session && !active.isLoading && (
        <form className="inline-form compact" onSubmit={open}>
          <select name="cashRegisterId" required>
            <option value="">Kasa seç</option>
            {registers.data?.map((register) => <option key={register.id} value={register.id}>{register.name}</option>)}
          </select>
          <input name="openingBalance" type="number" min="0" step="0.01" placeholder="Açılış bakiyesi" required />
          <button className="primary-button" type="submit" disabled={openSession.isPending}>{openSession.isPending ? 'Açılıyor...' : 'Vardiya Aç'}</button>
        </form>
      )}

      {session && (
        <>
          <div className="metric-grid">
            <div className="metric"><span>Açılış</span><strong>{money(session.openingBalance)}</strong></div>
            <div className="metric"><span>Nakit Satış</span><strong>{money(session.cashSales)}</strong></div>
            <div className="metric"><span>Nakit İade</span><strong>{money(session.cashRefunds)}</strong></div>
            <div className="metric"><span>Beklenen</span><strong>{money(session.expectedCash)}</strong></div>
          </div>
          <div className="metric-grid">
            <div className="metric"><span>Kasa</span><strong>{session.cashRegisterName}</strong></div>
            <div className="metric"><span>Açılış Zamanı</span><strong>{new Date(session.openedAt).toLocaleString('tr-TR')}</strong></div>
            <div className="metric"><span>Nakit Giriş</span><strong>{money(session.cashIn)}</strong></div>
            <div className="metric"><span>Nakit Çıkış</span><strong>{money(session.cashOut)}</strong></div>
          </div>

          <div className="split">
            <form className="cash-form" onSubmit={(event) => movement(event, 'in')}>
              <h2>Nakit Giriş</h2>
              <input name="amount" type="number" min="0.01" step="0.01" placeholder="Tutar" required />
              <input name="description" placeholder="Açıklama" required />
              <button className="primary-button" type="submit" disabled={cashIn.isPending}>{cashIn.isPending ? 'Kaydediliyor...' : 'Kaydet'}</button>
            </form>
            <form className="cash-form" onSubmit={(event) => movement(event, 'out')}>
              <h2>Nakit Çıkış</h2>
              <input name="amount" type="number" min="0.01" step="0.01" placeholder="Tutar" required />
              <input name="description" placeholder="Açıklama" required />
              <button className="danger-button" type="submit" disabled={cashOut.isPending}>{cashOut.isPending ? 'Kaydediliyor...' : 'Kaydet'}</button>
            </form>
          </div>

          <form className="inline-form compact" onSubmit={close}>
            <input name="countedCash" type="number" min="0" step="0.01" placeholder="Sayılan nakit" required />
            <button className="primary-button" type="submit" disabled={closeSession.isPending}>{closeSession.isPending ? 'Kapatılıyor...' : 'Vardiya Kapat'}</button>
          </form>

          <div className="data-table">
            <div className="data-head cash-cols"><span>Tarih</span><span>Tür</span><span>Açıklama</span><span>Tutar</span></div>
            {session.transactions.map((tx) => (
              <div className="data-row cash-cols" key={tx.id}>
                <span>{new Date(tx.createdAt).toLocaleString('tr-TR')}</span>
                <strong>{tx.type}</strong>
                <span>{tx.description}</span>
                <span>{money(tx.amount)}</span>
              </div>
            ))}
          </div>
        </>
      )}
    </section>
  );
}
