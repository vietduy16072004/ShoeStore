import {
  BadgePercent,
  Boxes,
  ChevronDown,
  Headphones,
  LayoutDashboard,
  Layers,
  LogOut,
  MessageSquareText,
  Package,
  Palette,
  ReceiptText,
  Ruler,
  ShieldCheck,
  Tags,
  TicketPercent,
  Truck,
  Undo2,
  UserRound,
  Users,
  Wrench,
} from 'lucide-react';
import { useEffect, useMemo, useRef, useState } from 'react';
import { Link, NavLink, Navigate, Outlet, useLocation, useNavigate } from 'react-router-dom';
import {
  ADMIN_PERMISSIONS,
  getDefaultAdminPath,
  hasAdminPermission,
  isCustomerRole,
} from '../../utils/adminPermissions';
import { clearAuthSession, getAuthUser } from '../../utils/authStorage';
import AdminChatNotifier from './AdminChatNotifier';

const navItems = [
  { label: 'Dashboard', to: '/admin/dashboard', icon: LayoutDashboard, permission: ADMIN_PERMISSIONS.VIEW_REPORT },
  { label: 'Hỗ trợ chat', to: '/admin/chats', icon: Headphones, permission: ADMIN_PERMISSIONS.MANAGE_CHAT },
  { label: 'Quản lý bình luận', to: '/admin/comments', icon: MessageSquareText, permission: ADMIN_PERMISSIONS.MANAGE_CHAT },
  { label: 'Sản phẩm', to: '/admin/products', icon: Package, permission: ADMIN_PERMISSIONS.MANAGE_PRODUCT },
  { label: 'Thương hiệu', to: '/admin/brands', icon: Tags, permission: ADMIN_PERMISSIONS.MANAGE_PRODUCT },
  { label: 'Loại giày', to: '/admin/categories', icon: Layers, permission: ADMIN_PERMISSIONS.MANAGE_PRODUCT },
  { label: 'Kích thước giày', to: '/admin/sizes', icon: Ruler, permission: ADMIN_PERMISSIONS.MANAGE_PRODUCT },
  { label: 'Màu giày', to: '/admin/variants', icon: Palette, permission: ADMIN_PERMISSIONS.MANAGE_PRODUCT },
  { label: 'Sự kiện giảm giá', to: '/admin/discount-events', icon: BadgePercent, permission: ADMIN_PERMISSIONS.MANAGE_DISCOUNT },
  { label: 'Voucher', to: '/admin/vouchers', icon: TicketPercent, permission: ADMIN_PERMISSIONS.MANAGE_DISCOUNT },
  { label: 'Tổng đơn hàng', to: '/admin/orders', icon: ReceiptText, permission: ADMIN_PERMISSIONS.MANAGE_ORDER },
  { label: 'Quản lý vận đơn', to: '/admin/shipments', icon: Truck, permission: ADMIN_PERMISSIONS.MANAGE_ORDER },
  { label: 'Quản lý trả hàng', to: '/admin/returns', icon: Undo2, permission: ADMIN_PERMISSIONS.MANAGE_ORDER },
  { label: 'Quản lý bảo hành', to: '/admin/warranties', icon: Wrench, permission: ADMIN_PERMISSIONS.MANAGE_ORDER },
  { label: 'Quản lý User', to: '/admin/users', icon: Users, permission: ADMIN_PERMISSIONS.MANAGE_USER },
  { label: 'Quản lý phân quyền', to: '/admin/roles', icon: ShieldCheck, permission: ADMIN_PERMISSIONS.MANAGE_ROLE },
];

