import { AlertTriangle, Edit3, Package, ShoppingBag, Trash2 } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { Link, Navigate, useNavigate } from 'react-router-dom';
import { getCart, removeCartItem } from '../../api/cartApi';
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

const normalizeCartItem = (item) => {
  const quantity = Number(valueOf(item, 'quantity', 'Quantity') || 0);
  const stockAvailable = Number(valueOf(item, 'stockAvailable', 'StockAvailable') || 0);
  const availability = valueOf(item, 'isAvailable', 'IsAvailable');
  const isAvailable = availability === undefined || availability === null
    ? stockAvailable > 0 && quantity <= stockAvailable
    : availability === true || String(availability).toLowerCase() === 'true';

  return {
    cartId: valueOf(item, 'cart_Id', 'Cart_Id'),
    productDetailId: valueOf(item, 'productDetail_Id', 'ProductDetail_Id'),
    productId: valueOf(item, 'product_Id', 'Product_Id'),
    productName: valueOf(item, 'product_Name', 'Product_Name'),
    imageUrl: buildAssetUrl(valueOf(item, 'imageUrl', 'ImageUrl')),
    sizeId: valueOf(item, 'size_Id', 'Size_Id'),
    sizeName: valueOf(item, 'size_Name', 'Size_Name'),
    variantId: valueOf(item, 'variants_Id', 'Variants_Id'),
    variantName: valueOf(item, 'variants_Name', 'Variants_Name'),
    quantity,
    stockAvailable,
    isAvailable,
    availabilityMessage:
      valueOf(item, 'availabilityMessage', 'AvailabilityMessage') ||
      (stockAvailable <= 0
        ? 'Sản phẩm đã hết hàng.'
        : `Chỉ còn ${stockAvailable} sản phẩm trong kho. Vui lòng cập nhật lại số lượng.`),
    unitPrice: Number(valueOf(item, 'unitPrice', 'UnitPrice') || 0),
    totalPrice: Number(valueOf(item, 'totalPrice', 'TotalPrice') || 0),
  };
};

const CartItemRow = ({ item, unavailable = false, onEdit, onDelete }) => (
  <div
    className={`grid gap-4 border-b p-4 last:border-b-0 md:grid-cols-[96px_1fr_auto] md:items-center ${
      unavailable ? 'border-red-100 bg-red-50/40' : 'border-slate-200'
    }`}
  >
    <div className="flex h-24 w-24 items-center justify-center overflow-hidden rounded-lg bg-slate-100">
      {item.imageUrl ? <img src={item.imageUrl} alt={item.productName} className="h-full w-full object-cover" /> : <Package className="h-8 w-8 text-slate-400" />}
    </div>

    <div>
      <div className="flex flex-wrap items-center gap-2">
        <h2 className="text-lg font-black">{item.productName}</h2>
        {unavailable && <span className="rounded-md bg-red-100 px-2 py-1 text-xs font-black text-red-700">Không thể thanh toán</span>}
      </div>
      <div className="mt-2 flex flex-wrap gap-2 text-sm font-semibold text-slate-600">
        <span className="rounded-lg bg-slate-100 px-3 py-1">Size: {item.sizeName}</span>
        <span className="rounded-lg bg-slate-100 px-3 py-1">Màu: {item.variantName}</span>
        <span className="rounded-lg bg-slate-100 px-3 py-1">SL: {item.quantity}</span>
        <span className={`rounded-lg px-3 py-1 ${unavailable ? 'bg-red-100 text-red-700' : 'bg-emerald-50 text-emerald-700'}`}>
          Kho: {item.stockAvailable}
        </span>
      </div>
      {unavailable && (
        <p className="mt-3 flex items-center gap-2 text-sm font-bold text-red-700">
          <AlertTriangle className="h-4 w-4 shrink-0" />
          {item.availabilityMessage}
        </p>
      )}
      <p className="mt-3 text-sm text-slate-500">Đơn giá: {formatCurrency(item.unitPrice)}</p>
    </div>

    <div className="flex items-center justify-between gap-3 md:flex-col md:items-end">
      <p className="text-lg font-black">{formatCurrency(item.totalPrice)}</p>
      <div className="flex gap-2">
        <button
          type="button"
          onClick={() => onEdit(item.cartId)}
          className="flex h-10 w-10 items-center justify-center rounded-lg border border-slate-300 text-slate-700 transition hover:border-slate-950 hover:text-slate-950"
          aria-label="Sửa sản phẩm trong giỏ hàng"
        >
          <Edit3 className="h-4 w-4" />
        </button>
        <button
          type="button"
          onClick={() => onDelete(item.cartId)}
          className="flex h-10 w-10 items-center justify-center rounded-lg border border-red-200 text-red-600 transition hover:bg-red-50"
          aria-label="Xóa sản phẩm khỏi giỏ hàng"
        >
          <Trash2 className="h-4 w-4" />
        </button>
      </div>
    </div>
  </div>
);

