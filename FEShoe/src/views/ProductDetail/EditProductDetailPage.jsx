import { ArrowLeft, ImageOff, Plus, Save, Upload, X } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { getSizes } from '../../api/sizeApi';
import { getVariants } from '../../api/variantApi';
import { getProductById } from '../../api/productApi';
import {
  deleteProductImage,
  getProductDetailById,
  replaceProductImage,
  updateProductDetail,
} from '../../api/productDetailApi';
import { buildAssetUrl } from '../../api/request';
import Toast from '../../components/toast/Toast';

const valueOf = (source, ...keys) => keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null);

const findIdByName = (items, idKeys, nameKeys, name) => {
  const text = String(name || '').trim().toLowerCase();
  const match = items.find((item) => nameKeys.some((key) => String(item[key] || '').trim().toLowerCase() === text));
  return match ? idKeys.map((key) => match[key]).find((value) => value !== undefined && value !== null) : '';
};

const normalizeDetail = (detail) => ({
  id: valueOf(detail, 'productDetail_Id', 'ProductDetail_Id'),
  productId: valueOf(detail, 'product_Id', 'Product_Id'),
  productName: valueOf(detail, 'product_Name', 'Product_Name'),
  sizeName: valueOf(detail, 'size_Name', 'Size_Name'),
  variantName: valueOf(detail, 'variants_Name', 'Variants_Name'),
  quantity: valueOf(detail, 'quantity', 'Quantity') || 0,
  images: valueOf(detail, 'productImages', 'ProductImages') || [],
});

const imageIdOf = (image) => valueOf(image, 'productImage_Id', 'ProductImage_Id');
const imageUrlOf = (image) => buildAssetUrl(valueOf(image, 'imageUrl', 'ImageUrl', 'imagePath', 'ImagePath'));

