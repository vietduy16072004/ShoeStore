import { Upload, X } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { createProductDetail } from '../../api/productDetailApi';

const valueOf = (source, ...keys) => keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null && value !== '');

const CreateProductDetailModal = ({ productId, sizes, variants, onClose, onSaved }) => {
  const [form, setForm] = useState({ sizeId: '', variantId: '', quantity: 0, imageFiles: [] });
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');

  const imagePreviews = useMemo(() => form.imageFiles.map((file) => URL.createObjectURL(file)), [form.imageFiles]);

  useEffect(() => {
    return () => {
      imagePreviews.forEach((url) => URL.revokeObjectURL(url));
    };
  }, [imagePreviews]);

  const updateField = (field, value) => {
    setForm((current) => ({ ...current, [field]: value }));
  };

  const updateQuantity = (value) => {
    const numericValue = Number(value);
    updateField('quantity', Number.isFinite(numericValue) ? Math.max(0, Math.trunc(numericValue)) : 0);
  };

  const preventInvalidQuantityKey = (event) => {
    if (['-', '+', 'e', 'E', '.', ','].includes(event.key)) event.preventDefault();
  };

  const handleFilesSelected = (event) => {
    updateField('imageFiles', Array.from(event.target.files || []).slice(0, 3));
  };

  const handleSubmit = async (event) => {
    event.preventDefault();
    setSaving(true);
    setError('');

    try {
      await createProductDetail({ ...form, productId });
      onSaved();
    } catch (submitError) {
      setError(submitError.message);
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/60 p-4 backdrop-blur-sm">
      <form onSubmit={handleSubmit} className="flex max-h-[92vh] w-full max-w-4xl flex-col overflow-hidden rounded-[2rem] bg-white shadow-2xl">
        <div className="flex shrink-0 items-center justify-between gap-4 border-b border-slate-100 px-6 py-5 sm:px-8">
          <h2 className="text-xl font-black uppercase tracking-normal text-slate-800">Cấu hình chi tiết mới</h2>
          <button type="button" onClick={onClose} className="rounded-2xl p-2 text-slate-400 transition hover:bg-slate-50 hover:text-slate-950">
            <X className="h-6 w-6" />
          </button>
        </div>

        <div className="min-h-0 flex-1 overflow-y-auto px-6 py-6 sm:px-8">
          {error && <div className="mb-6 rounded-2xl border border-red-200 bg-red-50 px-5 py-4 text-sm font-semibold whitespace-pre-line text-red-700">{error}</div>}

          <div className="grid gap-6 sm:grid-cols-2">
            <label>
              <span className="mb-3 block text-[10px] font-black uppercase tracking-widest text-indigo-500">Kích thước</span>
              <select
                value={form.sizeId}
                onChange={(event) => updateField('sizeId', event.target.value)}
                className="w-full rounded-2xl border-2 border-transparent bg-slate-50 px-5 py-4 font-bold text-slate-700 outline-none transition focus:border-indigo-500"
              >
                <option value="">Chọn size</option>
                {sizes.map((size) => (
                  <option key={valueOf(size, 'size_Id', 'Size_Id')} value={valueOf(size, 'size_Id', 'Size_Id')}>
                    {valueOf(size, 'size_Name', 'Size_Name')}
                  </option>
                ))}
              </select>
            </label>

            <label>
              <span className="mb-3 block text-[10px] font-black uppercase tracking-widest text-indigo-500">Màu sắc</span>
              <select
                value={form.variantId}
                onChange={(event) => updateField('variantId', event.target.value)}
                className="w-full rounded-2xl border-2 border-transparent bg-slate-50 px-5 py-4 font-bold text-slate-700 outline-none transition focus:border-indigo-500"
              >
                <option value="">Chọn màu</option>
                {variants.map((variant) => (
                  <option key={valueOf(variant, 'variants_Id', 'Variants_Id')} value={valueOf(variant, 'variants_Id', 'Variants_Id')}>
                    {valueOf(variant, 'variants_Name', 'Variants_Name')}
                  </option>
                ))}
              </select>
            </label>

            <label className="sm:col-span-2">
              <span className="mb-3 block text-[10px] font-black uppercase tracking-widest text-indigo-500">Số lượng nhập kho</span>
              <input
                type="number"
                min="0"
                step="1"
                inputMode="numeric"
                value={form.quantity}
                onKeyDown={preventInvalidQuantityKey}
                onChange={(event) => updateQuantity(event.target.value)}
                className="w-full rounded-2xl border-2 border-transparent bg-slate-50 px-5 py-4 font-bold text-slate-700 outline-none transition focus:border-indigo-500"
              />
            </label>

            <div className="sm:col-span-2">
              <label className="block cursor-pointer rounded-[2rem] border-4 border-dashed border-slate-100 bg-slate-50/60 p-8 text-center transition hover:border-indigo-200">
                <Upload className="mx-auto mb-4 h-7 w-7 text-indigo-500" />
                <span className="block text-[10px] font-black uppercase tracking-widest text-slate-400">Ảnh chi tiết, tối đa 3 ảnh</span>
                <input type="file" accept="image/*" multiple onChange={handleFilesSelected} className="sr-only" />
              </label>

              {imagePreviews.length > 0 && (
                <div className="mt-6 grid grid-cols-3 gap-4 sm:flex sm:flex-wrap sm:justify-center">
                  {imagePreviews.map((preview) => (
                    <img key={preview} src={preview} alt="" className="aspect-square w-full rounded-2xl border-2 border-white object-cover shadow-md sm:h-24 sm:w-24" />
                  ))}
                </div>
              )}
            </div>
          </div>
        </div>

        <div className="flex shrink-0 justify-end gap-4 border-t border-slate-100 bg-white px-6 py-5 sm:px-8">
          <button type="button" onClick={onClose} className="rounded-2xl px-5 py-3 text-xs font-black uppercase tracking-widest text-slate-500 transition hover:bg-slate-50 hover:text-slate-700">
            Hủy bỏ
          </button>
          <button type="submit" disabled={saving} className="rounded-2xl bg-indigo-600 px-8 py-3 text-xs font-black uppercase tracking-widest text-white shadow-xl transition hover:bg-indigo-700 disabled:opacity-60">
            {saving ? 'Đang lưu...' : 'Lưu hệ thống'}
          </button>
        </div>
      </form>
    </div>
  );
};

export default CreateProductDetailModal;
