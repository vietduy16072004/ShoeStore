import { ArrowLeft, PackageCheck, ShoppingBag } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { Link, Navigate, useNavigate, useParams } from 'react-router-dom';
import { getCart, updateCartItem } from '../../api/cartApi';
import { getProductById } from '../../api/productApi';
import { buildAssetUrl } from '../../api/request';
import CatalogHeader from '../../components/catalog/CatalogHeader';
import Toast from '../../components/toast/Toast';
import { getAuthUser } from '../../utils/authStorage';
import { formatCurrency } from '../../utils/formatCurrency';

const valueOf = (source, ...keys) => keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null);

const extractCartItems = (data) => {
  if (Array.isArray(data)) return data;
  if (Array.isArray(data?.data)) return data.data;
  if (Array.isArray(data?.items)) return data.items;
  if (Array.isArray(data?.Items)) return data.Items;
  if (Array.isArray(data?.$values)) return data.$values;
  if (Array.isArray(data?.data?.$values)) return data.data.$values;
  return [];
};

const normalizeCartItem = (item) => ({
  cartId: valueOf(item, 'cart_Id', 'Cart_Id'),
  productId: valueOf(item, 'product_Id', 'Product_Id'),
  productName: valueOf(item, 'product_Name', 'Product_Name'),
  imageUrl: buildAssetUrl(valueOf(item, 'imageUrl', 'ImageUrl')),
  sizeId: valueOf(item, 'size_Id', 'Size_Id'),
  sizeName: valueOf(item, 'size_Name', 'Size_Name'),
  variantId: valueOf(item, 'variants_Id', 'Variants_Id'),
  variantName: valueOf(item, 'variants_Name', 'Variants_Name'),
  quantity: Number(valueOf(item, 'quantity', 'Quantity') || 1),
  unitPrice: Number(valueOf(item, 'unitPrice', 'UnitPrice') || 0),
});

const normalizeOption = (item, idKeys, nameKeys) => ({
  id: valueOf(item, ...idKeys),
  name: valueOf(item, ...nameKeys),
});

const normalizeDetail = (item) => ({
  sizeId: valueOf(item, 'size_Id', 'Size_Id'),
  variantId: valueOf(item, 'variants_Id', 'Variants_Id'),
  quantity: Number(valueOf(item, 'quantity', 'Quantity') || 0),
});