const EditProductDetailPage = () => {
  const { detailId } = useParams();
  const [detail, setDetail] = useState(null);
  const [product, setProduct] = useState(null);
  const [sizes, setSizes] = useState([]);
  const [variants, setVariants] = useState([]);
  const [form, setForm] = useState({ productId: '', sizeId: '', variantId: '', quantity: 0 });
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [imageActionId, setImageActionId] = useState('');
  const [toast, setToast] = useState({ message: '', type: 'error' });

  useEffect(() => {
    let ignore = false;

    const load = async () => {
      setLoading(true);

      try {
        const [detailData, sizeData, variantData] = await Promise.all([getProductDetailById(detailId), getSizes(), getVariants()]);
        const normalized = normalizeDetail(detailData);
        const productData = normalized.productId ? await getProductById(normalized.productId) : null;

        if (!ignore) {
          setDetail(normalized);
          setProduct(productData);
          setSizes(sizeData || []);
          setVariants(variantData || []);
          setForm({
            productId: normalized.productId,
            sizeId: findIdByName(sizeData || [], ['size_Id', 'Size_Id'], ['size_Name', 'Size_Name'], normalized.sizeName),
            variantId: findIdByName(variantData || [], ['variants_Id', 'Variants_Id'], ['variants_Name', 'Variants_Name'], normalized.variantName),
            quantity: normalized.quantity,
          });
        }
      } catch (error) {
        if (!ignore) setToast({ message: error.message, type: 'error' });
      } finally {
        if (!ignore) setLoading(false);
      }
    };

    load();

    return () => {
      ignore = true;
    };
  }, [detailId]);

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

  const refreshDetail = async () => {
    const data = await getProductDetailById(detailId);
    const normalized = normalizeDetail(data);
    setDetail(normalized);
    setForm((current) => ({ ...current, quantity: normalized.quantity }));
  };

  const handleUpdateInfo = async (event) => {
    event.preventDefault();
    setSaving(true);

    try {
      await updateProductDetail(detailId, form);
      await refreshDetail();
      setToast({ message: 'Đã lưu thông tin chi tiết.', type: 'success' });
    } catch (error) {
      setToast({ message: error.message, type: 'error' });
    } finally {
      setSaving(false);
    }
  };

  const handleDeleteImage = async (imageId) => {
    if (!window.confirm('Xóa ảnh này khỏi chi tiết sản phẩm?')) return;
    setImageActionId(`delete-${imageId}`);

    try {
      await deleteProductImage(imageId);
      await refreshDetail();
      setToast({ message: 'Đã xóa ảnh.', type: 'success' });
    } catch (error) {
      setToast({ message: error.message, type: 'error' });
    } finally {
      setImageActionId('');
    }
  };

  const handleReplaceImage = async (event, imageId) => {
    const [file] = Array.from(event.target.files || []);
    event.target.value = '';
    if (!file) return;
    setImageActionId(`replace-${imageId}`);

    try {
      await replaceProductImage(imageId, file);
      await refreshDetail();
      setToast({ message: 'Đã thay ảnh.', type: 'success' });
    } catch (error) {
      setToast({ message: error.message, type: 'error' });
    } finally {
      setImageActionId('');
    }
  };

  const handleAddImages = async (event) => {
    const files = Array.from(event.target.files || []);
    event.target.value = '';
    if (!files.length) return;

    const remainingSlots = 3 - (detail?.images?.length || 0);
    if (remainingSlots <= 0) {
      setToast({ message: 'Mỗi chi tiết sản phẩm chỉ được tối đa 3 ảnh.', type: 'error' });
      return;
    }

    setImageActionId('add');

    try {
      await updateProductDetail(detailId, { ...form, imageFiles: files.slice(0, remainingSlots) });
      await refreshDetail();
      setToast({ message: 'Đã thêm ảnh mới.', type: 'success' });
    } catch (error) {
      setToast({ message: error.message, type: 'error' });
    } finally {
      setImageActionId('');
    }
  };

  const productId = form.productId || detail?.productId;
  const productName = valueOf(product, 'product_Name', 'Product_Name') || detail?.productName || `Chi tiết #${detailId}`;
  const images = detail?.images || [];

  return (
    <section className="mx-auto max-w-6xl">
      <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: 'error' })} />

      <div className="mb-10 flex items-center gap-5">
        <Link to={productId ? `/admin/products/${productId}/details` : '/admin/products'} className="flex h-12 w-12 items-center justify-center rounded-2xl bg-white text-slate-500 shadow-sm transition hover:text-indigo-600">
          <ArrowLeft className="h-5 w-5" />
        </Link>
        <div>
          <p className="text-xs font-black uppercase tracking-[0.2em] text-orange-500">{productName}</p>
          <h1 className="mt-1 text-2xl font-black uppercase tracking-normal text-slate-950 sm:text-3xl">Sửa cấu hình chi tiết</h1>
        </div>
      </div>

      {loading ? (
        <div className="h-96 animate-pulse rounded-[3rem] bg-white shadow-sm" />
      ) : (
        <div className="grid grid-cols-1 gap-8 lg:grid-cols-3">
          <form onSubmit={handleUpdateInfo} className="rounded-[3rem] border border-slate-100 bg-white p-8 shadow-xl lg:col-span-1 lg:p-10">
            <h2 className="mb-8 text-[10px] font-black uppercase tracking-[0.2em] text-indigo-500">Thông tin cơ bản</h2>

            <div className="space-y-6">
              <label className="block">
                <span className="mb-3 block text-[10px] font-black uppercase text-slate-400">Kích thước</span>
                <select value={form.sizeId} onChange={(event) => updateField('sizeId', event.target.value)} className="w-full rounded-2xl border-2 border-transparent bg-slate-50 px-5 py-4 font-bold text-slate-700 outline-none transition focus:border-orange-500">
                  <option value="">Chọn size</option>
                  {sizes.map((size) => (
                    <option key={size.size_Id || size.Size_Id} value={size.size_Id || size.Size_Id}>
                      {size.size_Name || size.Size_Name}
                    </option>
                  ))}
                </select>
              </label>

              <label className="block">
                <span className="mb-3 block text-[10px] font-black uppercase text-slate-400">Màu sắc</span>
                <select value={form.variantId} onChange={(event) => updateField('variantId', event.target.value)} className="w-full rounded-2xl border-2 border-transparent bg-slate-50 px-5 py-4 font-bold text-slate-700 outline-none transition focus:border-orange-500">
                  <option value="">Chọn màu</option>
                  {variants.map((variant) => (
                    <option key={variant.variants_Id || variant.Variants_Id} value={variant.variants_Id || variant.Variants_Id}>
                      {variant.variants_Name || variant.Variants_Name}
                    </option>
                  ))}
                </select>
              </label>

              <label className="block">
                <span className="mb-3 block text-[10px] font-black uppercase text-slate-400">Số lượng tồn</span>
                <input
                  type="number"
                  min="0"
                  step="1"
                  inputMode="numeric"
                  value={form.quantity}
                  onKeyDown={preventInvalidQuantityKey}
                  onChange={(event) => updateQuantity(event.target.value)}
                  className="w-full rounded-2xl border-2 border-transparent bg-slate-50 px-5 py-4 font-bold text-orange-600 outline-none transition focus:border-orange-500"
                />
              </label>

              <button type="submit" disabled={saving} className="inline-flex w-full items-center justify-center gap-2 rounded-2xl bg-orange-500 py-5 text-xs font-black uppercase tracking-widest text-white shadow-xl transition hover:bg-orange-600 disabled:opacity-60">
                <Save className="h-4 w-4" />
                {saving ? 'Đang lưu...' : 'Lưu thông tin'}
              </button>
            </div>
          </form>

          <div className="rounded-[3rem] bg-slate-950 p-8 text-white shadow-2xl lg:col-span-2 lg:p-10">
            <div className="mb-8 flex items-center justify-between gap-4">
              <h2 className="text-[10px] font-black uppercase tracking-[0.2em] text-orange-500">Thư viện hình ảnh (Max 3)</h2>
              <span className="rounded-full bg-white/10 px-3 py-1 text-[10px] font-black text-slate-300">{images.length}/3</span>
            </div>

            <div className="flex flex-wrap gap-8">
              {images.map((image) => {
                const imageId = imageIdOf(image);
                const imageUrl = imageUrlOf(image);
                const isBusy = imageActionId === `delete-${imageId}` || imageActionId === `replace-${imageId}`;

                return (
                  <div key={imageId} className="group relative h-48 w-48">
                    {imageUrl ? (
                      <img src={imageUrl} alt="" className="h-full w-full rounded-[2.5rem] border-4 border-slate-800 object-cover shadow-2xl transition group-hover:border-orange-500" />
                    ) : (
                      <div className="flex h-full w-full items-center justify-center rounded-[2.5rem] border-4 border-slate-800 bg-slate-900 text-slate-500">
                        <ImageOff className="h-9 w-9" />
                      </div>
                    )}

                    <button type="button" disabled={isBusy} onClick={() => handleDeleteImage(imageId)} className="absolute -right-3 -top-3 flex h-10 w-10 items-center justify-center rounded-full border-4 border-slate-950 bg-red-600 text-white transition hover:scale-105 disabled:opacity-60">
                      <X className="h-4 w-4" />
                    </button>

                    <label className="absolute bottom-4 left-4 right-4 cursor-pointer rounded-xl bg-white/10 py-2 text-center text-[10px] font-black uppercase text-white backdrop-blur transition hover:bg-white/20">
                      {isBusy ? 'Đang xử lý' : 'Thay thế'}
                      <input type="file" accept="image/*" onChange={(event) => handleReplaceImage(event, imageId)} className="hidden" />
                    </label>
                  </div>
                );
              })}

              {images.length < 3 && (
                <label className="flex h-48 w-48 cursor-pointer flex-col items-center justify-center gap-3 rounded-[2.5rem] border-4 border-dashed border-slate-700 text-slate-500 transition hover:border-indigo-500 hover:text-indigo-500">
                  {imageActionId === 'add' ? <Upload className="h-7 w-7 animate-pulse" /> : <Plus className="h-8 w-8" />}
                  <span className="text-[10px] font-black uppercase tracking-wide">Thêm ảnh</span>
                  <input type="file" accept="image/*" multiple onChange={handleAddImages} className="hidden" />
                </label>
              )}
            </div>

            {!images.length && (
              <p className="mt-6 text-sm font-semibold text-slate-400">
                Chi tiết này chưa có ảnh. Hãy thêm tối đa 3 ảnh để hiển thị rõ từng cấu hình sản phẩm.
              </p>
            )}
          </div>
        </div>
      )}
    </section>
  );
};

export default EditProductDetailPage;
