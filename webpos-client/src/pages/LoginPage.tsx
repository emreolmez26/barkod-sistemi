import { useState, type FormEvent } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { ScanBarcode } from 'lucide-react';
import { authApi } from '../api/endpoints';
import { storeSession } from '../features/auth/authStore';

export function LoginPage() {
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const [email, setEmail] = useState('admin@webpos.local');
  const [password, setPassword] = useState('Admin123!');
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);

  async function submit(event: FormEvent) {
    event.preventDefault();
    setLoading(true);
    setError('');
    try {
      const result = await authApi.login(email, password);
      storeSession(result.token, result.user, result.expiresAt);
      const returnUrl = searchParams.get('returnUrl');
      navigate(returnUrl?.startsWith('/') ? returnUrl : '/');
    } catch {
      setError('Giriş başarısız. API çalışıyor mu ve bilgiler doğru mu kontrol edin.');
    } finally {
      setLoading(false);
    }
  }

  return (
    <main className="login-page">
      <form className="login-panel" onSubmit={submit}>
        <ScanBarcode size={36} />
        <h1>WebPos</h1>
        {searchParams.get('reason') === 'session-expired' && <p className="notice">Oturum süresi doldu. Lütfen tekrar giriş yapın.</p>}
        <label>
          E-posta
          <input value={email} onChange={(e) => setEmail(e.target.value)} />
        </label>
        <label>
          Şifre
          <input value={password} onChange={(e) => setPassword(e.target.value)} type="password" />
        </label>
        {error && <p className="error">{error}</p>}
        <button className="primary-button" disabled={loading} type="submit">
          {loading ? 'Giriş yapılıyor' : 'Giriş Yap'}
        </button>
      </form>
    </main>
  );
}
