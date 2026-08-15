import { ImageOff, Search, X } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { getAllProducts } from '../../api/productApi';
import { buildAssetUrl } from '../../api/request';
import Toast from '../../components/toast/Toast';
import CurrencyInput from '../../components/form/CurrencyInput';
import { formatCurrency } from '../../utils/formatCurrency';

const valueOf = (source, ...keys) => keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null);

const normalizeProduct = (product) => ({
  id: valueOf(product, 'product_Id', 'Product_Id'),
  name: valueOf(product, 'product_Name', 'Product_Name'),
  imageUrl: buildAssetUrl(valueOf(product, 'imageUrl', 'ImageUrl')),
  brandName: valueOf(product, 'brand_Name', 'Brand_Name') || 'Chưa có thương hiệu',
  categoryName: valueOf(product, 'category_Name', 'Category_Name') || 'Chưa phân loại',
  price: valueOf(product, 'price', 'Price') || 0,
});

const toDateTimeLocal = (value) => {
  if (!value) return '';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '';
  const offsetDate = new Date(date.getTime() - date.getTimezoneOffset() * 60000);
  return offsetDate.toISOString().slice(0, 16);
};

const normalizeErrorMessage = (message) => {
  const text = String(message || '');

  if (text.includes('StartDate') || text.includes('EndDate') || text.includes('System.DateTime')) {
    return 'Vui lòng chọn đầy đủ ngày bắt đầu và ngày kết thúc hợp lệ.';
  }

  if (text.includes('dto field is required')) {
    return 'Dữ liệu chương trình giảm giá chưa hợp lệ. Vui lòng kiểm tra lại thông tin.';
  }

  return text || 'Không thể lưu chương trình giảm giá.';
};

