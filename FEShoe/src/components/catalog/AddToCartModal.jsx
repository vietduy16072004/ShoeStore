import { AlertCircle, PackageCheck, ShoppingBag, ShoppingCart, X } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { addToCart } from '../../api/cartApi';
import { getProductById } from '../../api/productApi';
import { buildAssetUrl } from '../../api/request';
import { getAuthUser } from '../../utils/authStorage';
import { saveBuyNowItem } from '../../utils/buyNowStorage';
import { formatCurrency } from '../../utils/formatCurrency';

const valueOf = (source, ...keys) => keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null && value !== '');

const normalizeOption = (item, idKeys, nameKeys) => ({
  id: valueOf(item, ...idKeys),
  name: valueOf(item, ...nameKeys),
});

const normalizeDetail = (item) => ({
  id: valueOf(item, 'productDetail_Id', 'ProductDetail_Id'),
  sizeId: valueOf(item, 'size_Id', 'Size_Id'),
  variantId: valueOf(item, 'variants_Id', 'Variants_Id'),
  quantity: Number(valueOf(item, 'quantity', 'Quantity') || 0),
});

const AddToCartModal = ({ product, mode = 'cart', onClose, onAdded }) => {
  const navigate = useNavigate();
  const isBuyNow = mode === 'buy-now';
  const productId = valueOf(product, 'id', 'productId', 'product_Id', 'Product_Id');
  const [productDetail, setProductDetail] = useState(null);
  const [sizeId, setSizeId] = useState('');
  const [variantId, setVariantId] = useState('');
  const [quantity, setQuantity] = useState(1);
  const [loading, setLoading] = useState(() => Boolean(productId));
  const [saving, setSaving] = useState(false);
  const [message, setMessage] = useState(() => (productId ? '' : 'Không xác định được sản phẩm để thêm vào giỏ hàng.'));

  useEffect(() => {
    let ignore = false;

    const loadProductDetail = async () => {
      setLoading(true);
      setMessage('');

      try {
        const data = await getProductById(productId);
        if (!ignore) {
          setProductDetail(data);
        }
      } catch (error) {
        if (!ignore) setMessage(error.message);
      } finally {
        if (!ignore) setLoading(false);
      }
    };

    if (productId) loadProductDetail();

    return () => {
      ignore = true;
    };
  }, [productId]);

  const sizes = useMemo(
    () => (valueOf(productDetail, 'availableSizes', 'AvailableSizes') || []).map((item) => normalizeOption(item, ['size_Id', 'Size_Id'], ['size_Name', 'Size_Name'])).filter((item) => item.id),
    [productDetail],
  );

  const variants = useMemo(
    () =>
      (valueOf(productDetail, 'availableVariants', 'AvailableVariants') || [])
        .map((item) => normalizeOption(item, ['variants_Id', 'Variants_Id'], ['variants_Name', 'Variants_Name']))
        .filter((item) => item.id),
    [productDetail],
  );

  const details = useMemo(() => (valueOf(productDetail, 'productDetailsJson', 'ProductDetailsJson') || []).map(normalizeDetail), [productDetail]);

  const selectedDetail = useMemo(
    () => details.find((detail) => String(detail.sizeId) === String(sizeId) && String(detail.variantId) === String(variantId)),
    [details, sizeId, variantId],
  );

  const stockQuantity = selectedDetail?.quantity ?? null;
  const hasAttributes = sizes.length > 0 && variants.length > 0 && details.length > 0;
  const hasAnyStock = details.some((detail) => detail.quantity > 0);
  const unavailableMessage = !hasAttributes
    ? 'Sản phẩm này chưa có size/màu để chọn nên chưa thể thêm vào giỏ hàng.'
    : !hasAnyStock
      ? 'Sản phẩm này hiện không còn hàng.'
      : '';
  const canSubmit = Boolean(!unavailableMessage && sizeId && variantId && Number(quantity) > 0 && selectedDetail && stockQuantity > 0);
  const imageUrl = buildAssetUrl(valueOf(productDetail, 'imageUrl', 'ImageUrl')) || product.imageUrl;
  const productName = valueOf(productDetail, 'product_Name', 'Product_Name') || product.name;
  const price = valueOf(productDetail, 'finalPrice', 'FinalPrice') || product.finalPrice;

  const handleSubmit = async (event) => {
    event.preventDefault();

    if (!isBuyNow && !getAuthUser()?.token) {
      navigate('/login');
      return;
    }

    if (!canSubmit) {
      setMessage(unavailableMessage || 'Vui lòng chọn size, màu và số lượng hợp lệ.');
      return;
    }

    setSaving(true);
    setMessage('');

    try {
      if (isBuyNow) {
        const selectedSize = sizes.find((size) => String(size.id) === String(sizeId));
        const selectedVariant = variants.find((variant) => String(variant.id) === String(variantId));

        saveBuyNowItem({
          productDetailId: selectedDetail.id,
          productId: Number(productId),
          productName,
          imageUrl,
          sizeName: selectedSize?.name || '',
          variantName: selectedVariant?.name || '',
          quantity: Number(quantity),
          unitPrice: Number(price || 0),
          totalPrice: Number(price || 0) * Number(quantity),
        });
        onClose();
        navigate('/checkout?mode=buy-now');
        return;
      }

      await addToCart({
        productId,
        sizeId,
        variantId,
        quantity,
      });
      onAdded?.('Đã thêm sản phẩm vào giỏ hàng.');
      onClose();
    } catch (error) {
      setMessage(error.message);
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4">
      <form onSubmit={handleSubmit} className="w-full max-w-xl overflow-hidden rounded-2xl bg-white shadow-2xl">
        <div className="flex items-center justify-between border-b border-slate-200 px-5 py-4">
          <div>
            <p className="text-xs font-bold uppercase tracking-wide text-slate-500">{isBuyNow ? 'Mua ngay' : 'Thêm vào giỏ hàng'}</p>
            <h2 className="text-xl font-black text-slate-950">{productName}</h2>
          </div>
          <button type="button" onClick={onClose} className="rounded-lg p-2 text-slate-500 hover:bg-slate-100">
            <X className="h-5 w-5" />
          </button>
        </div>

        <div className="p-5">
          <div className="mb-5 flex gap-4">
            <div className="flex h-24 w-24 shrink-0 items-center justify-center overflow-hidden rounded-xl bg-slate-100">
              {imageUrl ? <img src={imageUrl} alt={productName} className="h-full w-full object-cover" /> : <ShoppingCart className="h-8 w-8 text-slate-400" />}
            </div>
            <div>
              <p className="text-lg font-black text-slate-950">{formatCurrency(price)}</p>
              <p className="mt-1 text-sm font-semibold text-slate-500">{product.brandName}</p>
              <p className="text-sm text-slate-500">{product.categoryName}</p>
            </div>
          </div>

          {(message || (!loading && unavailableMessage)) && (
            <div className="mb-4 flex gap-2 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm font-semibold whitespace-pre-line text-red-700">
              <AlertCircle className="mt-0.5 h-4 w-4 shrink-0" />
              <span>{message || unavailableMessage}</span>
            </div>
          )}

          {loading ? (
            <div className="h-40 animate-pulse rounded-xl bg-slate-100" />
          ) : (
            <div className="space-y-5">
              <div>
                <span className="mb-2 block text-sm font-bold text-slate-700">Size</span>
                <div className="flex flex-wrap gap-2">
                  {sizes.length > 0 ? (
                    sizes.map((size) => (
                      <button
                        key={size.id}
                        type="button"
                        onClick={() => setSizeId(size.id)}
                        disabled={!hasAnyStock}
                        className={`h-10 min-w-12 rounded-lg border px-3 text-sm font-black transition disabled:cursor-not-allowed disabled:opacity-50 ${
                          String(sizeId) === String(size.id) ? 'border-slate-950 bg-slate-950 text-white' : 'border-slate-300 bg-white text-slate-700 hover:border-slate-950'
                        }`}
                      >
                        {size.name}
                      </button>
                    ))
                  ) : (
                    <span className="text-sm font-semibold text-slate-500">Chưa có size cho sản phẩm này.</span>
                  )}
                </div>
              </div>

              <div>
                <span className="mb-2 block text-sm font-bold text-slate-700">Màu/Biến thể</span>
                <div className="flex flex-wrap gap-2">
                  {variants.length > 0 ? (
                    variants.map((variant) => (
                      <button
                        key={variant.id}
                        type="button"
                        onClick={() => setVariantId(variant.id)}
                        disabled={!hasAnyStock}
                        className={`h-10 rounded-lg border px-3 text-sm font-black transition disabled:cursor-not-allowed disabled:opacity-50 ${
                          String(variantId) === String(variant.id) ? 'border-indigo-600 bg-indigo-50 text-indigo-700' : 'border-slate-300 bg-white text-slate-700 hover:border-slate-950'
                        }`}
                      >
                        {variant.name}
                      </button>
                    ))
                  ) : (
                    <span className="text-sm font-semibold text-slate-500">Chưa có màu/biến thể cho sản phẩm này.</span>
                  )}
                </div>
              </div>

              <div className="flex flex-col gap-3 rounded-xl border border-slate-200 bg-slate-50 p-4 sm:flex-row sm:items-center sm:justify-between">
                <div>
                  <span className="mb-1 block text-sm font-bold text-slate-700">Số lượng</span>
                  <div className="flex items-center gap-2 text-sm font-bold">
                    <PackageCheck className="h-4 w-4 text-emerald-600" />
                    {sizeId && variantId ? (
                      selectedDetail ? (
                        <span className={stockQuantity > 0 ? 'rounded-md bg-emerald-100 px-2.5 py-1 text-emerald-700' : 'rounded-md bg-red-100 px-2.5 py-1 text-red-700'}>Trong kho: {stockQuantity}</span>
                      ) : (
                        <span className="rounded-md bg-red-100 px-2.5 py-1 text-red-700">Không có cấu hình này</span>
                      )
                    ) : (
                      <span className="rounded-md bg-slate-200 px-2.5 py-1 text-slate-600">Chọn size và màu</span>
                    )}
                  </div>
                </div>

                <input
                  type="number"
                  min="1"
                  max={stockQuantity || undefined}
                  value={quantity}
                  disabled={!hasAnyStock}
                  onChange={(event) => {
                    const nextValue = event.target.value;
                    const nextNumber = Number(nextValue);

                    if (stockQuantity !== null && nextNumber > stockQuantity) {
                      setQuantity(stockQuantity);
                      return;
                    }

                    setQuantity(nextValue);
                  }}
                  className="h-11 w-full rounded-lg border border-slate-300 px-3 font-black outline-none focus:border-slate-950 disabled:bg-slate-100 sm:w-28"
                />
              </div>
            </div>
          )}
        </div>

        <div className="flex justify-end gap-3 border-t border-slate-200 px-5 py-4">
          <button type="button" onClick={onClose} className="h-10 rounded-lg border border-slate-300 px-4 text-sm font-bold text-slate-700">
            Hủy
          </button>
          <button type="submit" disabled={loading || saving || !canSubmit} className="h-10 rounded-lg bg-slate-950 px-5 text-sm font-bold text-white disabled:opacity-50">
            <span className="inline-flex items-center gap-2">
              {isBuyNow ? <ShoppingBag className="h-4 w-4" /> : <ShoppingCart className="h-4 w-4" />}
              {saving ? 'Đang xử lý...' : isBuyNow ? 'Tiếp tục thanh toán' : 'Thêm vào giỏ hàng'}
            </span>
          </button>
        </div>
      </form>
    </div>
  );
};

export default AddToCartModal;