const CartPage = () => {
  const navigate = useNavigate();
  const [items, setItems] = useState([]);
  const [loading, setLoading] = useState(true);
  const [toast, setToast] = useState({ message: '', type: 'error' });

  const authUser = getAuthUser();

  useEffect(() => {
    let ignore = false;

    const loadCart = async () => {
      setLoading(true);

      try {
        const data = await getCart();
        if (!ignore) {
          setItems(extractCartItems(data).map(normalizeCartItem));
        }
      } catch (error) {
        if (!ignore) setToast({ message: error.message, type: 'error' });
      } finally {
        if (!ignore) setLoading(false);
      }
    };

    if (authUser?.token) loadCart();

    return () => {
      ignore = true;
    };
  }, [authUser?.token]);

  const availableItems = useMemo(() => items.filter((item) => item.isAvailable), [items]);
  const unavailableItems = useMemo(() => items.filter((item) => !item.isAvailable), [items]);
  const cartTotal = useMemo(() => availableItems.reduce((sum, item) => sum + item.totalPrice, 0), [availableItems]);
  const availableQuantity = useMemo(() => availableItems.reduce((sum, item) => sum + item.quantity, 0), [availableItems]);

  if (!authUser?.token) {
    return <Navigate to="/login" replace />;
  }

  const handleDelete = async (cartId) => {
    const confirmed = window.confirm('Bạn có chắc muốn xóa sản phẩm này khỏi giỏ hàng?');
    if (!confirmed) return;

    try {
      await removeCartItem(cartId);
      setItems((current) => current.filter((item) => String(item.cartId) !== String(cartId)));
      setToast({ message: 'Đã xóa sản phẩm khỏi giỏ hàng.', type: 'success' });
    } catch (error) {
      setToast({ message: error.message, type: 'error' });
    }
  };

  return (
    <main className="min-h-screen bg-slate-50 text-slate-950">
      <CatalogHeader />

      <section className="mx-auto max-w-7xl px-4 py-8 sm:px-6 lg:px-8">
        <div className="mb-6 flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between">
          <div>
            <p className="text-sm font-bold uppercase tracking-wide text-slate-500">Shoe Store</p>
            <h1 className="text-3xl font-black">Giỏ hàng</h1>
          </div>

          <Link
            to="/"
            className="flex h-11 items-center justify-center rounded-lg border border-slate-300 px-4 text-sm font-bold text-slate-700 transition hover:border-slate-950 hover:text-slate-950"
          >
            Tiếp tục mua hàng
          </Link>
        </div>

        {loading ? (
          <div className="h-80 animate-pulse rounded-xl border border-slate-200 bg-white" />
        ) : (
          <div className="space-y-6">
            {availableItems.length > 0 ? (
              <div className="grid gap-6 lg:grid-cols-[1fr_340px]">
                <div className="overflow-hidden rounded-xl border border-slate-200 bg-white">
                  {availableItems.map((item) => (
                    <CartItemRow
                      key={item.cartId}
                      item={item}
                      onEdit={(cartId) => navigate(`/cart/${cartId}/edit`)}
                      onDelete={handleDelete}
                    />
                  ))}
                </div>

                <aside className="h-fit rounded-xl border border-slate-200 bg-white p-5">
                  <h2 className="text-lg font-black">Tóm tắt đơn hàng</h2>
                  <div className="mt-5 space-y-3 text-sm font-semibold text-slate-600">
                    <div className="flex justify-between">
                      <span>Số sản phẩm</span>
                      <span>{availableQuantity}</span>
                    </div>
                    <div className="flex justify-between border-t border-slate-200 pt-3 text-base font-black text-slate-950">
                      <span>Tạm tính</span>
                      <span>{formatCurrency(cartTotal)}</span>
                    </div>
                  </div>
                  <button
                    type="button"
                    onClick={() => navigate('/checkout')}
                    className="mt-5 flex h-11 w-full items-center justify-center rounded-lg bg-slate-950 px-4 text-sm font-black text-white transition hover:bg-slate-800"
                  >
                    Thanh toán
                  </button>
                  {unavailableItems.length > 0 && (
                    <p className="mt-3 text-xs font-semibold leading-5 text-slate-500">
                      Sản phẩm hết hoặc thiếu tồn kho không được tính vào đơn hàng.
                    </p>
                  )}
                </aside>
              </div>
            ) : (
              <div className="rounded-xl border border-slate-200 bg-white px-6 py-16 text-center">
                <ShoppingBag className="mx-auto h-14 w-14 text-slate-300" />
                <h2 className="mt-4 text-xl font-black">Giỏ hàng đang trống</h2>
                <p className="mt-2 text-sm text-slate-500">
                  {unavailableItems.length
                    ? 'Hiện không có sản phẩm còn đủ tồn kho để thanh toán.'
                    : 'Chọn một đôi giày phù hợp rồi thêm vào giỏ hàng để tiếp tục.'}
                </p>
              </div>
            )}

            {unavailableItems.length > 0 && (
              <section className="overflow-hidden rounded-xl border border-red-200 bg-white">
                <div className="flex items-center gap-3 border-b border-red-100 bg-red-50 px-5 py-4">
                  <AlertTriangle className="h-5 w-5 text-red-600" />
                  <div>
                    <h2 className="font-black text-red-800">Sản phẩm hết hàng</h2>
                    <p className="text-sm font-semibold text-red-700">Các sản phẩm này sẽ không được đưa vào đơn thanh toán.</p>
                  </div>
                </div>
                {unavailableItems.map((item) => (
                  <CartItemRow
                    key={item.cartId}
                    item={item}
                    unavailable
                    onEdit={(cartId) => navigate(`/cart/${cartId}/edit`)}
                    onDelete={handleDelete}
                  />
                ))}
              </section>
            )}
          </div>
        )}
      </section>

      <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: 'error' })} />
    </main>
  );
};

export default CartPage;
