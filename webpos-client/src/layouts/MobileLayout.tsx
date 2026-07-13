import { useCallback, useEffect, useState } from 'react';
import { ArrowLeft, Gauge, Home, LogOut, ScanBarcode, Wifi, WifiOff } from 'lucide-react';
import { NavLink, Outlet, useLocation, useNavigate, useOutletContext } from 'react-router-dom';
import { healthApi } from '../api/endpoints';
import { clearSession, getStoredUser } from '../features/auth/authStore';
import { hasMobilePermission } from '../features/mobile/permissions';

type MobileOutletContext = { isOnline: boolean; refreshConnection: () => Promise<void> };

export function useMobileConnection() {
  return useOutletContext<MobileOutletContext>();
}

export function MobileLayout() {
  const navigate = useNavigate();
  const location = useLocation();
  const user = getStoredUser();
  const [isOnline, setIsOnline] = useState(navigator.onLine);

  const refreshConnection = useCallback(async () => {
    if (!navigator.onLine) {
      setIsOnline(false);
      return;
    }
    try {
      setIsOnline((await healthApi.ready()) === 'Ready');
    } catch {
      setIsOnline(false);
    }
  }, []);

  useEffect(() => {
    void refreshConnection();
    const timer = window.setInterval(refreshConnection, 10000);
    window.addEventListener('online', refreshConnection);
    window.addEventListener('offline', refreshConnection);
    return () => {
      window.clearInterval(timer);
      window.removeEventListener('online', refreshConnection);
      window.removeEventListener('offline', refreshConnection);
    };
  }, [refreshConnection]);

  function logout() {
    clearSession();
    navigate('/login?returnUrl=/mobile');
  }

  const canDashboard = hasMobilePermission(user?.role, 'CanUseMobileDashboard');
  return (
    <div className="mobile-shell">
      <header className="mobile-header">
        {location.pathname !== '/mobile' ? (
          <button className="mobile-icon-button" type="button" title="Geri" onClick={() => navigate(-1)}><ArrowLeft /></button>
        ) : <div className="mobile-icon-spacer" />}
        <div className="mobile-brand"><strong>WebPos</strong><span>{user?.fullName}</span></div>
        <div className={`connection-badge ${isOnline ? 'online' : 'offline'}`}>
          {isOnline ? <Wifi size={16} /> : <WifiOff size={16} />}
          <span>{isOnline ? 'Online' : 'Bağlantı Yok'}</span>
        </div>
        <button className="mobile-icon-button" type="button" title="Çıkış" onClick={logout}><LogOut /></button>
      </header>

      {!isOnline && <div className="offline-banner">Bağlantı yok. Bu işlem çevrimdışı yapılamaz.</div>}
      <main className="mobile-main"><Outlet context={{ isOnline, refreshConnection }} /></main>

      <nav className="mobile-bottom-nav" aria-label="Mobil navigasyon">
        <NavLink to="/mobile" end><Home /><span>Ana Sayfa</span></NavLink>
        <NavLink to="/mobile/product-lookup"><ScanBarcode /><span>Sorgula</span></NavLink>
        {canDashboard && <NavLink to="/mobile/dashboard"><Gauge /><span>Özet</span></NavLink>}
      </nav>
    </div>
  );
}
