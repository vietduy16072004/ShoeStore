import { useEffect, useState } from 'react';
import { ReceiptText, Search, ShoppingBag, ShoppingCart } from 'lucide-react';
import { Link } from 'react-router-dom';
import { getAuthUser } from '../../utils/authStorage';
import HeaderAuthActions from './HeaderAuthActions';
import ProductSearchModal from './ProductSearchModal';

const CatalogHeader = () => {
  const [user, setUser] = useState(() => getAuthUser());
  const [searchOpen, setSearchOpen] = useState(false);

  useEffect(() => {
    const syncUser = () => setUser(getAuthUser());

    window.addEventListener('auth-change', syncUser);
    window.addEventListener('storage', syncUser);

    return () => {
      window.removeEventListener('auth-change', syncUser);
      window.removeEventListener('storage', syncUser);
    };
  }, []);

  return (
    <header className="border-b border-slate-200 bg-white">
      <div className="mx-auto flex max-w-7xl flex-wrap items-center justify-between gap-3 px-4 py-4 sm:px-6 lg:flex-nowrap lg:px-8">
        <Link to="/" className="flex items-center gap-3 rounded-lg transition hover:opacity-80" aria-label="Về trang chủ">
          <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-slate-950 text-white">
            <ShoppingBag className="h-5 w-5" />
          </div>
          <div>
            <p className="text-xs font-semibold uppercase tracking-wide text-slate-500">Cửa hàng bán giày</p>
            <h1 className="text-xl font-bold">Shoe Store</h1>
          </div>
        </Link>

        <button
          type="button"
          onClick={() => setSearchOpen(true)}
          className="order-3 flex h-11 w-full min-w-0 items-center gap-3 rounded-lg border border-slate-300 bg-white px-4 text-left text-sm font-semibold text-slate-400 transition hover:border-slate-950 hover:text-slate-600 lg:order-none lg:mx-3 lg:max-w-md lg:flex-1"
        >
          <Search className="h-5 w-5 shrink-0" />
          <span className="truncate">Tìm kiếm sản phẩm</span>
        </button>

        <div className="flex items-center gap-2 sm:gap-3">
          {user?.token && (
            <>
              <Link
                to="/orders"
                className="hidden h-10 items-center gap-2 rounded-lg border border-slate-300 px-3 text-sm font-bold text-slate-700 transition hover:border-slate-950 hover:text-slate-950 sm:flex"
              >
                <ReceiptText className="h-4 w-4" />
                Lịch sử đơn hàng
              </Link>
              <Link
                to="/cart"
                className="flex h-10 items-center gap-2 rounded-lg border border-slate-300 px-3 text-sm font-bold text-slate-700 transition hover:border-slate-950 hover:text-slate-950"
              >
                <ShoppingCart className="h-4 w-4" />
                Giỏ hàng
              </Link>
            </>
          )}
          <HeaderAuthActions />
        </div>
      </div>

      {searchOpen && <ProductSearchModal onClose={() => setSearchOpen(false)} />}
    </header>
  );
};

export default CatalogHeader;