const DiscountEventFormModal = ({ title, submitText, initialEvent, selectedProductIds = [], onClose, onSubmit }) => {
  const [form, setForm] = useState({
    eventName: initialEvent?.eventName || '',
    description: initialEvent?.description || '',
    discountValue: initialEvent?.discountValue || '',
    discountType: initialEvent?.discountType || 1,
    startDate: toDateTimeLocal(initialEvent?.startDate),
    endDate: toDateTimeLocal(initialEvent?.endDate),
    isActive: initialEvent?.isActive ?? true,
    selectedProductIds,
  });
  const [products, setProducts] = useState([]);
  const [search, setSearch] = useState('');
  const [loadingProducts, setLoadingProducts] = useState(true);
  const [saving, setSaving] = useState(false);
  const [toast, setToast] = useState({ message: '', type: 'error' });

  useEffect(() => {
    let ignore = false;

    const loadProducts = async () => {
      setLoadingProducts(true);
      try {
        const data = await getAllProducts();
        if (!ignore) setProducts((data || []).map(normalizeProduct));
      } catch (loadError) {
        if (!ignore) setToast({ message: normalizeErrorMessage(loadError.message), type: 'error' });
      } finally {
        if (!ignore) setLoadingProducts(false);
      }
    };

    loadProducts();

    return () => {
      ignore = true;
    };
  }, []);

  const selectedSet = useMemo(() => new Set(form.selectedProductIds.map(Number)), [form.selectedProductIds]);

  const filteredProducts = useMemo(() => {
    const keyword = search.trim().toLowerCase();
    if (!keyword) return products;

    return products.filter((product) =>
      [product.name, product.brandName, product.categoryName].some((value) => String(value || '').toLowerCase().includes(keyword)),
    );
  }, [products, search]);

  const filteredProductIds = useMemo(
    () => filteredProducts.map((product) => Number(product.id)).filter(Boolean),
    [filteredProducts],
  );

  const selectedFilteredCount = useMemo(
    () => filteredProductIds.filter((productId) => selectedSet.has(productId)).length,
    [filteredProductIds, selectedSet],
  );

  const isAllFilteredSelected = filteredProductIds.length > 0 && selectedFilteredCount === filteredProductIds.length;

  const updateField = (field, value) => {
    setForm((current) => ({ ...current, [field]: value }));
  };

  const toggleProduct = (productId) => {
    setForm((current) => {
      const next = new Set(current.selectedProductIds.map(Number));
      if (next.has(Number(productId))) next.delete(Number(productId));
      else next.add(Number(productId));
      return { ...current, selectedProductIds: Array.from(next) };
    });
  };

  const toggleFilteredProducts = () => {
    setForm((current) => {
      const next = new Set(current.selectedProductIds.map(Number));

      if (isAllFilteredSelected) {
        filteredProductIds.forEach((productId) => next.delete(productId));
      } else {
        filteredProductIds.forEach((productId) => next.add(productId));
      }

      return { ...current, selectedProductIds: Array.from(next) };
    });
  };

  const validateForm = () => {
    if (!form.eventName.trim()) return 'Vui lòng nhập tên chương trình giảm giá.';
    if (form.discountValue === '' || Number.isNaN(Number(form.discountValue))) return 'Vui lòng nhập giá trị giảm hợp lệ.';
    if (Number(form.discountValue) < 0) return 'Giá trị giảm không được là số âm.';
    if (Number(form.discountType) === 1 && Number(form.discountValue) > 100) return 'Giảm theo phần trăm không được vượt quá 100%.';
    if (!form.startDate) return 'Vui lòng chọn ngày bắt đầu.';
    if (!form.endDate) return 'Vui lòng chọn ngày kết thúc.';

    const startDate = new Date(form.startDate);
    const endDate = new Date(form.endDate);
    if (Number.isNaN(startDate.getTime()) || Number.isNaN(endDate.getTime())) return 'Ngày bắt đầu hoặc ngày kết thúc không hợp lệ.';
    if (endDate <= startDate) return 'Ngày kết thúc phải sau ngày bắt đầu.';

    return '';
  };

  const handleSubmit = async (event) => {
    event.preventDefault();
    const validationMessage = validateForm();

    if (validationMessage) {
      setToast({ message: validationMessage, type: 'error' });
      return;
    }

    setSaving(true);
    setToast({ message: '', type: 'error' });

    try {
      await onSubmit(form);
    } catch (submitError) {
      setToast({ message: normalizeErrorMessage(submitError.message), type: 'error' });
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/60 p-4 backdrop-blur-sm">
      <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: 'error' })} />

      <form onSubmit={handleSubmit} className="flex max-h-[92vh] w-full max-w-5xl flex-col overflow-hidden rounded-2xl bg-white shadow-2xl">
        <div className="flex items-center justify-between border-b border-slate-200 px-6 py-4">
          <div>
            <p className="text-xs font-bold uppercase tracking-wide text-slate-500">Chương trình giảm giá</p>
            <h2 className="text-2xl font-black text-slate-950">{title}</h2>
          </div>
          <button type="button" onClick={onClose} className="rounded-lg p-2 text-slate-500 hover:bg-slate-100">
            <X className="h-5 w-5" />
          </button>
        </div>

        <div className="overflow-y-auto p-6">
          <div className="grid gap-5 lg:grid-cols-2">
            <label>
              <span className="mb-1 block text-sm font-bold text-slate-700">Tên chương trình</span>
              <input value={form.eventName} onChange={(event) => updateField('eventName', event.target.value)} className="h-11 w-full rounded-lg border border-slate-300 px-3 outline-none focus:border-slate-950" />
            </label>

            <label>
              <span className="mb-1 block text-sm font-bold text-slate-700">Trạng thái</span>
              <select value={String(form.isActive)} onChange={(event) => updateField('isActive', event.target.value === 'true')} className="h-11 w-full rounded-lg border border-slate-300 px-3 outline-none focus:border-slate-950">
                <option value="true">Đang bật</option>
                <option value="false">Đã tắt</option>
              </select>
            </label>

            <label>
              <span className="mb-1 block text-sm font-bold text-slate-700">Loại giảm giá</span>
              <select value={form.discountType} onChange={(event) => updateField('discountType', event.target.value)} className="h-11 w-full rounded-lg border border-slate-300 px-3 outline-none focus:border-slate-950">
                <option value="1">Phần trăm (%)</option>
                <option value="2">Số tiền (VNĐ)</option>
              </select>
            </label>

            <label>
              <span className="mb-1 block text-sm font-bold text-slate-700">Giá trị giảm</span>
              {Number(form.discountType) === 2 ? (
                <CurrencyInput value={form.discountValue} onChange={(value) => updateField('discountValue', value)} className="h-11 w-full rounded-lg border border-slate-300 px-3 outline-none focus:border-slate-950" placeholder="0" />
              ) : (
                <input type="number" min="0" max="100" step="0.01" value={form.discountValue} onChange={(event) => updateField('discountValue', event.target.value)} className="h-11 w-full rounded-lg border border-slate-300 px-3 outline-none focus:border-slate-950" />
              )}
            </label>

            <label>
              <span className="mb-1 block text-sm font-bold text-slate-700">Ngày bắt đầu</span>
              <input type="datetime-local" value={form.startDate} onChange={(event) => updateField('startDate', event.target.value)} className="h-11 w-full rounded-lg border border-slate-300 px-3 outline-none focus:border-slate-950" />
            </label>

            <label>
              <span className="mb-1 block text-sm font-bold text-slate-700">Ngày kết thúc</span>
              <input type="datetime-local" value={form.endDate} onChange={(event) => updateField('endDate', event.target.value)} className="h-11 w-full rounded-lg border border-slate-300 px-3 outline-none focus:border-slate-950" />
            </label>

            <label className="lg:col-span-2">
              <span className="mb-1 block text-sm font-bold text-slate-700">Mô tả</span>
              <textarea value={form.description} onChange={(event) => updateField('description', event.target.value)} rows="3" className="w-full rounded-lg border border-slate-300 px-3 py-2 outline-none focus:border-slate-950" />
            </label>
          </div>

          <div className="mt-7">
            <div className="mb-3 flex flex-col justify-between gap-3 sm:flex-row sm:items-center">
              <div>
                <h3 className="text-lg font-black text-slate-950">Sản phẩm áp dụng</h3>
                <p className="text-sm font-medium text-slate-500">
                  Đã chọn {selectedSet.size} sản phẩm
                  {filteredProductIds.length > 0 && search.trim() ? ` · ${selectedFilteredCount}/${filteredProductIds.length} trong kết quả lọc` : ''}
                </p>
              </div>
              <div className="flex flex-col gap-2 sm:flex-row sm:items-center">
                <label className="flex h-10 items-center gap-2 rounded-lg border border-slate-300 bg-white px-3 text-sm font-bold text-slate-700">
                  <input
                    type="checkbox"
                    checked={isAllFilteredSelected}
                    disabled={!filteredProductIds.length || loadingProducts}
                    onChange={toggleFilteredProducts}
                    className="h-4 w-4 accent-slate-950"
                  />
                  Chọn tất cả
                </label>
                <label className="relative block sm:w-80">
                  <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
                  <input value={search} onChange={(event) => setSearch(event.target.value)} className="h-10 w-full rounded-lg border border-slate-300 pl-10 pr-3 text-sm outline-none focus:border-slate-950" placeholder="Tìm sản phẩm, brand, loại giày" />
                </label>
              </div>
            </div>

            <div className="grid max-h-80 gap-3 overflow-y-auto rounded-xl border border-slate-200 bg-slate-50 p-3 sm:grid-cols-2">
              {loadingProducts ? (
                <div className="col-span-full py-8 text-center text-sm font-bold text-slate-500">Đang tải sản phẩm...</div>
              ) : filteredProducts.length ? (
                filteredProducts.map((product) => {
                  const checked = selectedSet.has(Number(product.id));

                  return (
                    <button
                      key={product.id}
                      type="button"
                      onClick={() => toggleProduct(product.id)}
                      className={`flex items-center gap-3 rounded-xl border p-3 text-left transition ${
                        checked ? 'border-indigo-500 bg-indigo-50 ring-2 ring-indigo-100' : 'border-slate-200 bg-white hover:border-slate-400'
                      }`}
                    >
                      <span className="flex h-16 w-16 shrink-0 items-center justify-center overflow-hidden rounded-lg bg-slate-100">
                        {product.imageUrl ? <img src={product.imageUrl} alt={product.name} className="h-full w-full object-cover" /> : <ImageOff className="h-5 w-5 text-slate-400" />}
                      </span>
                      <span className="min-w-0 flex-1">
                        <span className="block truncate font-black text-slate-950">{product.name}</span>
                        <span className="block truncate text-xs font-semibold text-slate-500">{product.brandName}</span>
                        <span className="block truncate text-xs text-slate-500">{product.categoryName}</span>
                        <span className="block text-xs font-bold text-slate-700">{formatCurrency(product.price)}</span>
                      </span>
                      <span className={`h-5 w-5 rounded border ${checked ? 'border-indigo-600 bg-indigo-600' : 'border-slate-300 bg-white'}`} />
                    </button>
                  );
                })
              ) : (
                <div className="col-span-full py-8 text-center text-sm font-bold text-slate-500">Không tìm thấy sản phẩm.</div>
              )}
            </div>
          </div>
        </div>

        <div className="flex justify-end gap-3 border-t border-slate-200 px-6 py-4">
          <button type="button" onClick={onClose} className="h-10 rounded-lg border border-slate-300 px-4 text-sm font-bold text-slate-700">Hủy</button>
          <button type="submit" disabled={saving} className="h-10 rounded-lg bg-slate-950 px-5 text-sm font-bold text-white disabled:opacity-60">
            {saving ? 'Đang lưu...' : submitText}
          </button>
        </div>
      </form>
    </div>
  );
};

export default DiscountEventFormModal;
