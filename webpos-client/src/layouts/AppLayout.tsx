import { NavLink, Outlet, useNavigate } from 'react-router-dom';
import { BarChart3, Boxes, CreditCard, LayoutDashboard, LogOut, PackagePlus, ScanBarcode, ShoppingCart, Tags, Truck, UserRound, Users, Wallet } from 'lucide-react';
import { clearSession, getStoredUser } from '../features/auth/authStore';

const items = [
  { to: '/', label: 'POS', icon: ScanBarcode },
  { to: '/dashboard', label: 'Dashboard', icon: LayoutDashboard },
  { to: '/products', label: 'Ürünler', icon: Boxes },
  { to: '/mobile/product-onboarding', label: 'Hızlı Kurulum', icon: PackagePlus },
  { to: '/categories', label: 'Kategoriler', icon: Tags },
  { to: '/customers', label: 'Müşteriler', icon: UserRound },
  { to: '/suppliers', label: 'Tedarikçiler', icon: Truck },
  { to: '/purchases', label: 'Alışlar', icon: ShoppingCart },
  { to: '/sales', label: 'Satışlar', icon: CreditCard },
  { to: '/cash', label: 'Kasa', icon: Wallet },
  { to: '/reports', label: 'Raporlar', icon: BarChart3 },
  { to: '/users', label: 'Kullanıcılar', icon: Users },
];

export function AppLayout() {
  const navigate = useNavigate();
  const user = getStoredUser();

  function logout() {
    clearSession();
    navigate('/login');
  }

  return (
    <div className="shell">
      <aside className="sidebar">
        <div className="brand">WebPos</div>
        <nav>
          {items.map((item) => {
            const Icon = item.icon;
            return (
              <NavLink key={item.to} to={item.to} className={({ isActive }) => `nav-item ${isActive ? 'active' : ''}`}>
                <Icon size={20} />
                <span>{item.label}</span>
              </NavLink>
            );
          })}
        </nav>
        <div className="user-box">
          <strong>{user?.fullName ?? 'Demo Kullanıcı'}</strong>
          <span>{user?.role ?? 'Admin'}</span>
          <button className="ghost-button" type="button" onClick={logout}>
            <LogOut size={18} />
            Çıkış
          </button>
        </div>
      </aside>
      <main className="main">
        <Outlet />
      </main>
    </div>
  );
}