const EditCartPage = () => {
  const { cartId } = useParams();
  const navigate = useNavigate();
  const [cartItem, setCartItem] = useState(null);
  const [productDetail, setProductDetail] = useState(null);
  const [sizeId, setSizeId] = useState('');
  const [variantId, setVariantId] = useState('');
  const [quantity, setQuantity] = useState(1);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [toast, setToast] = useState({ message: '', type: 'error' });

  const authUser = getAuthUser();

  useEffect(() => {
    let ignore = false;

    const loadCartItem = async () => {
      setLoading(true);

      try {
        const data = await getCart();
        const foundItem = extractCartItems(data).map(normalizeCartItem).find((item) => String(item.cartId) === String(cartId));

        if (!foundItem) {
          throw new Error('Không tìm thấy sản phẩm trong giỏ hàng.');
        }

        const productData = await getProductById(foundItem.productId);

        if (!ignore) {
          setCartItem(foundItem);
          setProductDetail(productData);
          setSizeId(foundItem.sizeId);
          setVariantId(foundItem.variantId);
          setQuantity(foundItem.quantity);
        }
      } catch (error) {
        if (!ignore) setToast({ message: error.message, type: 'error' });
      } finally {
        if (!ignore) setLoading(false);
      }
    };

    if (authUser?.token) loadCartItem();

    return () => {
      ignore = true;
    };
  }, [authUser?.token, cartId]);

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

  if (!authUser?.token) {
    return <Navigate to="/login" replace />;
  }

  const stockQuantity = selectedDetail?.quantity ?? null;
  const productName = valueOf(productDetail, 'product_Name', 'Product_Name') || cartItem?.productName;
  const imageUrl = buildAssetUrl(valueOf(productDetail, 'imageUrl', 'ImageUrl')) || cartItem?.imageUrl;
  const price = valueOf(productDetail, 'finalPrice', 'FinalPrice') || cartItem?.unitPrice;
  const canSubmit = Boolean(sizeId && variantId && selectedDetail && stockQuantity > 0 && Number(quantity) > 0);

  const handleSubmit = async (event) => {
    event.preventDefault();
    setSaving(true);
    setToast({ message: '', type: 'error' });

    try {
      await updateCartItem({
        cartId,
        sizeId,
        variantId,
        quantity,
      });
      navigate('/cart');
    } catch (error) {
      setToast({ message: error.message, type: 'error' });
    } finally {
      setSaving(false);
    }
  };

  return (
    <main className="min-h-screen bg-slate-50 text-slate-950">
      <CatalogHeader />

      <section className="mx-auto max-w-4xl px-4 py-8 sm:px-6 lg:px-8">
        <Link to="/cart" className="mb-5 inline-flex items-center gap-2 text-sm font-bold text-slate-600 hover:text-slate-950">
          <ArrowLeft className="h-4 w-4" />
          Quay lại giỏ hàng
        </Link>

        <div className="rounded-xl border border-slate-200 bg-white">
          <div className="border-b border-slate-200 px-5 py-4">
            <p className="text-sm font-bold uppercase tracking-wide text-slate-500">Giỏ hàng</p>
            <h1 className="text-2xl font-black">Chỉnh sửa sản phẩm</h1>
          </div>

          {loading ? (
            <div className="m-5 h-80 animate-pulse rounded-xl bg-slate-100" />
          ) : (
            <form onSubmit={handleSubmit} className="p-5">
              <div className="mb-6 flex gap-4">
                <div className="flex h-28 w-28 shrink-0 items-center justify-center overflow-hidden rounded-xl bg-slate-100">
                  {imageUrl ? <img src={imageUrl} alt={productName} className="h-full w-full object-cover" /> : <ShoppingBag className="h-9 w-9 text-slate-400" />}
                </div>
                <div>
                  <h2 className="text-xl font-black">{productName}</h2>
                  <p className="mt-2 text-lg font-black text-slate-950">{formatCurrency(price)}</p>
                  <p className="mt-1 text-sm font-semibold text-slate-500">Chọn lại size, màu và số lượng cho sản phẩm này.</p>
                </div>
              </div>

              <div className="space-y-5">
                <div>
                  <span className="mb-2 block text-sm font-bold text-slate-700">Size</span>
                  <div className="flex flex-wrap gap-2">
                    {sizes.map((size) => (
                      <button
                        key={size.id}
                        type="button"
                        onClick={() => setSizeId(size.id)}
                        className={`h-10 min-w-12 rounded-lg border px-3 text-sm font-black transition ${
                          String(sizeId) === String(size.id) ? 'border-slate-950 bg-slate-950 text-white' : 'border-slate-300 bg-white text-slate-700 hover:border-slate-950'
                        }`}
                      >
                        {size.name}
                      </button>
                    ))}
                  </div>
                </div>

                <div>
                  <span className="mb-2 block text-sm font-bold text-slate-700">Màu/Biến thể</span>
                  <div className="flex flex-wrap gap-2">
                    {variants.map((variant) => (
                      <button
                        key={variant.id}
                        type="button"
                        onClick={() => setVariantId(variant.id)}
                        className={`h-10 rounded-lg border px-3 text-sm font-black transition ${
                          String(variantId) === String(variant.id)
                            ? 'border-indigo-600 bg-indigo-50 text-indigo-700'
                            : 'border-slate-300 bg-white text-slate-700 hover:border-slate-950'
                        }`}
                      >
                        {variant.name}
                      </button>
                    ))}
                  </div>
                </div>

                <div className="rounded-xl border border-slate-200 bg-slate-50 p-4">
                  <div className="flex items-center gap-2 text-sm font-bold text-slate-700">
                    <PackageCheck className="h-4 w-4 text-emerald-600" />
                    {sizeId && variantId ? (
                      selectedDetail ? (
                        <span>Tồn kho hiện tại: {stockQuantity}</span>
                      ) : (
                        <span className="text-red-600">Không có mẫu size/màu này.</span>
                      )
                    ) : (
                      <span>Chọn size và màu để xem tồn kho.</span>
                    )}
                  </div>
                </div>

                <label>
                  <span className="mb-1 block text-sm font-bold text-slate-700">Số lượng</span>
                  <input
                    type="number"
                    value={quantity}
                    onChange={(event) => {
                      const nextValue = event.target.value;
                      const nextNumber = Number(nextValue);

                      if (stockQuantity !== null && nextNumber > stockQuantity) {
                        setQuantity(stockQuantity);
                        return;
                      }

                      setQuantity(nextValue);
                    }}
                    className="h-11 w-full rounded-lg border border-slate-300 px-3 outline-none focus:border-slate-950"
                  />
                </label>
              </div>

              <div className="mt-6 flex justify-end gap-3 border-t border-slate-200 pt-5">
                <Link to="/cart" className="flex h-11 items-center rounded-lg border border-slate-300 px-4 text-sm font-bold text-slate-700">
                  Hủy
                </Link>
                <button type="submit" disabled={saving || !canSubmit} className="h-11 rounded-lg bg-slate-950 px-5 text-sm font-bold text-white disabled:opacity-50">
                  {saving ? 'Đang lưu...' : 'Lưu thay đổi'}
                </button>
              </div>
            </form>
          )}
        </div>
      </section>

      <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: 'error' })} />
    </main>
  );
};

export default EditCartPage;
