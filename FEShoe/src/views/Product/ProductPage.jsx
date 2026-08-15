import { Edit, Eye, Plus, Search, Trash2 } from 'lucide-react';
import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import Toast from '../../components/toast/Toast';
import { getBrands } from '../../api/brandApi';
import { getCategories } from '../../api/categoryApi';
import { deleteProduct, getProducts } from '../../api/productApi';
import { buildAssetUrl } from '../../api/request';
import { formatCurrency } from '../../utils/formatCurrency';
import CreateProductModal from './_CreateProductModal';
import EditProductModal from './_EditProductModal';

const STATUS_OPTIONS = [
  { value: '', label: 'Tất cả trạng thái' },
  { value: 'Selling', label: 'Đang bán' },
  { value: 'OutOfStock', label: 'Hết hàng' },
  { value: 'SoldOut', label: 'Ngừng bán' },
];

const valueOf = (source, ...keys) => keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null);

const normalizeProduct = (product) => ({
  id: valueOf(product, 'product_Id', 'Product_Id'),
  name: valueOf(product, 'product_Name', 'Product_Name'),
  price: valueOf(product, 'price', 'Price') || 0,
  finalPrice: valueOf(product, 'finalPrice', 'FinalPrice') || 0,
  discount: valueOf(product, 'discount', 'Discount') || 0,
  imageUrl: buildAssetUrl(valueOf(product, 'imageUrl', 'ImageUrl')),
  status: valueOf(product, 'status', 'Status'),
  brandName: valueOf(product, 'brand_Name', 'Brand_Name'),
  categoryName: valueOf(product, 'category_Name', 'Category_Name'),
  raw: product,
});

