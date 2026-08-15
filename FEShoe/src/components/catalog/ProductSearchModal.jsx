import { Search, ShoppingBag, X } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import { createPortal } from 'react-dom';
import { Link } from 'react-router-dom';
import { getCatalogProducts } from '../../api/catalogApi';
import { normalizeProduct } from '../../utils/catalogMapper';
import { formatCurrency } from '../../utils/formatCurrency';

const SEARCH_PAGE_SIZE = 8;

const ProductSearchModal = ({ onClose }) => {
  const inputRef = useRef(null);
  const [query, setQuery] = useState('');
  const [products, setProducts] = useState([]);
  const [totalItems, setTotalItems] = useState(0);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';
    inputRef.current?.focus();

    const handleKeyDown = (event) => {
      if (event.key === 'Escape') onClose();
    };
    window.addEventListener('keydown', handleKeyDown);

    return () => {
      document.body.style.overflow = previousOverflow;
      window.removeEventListener('keydown', handleKeyDown);
    };
  }, [onClose]);

  useEffect(() => {
    let ignore = false;
    const timer = window.setTimeout(async () => {
      setLoading(true);
      setError('');

      try {
        const result = await getCatalogProducts({
          search: query,
          brandId: '',
          categoryId: '',
          minPrice: '',
          maxPrice: '',
          page: 1,
          pageSize: SEARCH_PAGE_SIZE,
        });

        if (!ignore) {
          setProducts((result.items || []).map(normalizeProduct));
          setTotalItems(Number(result.totalItems || 0));
        }
      } catch (searchError) {
        if (!ignore) {
          setProducts([]);
          setTotalItems(0);
          setError(searchError.message || 'Không thể tìm kiếm sản phẩm.');
        }
      } finally {
        if (!ignore) setLoading(false);
      }
    }, 250);

    return () => {
      ignore = true;
      window.clearTimeout(timer);
    };
  }, [query]);

  return createPortal(
    <div className="fixed inset-0 z-[100] overflow-y-auto bg-white" role="dialog" aria-modal="true" aria-label="Tìm kiếm sản phẩm">
      <div className="mx-auto min-h-full max-w-[1600px] px-4 py-6 sm:px-8 lg:px-12 lg:py-10">
        <div className="flex items-center gap-3">
          <label className="relative flex h-16 min-w-0 flex-1 items-center rounded-lg border-2 border-slate-950 bg-white sm:h-[72px]">
            <Search className="pointer-events-none absolute left-4 h-6 w-6 text-slate-500 sm:left-6" />
            <span className="sr-only">Tìm kiếm sản phẩm</span>
            <input
              ref={inputRef}
              value={query}
              onChange={(event) => setQuery(event.target.value)}
              className="h-full w-full bg-transparent pl-12 pr-20 text-lg font-semibold text-slate-950 outline-none placeholder:text-slate-400 sm:pl-16 sm:pr-28 sm:text-xl"
              placeholder="Tìm tên sản phẩm"
            />
            {query && (
              <button
                type="button"
                onClick={() => {
                  setQuery('');
                  inputRef.current?.focus();
                }}
                className="absolute right-4 text-sm font-bold text-slate-500 transition hover:text-slate-950 sm:right-6 sm:text-base"
              >
                Clear
              </button>
            )}
          </label>
          <button
            type="button"
            onClick={onClose}
            className="flex h-12 w-12 shrink-0 items-center justify-center text-slate-700 transition hover:text-slate-950 sm:h-16 sm:w-16"
            aria-label="Đóng tìm kiếm"
          >
            <X className="h-8 w-8" />
          </button>
        </div>

        <div className="mt-10 sm:mt-12">
          <div className="mb-7 flex flex-wrap items-end justify-between gap-3 border-b border-slate-200 pb-4">
            <h2 className="text-3xl font-black uppercase sm:text-4xl">Sản phẩm</h2>
            {!loading && <p className="text-sm font-bold text-slate-500">{totalItems} kết quả</p>}
          </div>

          {error && (
            <div className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm font-semibold text-red-700">{error}</div>
          )}

          {loading ? (
            <div className="flex gap-5 overflow-hidden">
              {Array.from({ length: 4 }).map((_, index) => (
                <div key={index} className="h-80 w-64 shrink-0 animate-pulse rounded-lg bg-slate-100" />
              ))}
            </div>
          ) : products.length ? (
            <div className="flex gap-5 overflow-x-auto pb-5">
              {products.map((product) => (
                <Link
                  key={product.id}
                  to={`/products/${product.id}`}
                  onClick={onClose}
                  className="group w-[250px] shrink-0 focus:outline-none sm:w-[290px]"
                >
                  <div className="aspect-[4/3] overflow-hidden rounded-lg bg-slate-100">
                    {product.imageUrl ? (
                      <img
                        src={product.imageUrl}
                        alt={product.name}
                        className="h-full w-full object-cover transition duration-300 group-hover:scale-[1.03]"
                      />
                    ) : (
                      <div className="flex h-full items-center justify-center text-slate-300">
                        <ShoppingBag className="h-12 w-12" />
                      </div>
                    )}
                  </div>
                  <div className="pt-4">
                    <p className="flex gap-2 text-xs font-bold uppercase text-slate-500">
                      <span className="truncate">{product.brandName}</span>
                      <span>•</span>
                      <span className="truncate">{product.categoryName}</span>
                    </p>
                    <h3 className="mt-2 line-clamp-2 min-h-12 text-lg font-black underline decoration-slate-300 underline-offset-4 group-hover:decoration-slate-950">
                      {product.name}
                    </h3>
                    <p className="mt-3 text-lg font-black">{formatCurrency(product.finalPrice)}</p>
                  </div>
                </Link>
              ))}
            </div>
          ) : (
            <div className="rounded-lg border border-slate-200 bg-slate-50 px-6 py-14 text-center">
              <ShoppingBag className="mx-auto h-10 w-10 text-slate-300" />
              <p className="mt-3 font-bold text-slate-600">Không tìm thấy sản phẩm phù hợp.</p>
            </div>
          )}

          {query.trim() && totalItems > 0 && (
            <Link
              to={`/products?search=${encodeURIComponent(query.trim())}`}
              onClick={onClose}
              className="mt-7 inline-flex border-b-2 border-slate-950 pb-1 text-sm font-black uppercase text-slate-950"
            >
              Xem tất cả kết quả cho “{query.trim()}”
            </Link>
          )}
        </div>
      </div>
    </div>,
    document.body,
  );
};

export default ProductSearchModal;