const AdminLayout = () => {
  const navigate = useNavigate();
  const location = useLocation();
  const menuRef = useRef(null);
  const [user, setUser] = useState(() => getAuthUser());
  const [accountOpen, setAccountOpen] = useState(false);
  const visibleNavItems = useMemo(
    () => navItems.filter((item) => hasAdminPermission(user, item.permission)),
    [user],
  );
  const defaultAdminPath = getDefaultAdminPath(user);

  useEffect(() => {
    const syncUser = () => setUser(getAuthUser());

    window.addEventListener('auth-change', syncUser);
    window.addEventListener('storage', syncUser);

    return () => {
      window.removeEventListener('auth-change', syncUser);
      window.removeEventListener('storage', syncUser);
    };
  }, []);

  useEffect(() => {
    const closeMenu = (event) => {
      if (menuRef.current && !menuRef.current.contains(event.target)) {
        setAccountOpen(false);
      }
    };

    document.addEventListener('mousedown', closeMenu);
    return () => document.removeEventListener('mousedown', closeMenu);
  }, []);

  if (!user?.token) return <Navigate to="/login" replace />;
  if (isCustomerRole(user.role)) return <Navigate to="/" replace />;

  const accountName = user.fullname || user.username || 'Admin';

  const handleLogout = () => {
    clearAuthSession();
    setAccountOpen(false);
    navigate('/login');
  };

  const handleProfile = () => {
    setAccountOpen(false);
    navigate('/profile', { state: { returnTo: `${location.pathname}${location.search}` } });
  };

  return (
    <div className="min-h-screen bg-slate-100 text-slate-950">
      <aside className="fixed inset-y-0 left-0 z-40 flex w-64 flex-col bg-slate-950 text-white">
        <Link to={defaultAdminPath} className="flex h-16 items-center gap-3 bg-slate-900 px-5 text-lg font-black">
          <Boxes className="h-6 w-6" />
          Shoe Store
        </Link>

        <nav className="flex-1 space-y-1 overflow-y-auto px-3 py-4">
          {visibleNavItems.map((item) => {
            const Icon = item.icon;

            return (
              <NavLink
                key={item.label}
                to={item.to}
                className={({ isActive }) =>
                  `flex items-center gap-3 rounded-lg px-3 py-2.5 text-sm font-semibold transition ${
                    isActive ? 'bg-slate-700 text-white' : 'text-slate-300 hover:bg-slate-800 hover:text-white'
                  }`
                }
              >
                <Icon className="h-4 w-4 shrink-0" />
                <span className="truncate">{item.label}</span>
              </NavLink>
            );
          })}
        </nav>

        <div ref={menuRef} className="relative border-t border-slate-800 p-4">
          {accountOpen && (
            <div className="absolute bottom-full left-4 right-4 mb-3 overflow-hidden rounded-xl border border-slate-700 bg-slate-900 py-2 shadow-2xl" role="menu">
              <button
                type="button"
                onClick={handleProfile}
                className="flex w-full items-center gap-3 px-4 py-3 text-left text-sm font-semibold text-slate-200 transition hover:bg-slate-800 hover:text-white"
                role="menuitem"
              >
                <UserRound className="h-4 w-4" />
                Thông tin tài khoản
              </button>
              <button
                type="button"
                onClick={handleLogout}
                className="flex w-full items-center gap-3 px-4 py-3 text-left text-sm font-bold text-red-300 transition hover:bg-red-950 hover:text-red-100"
                role="menuitem"
              >
                <LogOut className="h-4 w-4" />
                Đăng xuất
              </button>
            </div>
          )}

          <button
            type="button"
            onClick={() => setAccountOpen((current) => !current)}
            className="flex w-full items-center gap-3 rounded-xl border border-slate-800 bg-slate-950 p-3 text-left transition hover:border-slate-700 hover:bg-slate-900"
            aria-expanded={accountOpen}
            aria-haspopup="menu"
          >
            <span className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-white text-slate-950">
              <UserRound className="h-5 w-5" />
            </span>
            <span className="min-w-0 flex-1">
              <span className="block truncate text-sm font-black text-white">{accountName}</span>
              <span className="block truncate text-xs font-semibold text-slate-400">{user.role}</span>
            </span>
            <ChevronDown className={`h-4 w-4 shrink-0 text-slate-400 transition ${accountOpen ? 'rotate-180' : ''}`} />
          </button>
        </div>
      </aside>

      <main className="ml-64 min-h-screen p-6">
        {hasAdminPermission(user, ADMIN_PERMISSIONS.MANAGE_CHAT) && <AdminChatNotifier />}
        <Outlet />
      </main>
    </div>
  );
};

export default AdminLayout;
