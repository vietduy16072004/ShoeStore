import { BellRing, ImageOff, MessageSquareText, Search } from 'lucide-react';
import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { getProducts } from '../../api/productApi';
import { getUnreadProductCommentSummary } from '../../api/productCommentApi';
import { buildAssetUrl } from '../../api/request';
import Toast from '../../components/toast/Toast';
import { formatCurrency } from '../../utils/formatCurrency';

const valueOf = (source, ...keys) => keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null && value !== '');

const normalizeProduct = (product) => ({
  id: valueOf(product, 'product_Id', 'Product_Id'),
  name: valueOf(product, 'product_Name', 'Product_Name') || 'Sản phẩm',
  brandName: valueOf(product, 'brand_Name', 'Brand_Name') || 'Thương hiệu',
  categoryName: valueOf(product, 'category_Name', 'Category_Name') || 'Loại giày',
  imageUrl: buildAssetUrl(valueOf(product, 'imageUrl', 'ImageUrl')),
  price: Number(valueOf(product, 'finalPrice', 'FinalPrice') || valueOf(product, 'price', 'Price') || 0),
  status: valueOf(product, 'status', 'Status') || '',
});

const normalizeUnreadSummary = (item) => ({
  productId: Number(valueOf(item, 'product_Id', 'Product_Id')),
  productName: valueOf(item, 'product_Name', 'Product_Name') || 'Sản phẩm',
  unreadCount: Number(valueOf(item, 'unreadCount', 'UnreadCount') || 0),
});

