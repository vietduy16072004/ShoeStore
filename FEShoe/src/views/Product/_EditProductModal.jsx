import { X } from 'lucide-react';
import { useState } from 'react';
import { updateProduct } from '../../api/productApi';
import CurrencyInput from '../../components/form/CurrencyInput';

const STATUS_OPTIONS = [
  { value: 'Selling', label: 'Đang bán' },
  { value: 'OutOfStock', label: 'Hết hàng' },
  { value: 'SoldOut', label: 'Ngừng bán' },
];

const valueOf = (source, ...keys) => keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null);

const EditProductModal = ({ product, brands, categories, onClose, onSaved }) => {
  const productId = valueOf(product, 'product_Id', 'Product_Id');
  const [form, setForm] = useState({
    productName: valueOf(product, 'product_Name', 'Product_Name') || '',
    price: valueOf(product, 'price', 'Price') || '',
    discount: valueOf(product, 'discount', 'Discount') || 0,
    description: valueOf(product, 'description', 'Description') || '',
    status: valueOf(product, 'status', 'Status') || 'Selling',
    categoryId: valueOf(product, 'category_Id', 'Category_Id') || '',
    brandId: valueOf(product, 'brand_Id', 'Brand_Id') || '',
    imageFile: null,
  });
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');

  const updateField = (field, value) => {
    setForm((current) => ({ ...current, [field]: value }));
  };

  const handleSubmit = async (event) => {
    event.preventDefault();
    setSaving(true);
    setError('');

    try {
      await updateProduct(productId, form);
      onSaved();
    } catch (submitError) {
      setError(submitError.message);
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4">
      <form onSubmit={handleSubmit} className="max-h-[90vh] w-full max-w-3xl overflow-y-auto rounded-lg bg-white p-6 shadow-xl">
        <div className="mb-5 flex items-center justify-between">
          <h2 className="text-xl font-black">Sửa sản phẩm</h2>
          <button type="button" onClick={onClose} className="rounded-lg p-2 text-slate-500 hover:bg-slate-100">
            <X className="h-5 w-5" />
          </button>
        </div>

        {error && <div className="mb-4 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm font-semibold whitespace-pre-line text-red-700">{error}</div>}

        <div className="grid gap-4 sm:grid-cols-2">
          <label className="sm:col-span-2">
            <span className="mb-1 block text-sm font-bold text-slate-700">Tên sản phẩm</span>
            <input value={form.productName} onChange={(e) => updateField('productName', e.target.value)} className="h-11 w-full rounded-lg border border-slate-300 px-3 outline-none focus:border-slate-950" />
          </label>
          <label>
            <span className="mb-1 block text-sm font-bold text-slate-700">Giá</span>
            <CurrencyInput value={form.price} onChange={(value) => updateField('price', value)} className="h-11 w-full rounded-lg border border-slate-300 px-3 outline-none focus:border-slate-950" placeholder="0" />
          </label>
          <label>
            <span className="mb-1 block text-sm font-bold text-slate-700">Giảm giá (%)</span>
            <input type="number" value={form.discount} onChange={(e) => updateField('discount', e.target.value)} className="h-11 w-full rounded-lg border border-slate-300 px-3 outline-none focus:border-slate-950" />
          </label>
          <label>
            <span className="mb-1 block text-sm font-bold text-slate-700">Thương hiệu</span>
            <select value={form.brandId} onChange={(e) => updateField('brandId', e.target.value)} className="h-11 w-full rounded-lg border border-slate-300 px-3 outline-none focus:border-slate-950">
              {brands.map((brand) => (
                <option key={brand.brand_Id || brand.Brand_Id} value={brand.brand_Id || brand.Brand_Id}>
                  {brand.brand_Name || brand.Brand_Name}
                </option>
              ))}
            </select>
          </label>
          <label>
            <span className="mb-1 block text-sm font-bold text-slate-700">Loại giày</span>
            <select value={form.categoryId} onChange={(e) => updateField('categoryId', e.target.value)} className="h-11 w-full rounded-lg border border-slate-300 px-3 outline-none focus:border-slate-950">
              {categories.map((category) => (
                <option key={category.category_Id || category.Category_Id} value={category.category_Id || category.Category_Id}>
                  {category.category_Name || category.Category_Name}
                </option>
              ))}
            </select>
          </label>
          <label>
            <span className="mb-1 block text-sm font-bold text-slate-700">Trạng thái</span>
            <select value={form.status} onChange={(e) => updateField('status', e.target.value)} className="h-11 w-full rounded-lg border border-slate-300 px-3 outline-none focus:border-slate-950">
              {STATUS_OPTIONS.map((status) => (
                <option key={status.value} value={status.value}>
                  {status.label}
                </option>
              ))}
            </select>
          </label>
          <label>
            <span className="mb-1 block text-sm font-bold text-slate-700">Đổi ảnh đại diện</span>
            <input type="file" accept="image/*" onChange={(e) => updateField('imageFile', e.target.files?.[0] || null)} className="block w-full text-sm text-slate-700 file:mr-3 file:rounded-lg file:border-0 file:bg-slate-950 file:px-3 file:py-2 file:font-bold file:text-white" />
          </label>
          <label className="sm:col-span-2">
            <span className="mb-1 block text-sm font-bold text-slate-700">Mô tả</span>
            <textarea value={form.description} onChange={(e) => updateField('description', e.target.value)} rows="4" className="w-full rounded-lg border border-slate-300 px-3 py-2 outline-none focus:border-slate-950" />
          </label>
        </div>

        <div className="mt-6 flex justify-end gap-3">
          <button type="button" onClick={onClose} className="h-10 rounded-lg border border-slate-300 px-4 text-sm font-bold text-slate-700">Hủy</button>
          <button type="submit" disabled={saving} className="h-10 rounded-lg bg-slate-950 px-4 text-sm font-bold text-white disabled:opacity-60">
            {saving ? 'Đang lưu...' : 'Lưu thay đổi'}
          </button>
        </div>
      </form>
    </div>
  );
};

export default EditProductModal;
