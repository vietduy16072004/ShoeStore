import { useEffect, useRef, useState } from 'react';
import { ChevronDown, LogOut, UserRound } from 'lucide-react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { clearAuthSession, getAuthUser } from '../../utils/authStorage';

const HeaderAuthActions = () => {
  const navigate = useNavigate();
  const location = useLocation();
  const menuRef = useRef(null);
  const [user, setUser] = useState(() => getAuthUser());
  const [open, setOpen] = useState(false);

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
        setOpen(false);
      }
    };

    document.addEventListener('mousedown', closeMenu);
    return () => document.removeEventListener('mousedown', closeMenu);
  }, []);

  const handleLogout = () => {
    clearAuthSession();
    setOpen(false);
    navigate('/');
  };

  if (!user) {
    return (
      <div className="flex items-center gap-2">
        <Link
          to="/login"
          className="flex h-10 items-center rounded-lg border border-slate-300 px-4 text-sm font-bold text-slate-700 transition hover:border-slate-950 hover:text-slate-950"
        >
          Đăng nhập
        </Link>
        <Link
          to="/register"
          className="flex h-10 items-center rounded-lg bg-slate-950 px-4 text-sm font-bold text-white transition hover:bg-slate-800"
        >
          Đăng ký
        </Link>
      </div>
    );
  }

  return (
    <div ref={menuRef} className="relative">
      <button
        type="button"
        onClick={() => setOpen((current) => !current)}
        className="flex h-11 items-center gap-2 rounded-lg border border-slate-300 bg-white px-3 text-sm font-bold text-slate-800 transition hover:border-slate-950"
        aria-expanded={open}
        aria-haspopup="menu"
      >
        <span className="flex h-8 w-8 items-center justify-center rounded-lg bg-slate-950 text-white">
          <UserRound className="h-4 w-4" />
        </span>
        <span className="hidden max-w-36 truncate sm:inline">{user.fullname}</span>
        <ChevronDown className={`h-4 w-4 transition ${open ? 'rotate-180' : ''}`} />
      </button>

      {open && (
        <div
          className="absolute right-0 top-12 z-50 w-56 overflow-hidden rounded-lg border border-slate-200 bg-white py-2 shadow-xl"
          role="menu"
        >
          <button
            type="button"
            onClick={() => {
              setOpen(false);
              navigate('/profile', { state: { returnTo: `${location.pathname}${location.search}` } });
            }}
            className="flex w-full items-center gap-2 px-4 py-2.5 text-left text-sm font-medium text-slate-700 transition hover:bg-slate-50 hover:text-slate-950"
            role="menuitem"
          >
            <UserRound className="h-4 w-4" />
            Thông tin cá nhân
          </button>
          <button
            type="button"
            onClick={handleLogout}
            className="flex w-full items-center gap-2 px-4 py-2.5 text-left text-sm font-medium text-red-700 transition hover:bg-red-50"
            role="menuitem"
          >
            <LogOut className="h-4 w-4" />
            Đăng xuất
          </button>
        </div>
      )}
    </div>
  );
};

export default HeaderAuthActions;