const ProductPage = () => {
  const navigate = useNavigate();
  const [products, setProducts] = useState([]);
  const [brands, setBrands] = useState([]);
  const [categories, setCategories] = useState([]);
  const [filters, setFilters] = useState({ searchName: '', brandId: '', categoryId: '', status: '', page: 1 });
  const [pagination, setPagination] = useState({ totalPages: 1, currentPage: 1, totalCount: 0 });
  const [loading, setLoading] = useState(true);
  const [toast, setToast] = useState({ message: '', type: 'error' });
  const [createOpen, setCreateOpen] = useState(false);
  const [editingProduct, setEditingProduct] = useState(null);

  useEffect(() => {
    const loadMasterData = async () => {
      try {
        const [brandData, categoryData] = await Promise.all([getBrands(), getCategories()]);
        setBrands(brandData || []);
        setCategories(categoryData || []);
      } catch (error) {
        setToast({ message: error.message, type: 'error' });
      }
    };

    loadMasterData();
  }, []);

  useEffect(() => {
    let ignore = false;

    const loadProducts = async () => {
      setLoading(true);

      try {
        const data = await getProducts(filters);

        if (!ignore) {
          const items = data.items || data.Items || [];
          setProducts(items.map(normalizeProduct));
          setPagination({
            totalPages: Math.max(Number(data.totalPages || data.TotalPages || 1), 1),
            currentPage: Number(data.currentPage || data.CurrentPage || filters.page),
            totalCount: Number(data.totalCount || data.TotalCount || 0),
          });
        }
      } catch (error) {
        if (!ignore) {
          setProducts([]);
          setToast({ message: error.message, type: 'error' });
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

  const updateFilter = (field, value) => {
    setFilters((current) => ({ ...current, [field]: value, page: 1 }));
  };

  const reloadAfterSave = () => {
    setCreateOpen(false);
    setEditingProduct(null);
    setFilters((current) => ({ ...current }));
  };

  const handleDelete = async (product) => {
    if (!window.confirm(`Xóa sản phẩm "${product.name}"?`)) return;

    try {
      await deleteProduct(product.id);
      setToast({ message: 'Đã xóa sản phẩm.', type: 'success' });
      setFilters((current) => ({ ...current }));
    } catch (error) {
      setToast({ message: error.message, type: 'error' });
    }
  };

  return (
    <section>
      <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: 'error' })} />

      <div className="mb-6 flex flex-col justify-between gap-4 lg:flex-row lg:items-center">
        <div>
          <p className="text-sm font-semibold uppercase tracking-wide text-slate-500">Quản trị</p>
          <h1 className="mt-1 text-3xl font-black">Sản phẩm</h1>
        </div>
        <button onClick={() => setCreateOpen(true)} className="inline-flex h-11 items-center gap-2 rounded-lg bg-slate-950 px-4 text-sm font-bold text-white hover:bg-slate-800">
          <Plus className="h-4 w-4" />
          Thêm sản phẩm
        </button>
      </div>

      <div className="mb-5 grid gap-3 rounded-lg border border-slate-200 bg-white p-4 lg:grid-cols-[1fr_auto_auto_auto]">
        <label className="relative block">
          <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
          <input value={filters.searchName} onChange={(e) => updateFilter('searchName', e.target.value)} className="h-11 w-full rounded-lg border border-slate-300 pl-10 pr-3 outline-none focus:border-slate-950" placeholder="Tìm tên sản phẩm" />
        </label>
        <select value={filters.brandId} onChange={(e) => updateFilter('brandId', e.target.value)} className="h-11 rounded-lg border border-slate-300 px-3 outline-none focus:border-slate-950">
          <option value="">Tất cả thương hiệu</option>
          {brands.map((brand) => (
            <option key={brand.brand_Id || brand.Brand_Id} value={brand.brand_Id || brand.Brand_Id}>
              {brand.brand_Name || brand.Brand_Name}
            </option>
          ))}
        </select>
        <select value={filters.categoryId} onChange={(e) => updateFilter('categoryId', e.target.value)} className="h-11 rounded-lg border border-slate-300 px-3 outline-none focus:border-slate-950">
          <option value="">Tất cả loại giày</option>
          {categories.map((category) => (
            <option key={category.category_Id || category.Category_Id} value={category.category_Id || category.Category_Id}>
              {category.category_Name || category.Category_Name}
            </option>
          ))}
        </select>
        <select value={filters.status} onChange={(e) => updateFilter('status', e.target.value)} className="h-11 rounded-lg border border-slate-300 px-3 outline-none focus:border-slate-950">
          {STATUS_OPTIONS.map((status) => (
            <option key={status.value} value={status.value}>
              {status.label}
            </option>
          ))}
        </select>
      </div>

      <div className="overflow-hidden rounded-lg border border-slate-200 bg-white shadow-sm">
        <table className="w-full min-w-[900px] text-left text-sm">
          <thead className="bg-slate-100 text-xs font-bold uppercase tracking-wide text-slate-600">
            <tr>
              <th className="px-4 py-3">Sản phẩm</th>
              <th className="px-4 py-3">Thương hiệu</th>
              <th className="px-4 py-3">Loại giày</th>
              <th className="px-4 py-3">Giá</th>
              <th className="px-4 py-3">Trạng thái</th>
              <th className="px-4 py-3 text-right">Thao tác</th>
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
                      <div className="h-14 w-14 overflow-hidden rounded-lg bg-slate-100">
                        {product.imageUrl && <img src={product.imageUrl} alt={product.name} className="h-full w-full object-cover" />}
                      </div>
                      <div>
                        <p className="font-bold text-slate-950">{product.name}</p>
                        <p className="text-xs text-slate-500">ID: {product.id}</p>
                      </div>
                    </div>
                  </td>
                  <td className="px-4 py-3">{product.brandName}</td>
                  <td className="px-4 py-3">{product.categoryName}</td>
                  <td className="px-4 py-3">
                    <p className="font-bold">{formatCurrency(product.finalPrice || product.price)}</p>
                    {product.discount > 0 && <p className="text-xs text-slate-500">Giảm {product.discount}%</p>}
                  </td>
                  <td className="px-4 py-3">
                    <span className="rounded-lg bg-slate-100 px-2.5 py-1 text-xs font-bold text-slate-700">{product.status}</span>
                  </td>
                  <td className="px-4 py-3">
                    <div className="flex justify-end gap-2">
                      <button title="Xem chi tiết" onClick={() => navigate(`/admin/products/${product.id}/details`)} className="rounded-lg border border-slate-300 p-2 text-slate-700 hover:border-slate-950">
                        <Eye className="h-4 w-4" />
                      </button>
                      <button title="Sửa" onClick={() => setEditingProduct(product.raw)} className="rounded-lg border border-slate-300 p-2 text-slate-700 hover:border-slate-950">
                        <Edit className="h-4 w-4" />
                      </button>
                      <button title="Xóa" onClick={() => handleDelete(product)} className="rounded-lg border border-red-200 p-2 text-red-700 hover:bg-red-50">
                        <Trash2 className="h-4 w-4" />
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

      <div className="mt-5 flex items-center justify-between">
        <p className="text-sm font-medium text-slate-600">Tổng: {pagination.totalCount} sản phẩm</p>
        <div className="flex items-center gap-2">
          <button disabled={pagination.currentPage <= 1} onClick={() => setFilters((current) => ({ ...current, page: current.page - 1 }))} className="h-10 rounded-lg border border-slate-300 px-4 text-sm font-bold disabled:opacity-40">Trước</button>
          <span className="text-sm font-bold">Trang {pagination.currentPage} / {pagination.totalPages}</span>
          <button disabled={pagination.currentPage >= pagination.totalPages} onClick={() => setFilters((current) => ({ ...current, page: current.page + 1 }))} className="h-10 rounded-lg border border-slate-300 px-4 text-sm font-bold disabled:opacity-40">Sau</button>
        </div>
      </div>

      {createOpen && <CreateProductModal brands={brands} categories={categories} onClose={() => setCreateOpen(false)} onSaved={reloadAfterSave} />}
      {editingProduct && <EditProductModal product={editingProduct} brands={brands} categories={categories} onClose={() => setEditingProduct(null)} onSaved={reloadAfterSave} />}
    </section>
  );
};

export default ProductPage;