const ProductCommentPage = () => {
  const navigate = useNavigate();
  const [products, setProducts] = useState([]);
  const [filters, setFilters] = useState({ searchName: '', page: 1 });
  const [pagination, setPagination] = useState({ currentPage: 1, totalPages: 1, totalCount: 0 });
  const [loading, setLoading] = useState(true);
  const [unreadSummary, setUnreadSummary] = useState([]);
  const [toast, setToast] = useState({ message: '', type: 'error' });

  useEffect(() => {
    let ignore = false;

    const loadUnreadSummary = async () => {
      try {
        const data = await getUnreadProductCommentSummary();
        if (!ignore) setUnreadSummary((data || []).map(normalizeUnreadSummary));
      } catch (error) {
        if (!ignore) {
          setToast({ message: error.message || 'Không tải được thông báo bình luận mới.', type: 'error' });
        }
      }
    };

    loadUnreadSummary();
    const intervalId = window.setInterval(loadUnreadSummary, 30000);
    window.addEventListener('focus', loadUnreadSummary);

    return () => {
      ignore = true;
      window.clearInterval(intervalId);
      window.removeEventListener('focus', loadUnreadSummary);
    };
  }, []);

  useEffect(() => {
    let ignore = false;

    const loadProducts = async () => {
      setLoading(true);

      try {
        const data = await getProducts({ ...filters, brandId: '', categoryId: '', status: '' });
        if (ignore) return;

        const items = data.items || data.Items || [];
        setProducts(items.map(normalizeProduct));
        setPagination({
          currentPage: Number(data.currentPage || data.CurrentPage || filters.page),
          totalPages: Math.max(Number(data.totalPages || data.TotalPages || 1), 1),
          totalCount: Number(data.totalCount || data.TotalCount || 0),
        });
      } catch (error) {
        if (!ignore) {
          setProducts([]);
          setToast({ message: error.message || 'Không tải được danh sách sản phẩm.', type: 'error' });
        }
      } finally {
        if (!ignore) setLoading(false);
      }
    };

    loadProducts();

    return () => {
      ignore = true;
    };
  }, [filters]);

  const updateSearch = (value) => {
    setFilters((current) => ({ ...current, searchName: value, page: 1 }));
  };

  const unreadByProduct = new Map(unreadSummary.map((item) => [item.productId, item.unreadCount]));
  const totalUnread = unreadSummary.reduce((total, item) => total + item.unreadCount, 0);

  return (
    <section>
      <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: 'error' })} />

      <div className="mb-6 flex flex-col justify-between gap-4 lg:flex-row lg:items-center">
        <div>
          <p className="text-sm font-semibold uppercase tracking-wide text-slate-500">Quản trị nội dung</p>
          <h1 className="mt-1 text-3xl font-black">Quản lý bình luận</h1>
        </div>
      </div>

      {totalUnread > 0 && (
        <div className="mb-5 rounded-lg border border-amber-300 bg-amber-50 p-4 text-amber-950">
          <div className="flex items-start gap-3">
            <BellRing className="mt-0.5 h-5 w-5 shrink-0 text-amber-700" />
            <div>
              <p className="font-black">Có {totalUnread} bình luận mới cần xem</p>
              <div className="mt-2 flex flex-wrap gap-2">
                {unreadSummary.map((item) => (
                  <button
                    key={item.productId}
                    type="button"
                    onClick={() => navigate(`/admin/comments/${item.productId}`)}
                    className="rounded-lg border border-amber-300 bg-white px-3 py-1.5 text-sm font-bold transition hover:border-amber-600"
                  >
                    {item.productName}: {item.unreadCount} mới
                  </button>
                ))}
              </div>
            </div>
          </div>
        </div>
      )}

      <div className="mb-5 rounded-lg border border-slate-200 bg-white p-4">
        <label className="relative block max-w-2xl">
          <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
          <input
            value={filters.searchName}
            onChange={(event) => updateSearch(event.target.value)}
            className="h-11 w-full rounded-lg border border-slate-300 pl-10 pr-3 text-sm font-semibold outline-none transition focus:border-slate-950"
            placeholder="Tìm tên sản phẩm"
          />
        </label>
      </div>

      <div className="overflow-hidden rounded-lg border border-slate-200 bg-white shadow-sm">
        <table className="w-full min-w-[860px] text-left text-sm">
          <thead className="bg-slate-100 text-xs font-bold uppercase tracking-wide text-slate-600">
            <tr>
              <th className="px-4 py-3">Sản phẩm</th>
              <th className="px-4 py-3">Thương hiệu</th>
              <th className="px-4 py-3">Loại giày</th>
              <th className="px-4 py-3">Giá</th>
              <th className="px-4 py-3">Trạng thái</th>
              <th className="px-4 py-3 text-right">Bình luận</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-200">
            {loading ? (
              <tr>
                <td colSpan="6" className="px-4 py-8 text-center font-semibold text-slate-500">Đang tải sản phẩm...</td>
              </tr>
            ) : products.length ? (
              products.map((product) => (
                <tr key={product.id}>
                  <td className="px-4 py-3">
                    <div className="flex items-center gap-3">
                      <div className="flex h-14 w-14 shrink-0 items-center justify-center overflow-hidden rounded-lg bg-slate-100">
                        {product.imageUrl ? <img src={product.imageUrl} alt={product.name} className="h-full w-full object-cover" /> : <ImageOff className="h-5 w-5 text-slate-400" />}
                      </div>
                      <div>
                        <p className="font-black text-slate-950">{product.name}</p>
                        <p className="text-xs font-semibold text-slate-500">ID: {product.id}</p>
                      </div>
                    </div>
                  </td>
                  <td className="px-4 py-3 font-semibold text-slate-700">{product.brandName}</td>
                  <td className="px-4 py-3 font-semibold text-slate-700">{product.categoryName}</td>
                  <td className="px-4 py-3 font-black">{formatCurrency(product.price)}</td>
                  <td className="px-4 py-3">
                    <span className="whitespace-nowrap rounded-lg bg-slate-100 px-2.5 py-1 text-xs font-bold text-slate-700">{product.status}</span>
                  </td>
                  <td className="px-4 py-3">
                    <div className="flex justify-end">
                      <button
                        type="button"
                        onClick={() => navigate(`/admin/comments/${product.id}`)}
                        className="inline-flex h-10 items-center gap-2 rounded-lg border border-slate-300 px-3 text-sm font-black text-slate-700 transition hover:border-slate-950 hover:text-slate-950"
                      >
                        <MessageSquareText className="h-4 w-4" />
                        Bình luận
                        {unreadByProduct.get(Number(product.id)) > 0 && (
                          <span className="rounded-full bg-red-600 px-2 py-0.5 text-xs font-black text-white">
                            {unreadByProduct.get(Number(product.id))}
                          </span>
                        )}
                      </button>
                    </div>
                  </td>
                </tr>
              ))
            ) : (
              <tr>
                <td colSpan="6" className="px-4 py-8 text-center font-semibold text-slate-500">Không có sản phẩm.</td>
              </tr>
            )}
          </tbody>
        </table>
      </div>

      <div className="mt-5 flex items-center justify-between gap-4">
        <p className="text-sm font-semibold text-slate-600">Tổng: {pagination.totalCount} sản phẩm</p>
        <div className="flex items-center gap-2">
          <button
            type="button"
            disabled={pagination.currentPage <= 1}
            onClick={() => setFilters((current) => ({ ...current, page: current.page - 1 }))}
            className="h-10 rounded-lg border border-slate-300 px-4 text-sm font-bold disabled:opacity-40"
          >
            Trước
          </button>
          <span className="text-sm font-black">Trang {pagination.currentPage} / {pagination.totalPages}</span>
          <button
            type="button"
            disabled={pagination.currentPage >= pagination.totalPages}
            onClick={() => setFilters((current) => ({ ...current, page: current.page + 1 }))}
            className="h-10 rounded-lg border border-slate-300 px-4 text-sm font-bold disabled:opacity-40"
          >
            Sau
          </button>
        </div>
      </div>
    </section>
  );
};

export default ProductCommentPage;
