import { CreditCard, MapPin, Package, ShoppingBag, Tag, X } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { getCart } from '../../api/cartApi';
import { buyNow as placeBuyNowOrder, placeOrder } from '../../api/checkoutApi';
import { calculateShippingFee, getDistricts, getProvinces, getWards } from '../../api/locationApi';
import { buildAssetUrl } from '../../api/request';
import { getUserProfile } from '../../api/authApi';
import { validateVoucher } from '../../api/voucherApi';
import CatalogHeader from '../../components/catalog/CatalogHeader';
import Toast from '../../components/toast/Toast';
import { getAuthUser } from '../../utils/authStorage';
import { clearBuyNowItem, getBuyNowItem } from '../../utils/buyNowStorage';
import { formatCurrency } from '../../utils/formatCurrency';
import { getVnpayCheckoutDraft, getVnpayCheckoutMode, saveVnpayCheckoutMode } from '../../utils/vnpayCheckoutStorage';

const valueOf = (source, ...keys) => keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null && value !== '');

const extractArray = (data) => {
  if (Array.isArray(data)) return data;
  if (Array.isArray(data?.$values)) return data.$values;
  if (Array.isArray(data?.data)) return data.data;
  if (Array.isArray(data?.data?.$values)) return data.data.$values;
  return [];
};

const normalizeCartItem = (item) => {
  const quantity = Number(valueOf(item, 'quantity', 'Quantity') || 0);
  const stockAvailable = Number(valueOf(item, 'stockAvailable', 'StockAvailable') || 0);
  const availability = valueOf(item, 'isAvailable', 'IsAvailable');

  return {
    cartId: valueOf(item, 'cart_Id', 'Cart_Id'),
    productName: valueOf(item, 'product_Name', 'Product_Name') || 'Sản phẩm',
    imageUrl: buildAssetUrl(valueOf(item, 'imageUrl', 'ImageUrl')),
    sizeName: valueOf(item, 'size_Name', 'Size_Name'),
    variantName: valueOf(item, 'variants_Name', 'Variants_Name'),
    quantity,
    stockAvailable,
    isAvailable:
      availability === undefined || availability === null
        ? stockAvailable > 0 && quantity <= stockAvailable
        : availability === true || String(availability).toLowerCase() === 'true',
    totalPrice: Number(valueOf(item, 'totalPrice', 'TotalPrice') || 0),
  };
};

const normalizeBuyNowItem = (item) => ({
  cartId: `buy-now-${item.productDetailId}`,
  productDetailId: Number(item.productDetailId),
  productId: Number(item.productId),
  productName: item.productName || 'Sản phẩm',
  imageUrl: item.imageUrl || '',
  sizeName: item.sizeName || '',
  variantName: item.variantName || '',
  quantity: Number(item.quantity || 0),
  stockAvailable: Number(item.quantity || 0),
  isAvailable: true,
  totalPrice: Number(item.totalPrice || 0),
});

const normalizeProvince = (province) => ({
  id: valueOf(province, 'ProvinceID', 'provinceID', 'province_id', 'ProvinceId'),
  name: valueOf(province, 'ProvinceName', 'provinceName', 'province_name', 'Name'),
});

const normalizeDistrict = (district) => ({
  id: valueOf(district, 'DistrictID', 'districtID', 'district_id', 'DistrictId'),
  name: valueOf(district, 'DistrictName', 'districtName', 'district_name', 'Name'),
});

const normalizeWard = (ward) => ({
  code: valueOf(ward, 'WardCode', 'wardCode', 'ward_code', 'Code'),
  name: valueOf(ward, 'WardName', 'wardName', 'ward_name', 'Name'),
});

const CheckoutPage = () => {
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const authUser = getAuthUser();
  const vnpayReturnStatus = searchParams.get('vnpay');
  const isVnpayReturn = vnpayReturnStatus === 'cancelled' || vnpayReturnStatus === 'failed';
  const [vnpayCheckoutMode] = useState(() => getVnpayCheckoutMode());
  const [vnpayCheckoutDraft] = useState(() => (isVnpayReturn ? getVnpayCheckoutDraft() : null));
  const isBuyNow = searchParams.get('mode') === 'buy-now' || (isVnpayReturn && vnpayCheckoutMode === 'buy-now');
  const [buyNowItem] = useState(() => getBuyNowItem());
  const [items, setItems] = useState([]);
  const [provinces, setProvinces] = useState([]);
  const [districts, setDistricts] = useState([]);
  const [wards, setWards] = useState([]);
  const [loading, setLoading] = useState(true);
  const [submitting, setSubmitting] = useState(false);
  const [shippingLoading, setShippingLoading] = useState(false);
  const [voucherLoading, setVoucherLoading] = useState(false);
  const [voucherInput, setVoucherInput] = useState(() => vnpayCheckoutDraft?.voucherCode || '');
  const [appliedVoucher, setAppliedVoucher] = useState(null);
  const [toast, setToast] = useState(() => ({
    message: isVnpayReturn ? searchParams.get('message') || 'Bạn đã hủy thanh toán VNPay. Đơn hàng chưa được tạo.' : '',
    type: 'error',
  }));
  const [form, setForm] = useState({
    fullname: vnpayCheckoutDraft?.fullname || authUser?.fullname || '',
    phoneNumber: vnpayCheckoutDraft?.phoneNumber || '',
    email: vnpayCheckoutDraft?.email || '',
    address: vnpayCheckoutDraft?.address || '',
    provinceId: vnpayCheckoutDraft?.provinceId || '',
    districtId: vnpayCheckoutDraft?.districtId || '',
    wardCode: vnpayCheckoutDraft?.wardCode || '',
    shippingFee: Number(vnpayCheckoutDraft?.shippingFee || 0),
    note: vnpayCheckoutDraft?.note || '',
    paymentMethod: vnpayCheckoutDraft?.paymentMethod || 'COD',
  });

  const productTotal = useMemo(() => items.reduce((sum, item) => sum + item.totalPrice, 0), [items]);
  const totalQuantity = useMemo(() => items.reduce((sum, item) => sum + item.quantity, 0), [items]);
  const voucherDiscount = Number(appliedVoucher?.discountAmount || 0);
  const orderTotal = Math.max(0, productTotal - voucherDiscount) + Number(form.shippingFee || 0);

  useEffect(() => {
    let ignore = false;

    const loadInitialData = async () => {
      setLoading(true);

      try {
        const [cartData, provinceData, profileData] = await Promise.all([
          isBuyNow || !authUser?.token ? Promise.resolve([]) : getCart(),
          getProvinces(),
          authUser?.token ? getUserProfile(authUser.token).catch(() => null) : Promise.resolve(null),
        ]);

        if (!ignore) {
          const normalizedCartItems = isBuyNow
            ? buyNowItem
              ? [normalizeBuyNowItem(buyNowItem)]
              : []
            : extractArray(cartData).map(normalizeCartItem);
          const checkoutItems = normalizedCartItems.filter((item) => item.isAvailable);

          setItems(checkoutItems);
          if (!isBuyNow && checkoutItems.length < normalizedCartItems.length) {
            setToast({
              message: 'Sản phẩm hết hoặc thiếu tồn kho đã được loại khỏi đơn thanh toán.',
              type: 'error',
            });
          }
          setProvinces(extractArray(provinceData).map(normalizeProvince).filter((province) => province.id));

          if (profileData && !isVnpayReturn) {
            setForm((current) => ({
              ...current,
              fullname: valueOf(profileData, 'fullname', 'Fullname') || current.fullname,
              email: valueOf(profileData, 'email', 'Email') || current.email,
              phoneNumber: valueOf(profileData, 'phone', 'Phone') || current.phoneNumber,
              address: valueOf(profileData, 'address', 'Address') || current.address,
            }));
          }
        }
      } catch (error) {
        if (!ignore) setToast({ message: error.message, type: 'error' });
      } finally {
        if (!ignore) setLoading(false);
      }
    };

    loadInitialData();

    return () => {
      ignore = true;
    };
  }, [authUser?.token, buyNowItem, isBuyNow, isVnpayReturn]);

  useEffect(() => {
    let ignore = false;

    const loadDistricts = async () => {
      if (!form.provinceId) {
        setDistricts([]);
        setWards([]);
        return;
      }

      try {
        const data = await getDistricts(form.provinceId);
        if (!ignore) setDistricts(extractArray(data).map(normalizeDistrict).filter((district) => district.id));
      } catch (error) {
        if (!ignore) setToast({ message: error.message, type: 'error' });
      }
    };

    loadDistricts();

    return () => {
      ignore = true;
    };
  }, [form.provinceId]);

  useEffect(() => {
    let ignore = false;

    const loadWards = async () => {
      if (!form.districtId) {
        setWards([]);
        return;
      }

      try {
        const data = await getWards(form.districtId);
        if (!ignore) setWards(extractArray(data).map(normalizeWard).filter((ward) => ward.code));
      } catch (error) {
        if (!ignore) setToast({ message: error.message, type: 'error' });
      }
    };

    loadWards();

    return () => {
      ignore = true;
    };
  }, [form.districtId]);

  useEffect(() => {
    let ignore = false;

    const loadShippingFee = async () => {
      if (!form.districtId || !form.wardCode) {
        setForm((current) => ({ ...current, shippingFee: 0 }));
        return;
      }

      setShippingLoading(true);

      try {
        const data = await calculateShippingFee({
          districtId: form.districtId,
          wardCode: form.wardCode,
          weightInGram: Math.max(totalQuantity, 1) * 500,
        });
        const fee = Number(valueOf(data, 'fee', 'Fee', 'total', 'Total') || 0);
        if (!ignore) setForm((current) => ({ ...current, shippingFee: fee }));
      } catch (error) {
        if (!ignore) setToast({ message: error.message, type: 'error' });
      } finally {
        if (!ignore) setShippingLoading(false);
      }
    };

    loadShippingFee();

    return () => {
      ignore = true;
    };
  }, [form.districtId, form.wardCode, totalQuantity]);

  const updateField = (field, value) => {
    setForm((current) => {
      const next = { ...current, [field]: value };
      if (field === 'provinceId') {
        next.districtId = '';
        next.wardCode = '';
        next.shippingFee = 0;
      }
      if (field === 'districtId') {
        next.wardCode = '';
        next.shippingFee = 0;
      }
      return next;
    });
  };

  const validateForm = () => {
    if (!items.length) return 'Giỏ hàng đang trống.';
    if (!form.fullname.trim()) return 'Vui lòng nhập họ tên người nhận.';
    if (!form.phoneNumber.trim()) return 'Vui lòng nhập số điện thoại.';
    if (!/^[0-9]{10}$/.test(form.phoneNumber)) return 'Số điện thoại phải gồm đúng 10 chữ số.';
    if (!form.email.trim()) return 'Vui lòng nhập email.';
    if (!/^[A-Za-z0-9._%+-]+@gmail\.com$/.test(form.email.trim())) return 'Email phải sử dụng địa chỉ @gmail.com.';
    if (!form.address.trim()) return 'Vui lòng nhập địa chỉ chi tiết.';
    if (!form.provinceId) return 'Vui lòng chọn Tỉnh/Thành phố.';
    if (!form.districtId) return 'Vui lòng chọn Quận/Huyện.';
    if (!form.wardCode) return 'Vui lòng chọn Phường/Xã.';
    if (shippingLoading) return 'Vui lòng chờ hệ thống tính phí vận chuyển.';
    return '';
  };

  const handleApplyVoucher = async () => {
    if (!voucherInput.trim()) {
      setToast({ message: 'Vui lòng nhập mã voucher.', type: 'error' });
      return;
    }

    setVoucherLoading(true);
    try {
      const data = await validateVoucher({
        code: voucherInput,
        productDetailId: isBuyNow ? buyNowItem?.productDetailId : null,
        quantity: isBuyNow ? buyNowItem?.quantity : null,
      });
      const normalized = {
        code: valueOf(data, 'code', 'Code') || voucherInput.trim().toUpperCase(),
        discountAmount: Number(valueOf(data, 'discountAmount', 'DiscountAmount') || 0),
        totalAfterDiscount: Number(valueOf(data, 'totalAfterDiscount', 'TotalAfterDiscount') || 0),
      };
      setVoucherInput(normalized.code);
      setAppliedVoucher(normalized);
      setToast({ message: valueOf(data, 'message', 'Message') || `Đã áp dụng voucher ${normalized.code}.`, type: 'success' });
    } catch (error) {
      setAppliedVoucher(null);
      setToast({ message: error.message, type: 'error' });
    } finally {
      setVoucherLoading(false);
    }
  };

  const clearVoucher = () => {
    setVoucherInput('');
    setAppliedVoucher(null);
  };

  const handleSubmit = async (event) => {
    event.preventDefault();
    const validationMessage = validateForm();

    if (validationMessage) {
      setToast({ message: validationMessage, type: 'error' });
      return;
    }

    setSubmitting(true);

    try {
      const checkoutForm = {
        ...form,
        email: form.email.trim(),
        voucherCode: appliedVoucher?.code || null,
      };
      const result = isBuyNow ? await placeBuyNowOrder(checkoutForm, buyNowItem) : await placeOrder(checkoutForm);
      const paymentUrl = valueOf(result, 'paymentUrl', 'PaymentUrl');

      if (paymentUrl) {
        saveVnpayCheckoutMode(isBuyNow ? 'buy-now' : 'cart', checkoutForm);
        window.location.href = paymentUrl;
        return;
      }

      if (isBuyNow) clearBuyNowItem();

      navigate('/checkout-success', {
        replace: true,
        state: {
          message: valueOf(result, 'message', 'Message') || 'Đặt hàng thành công.',
          orderId: valueOf(result, 'orderId', 'OrderId'),
          isGuest: !authUser?.token,
        },
      });
    } catch (error) {
      setToast({ message: error.message, type: 'error' });
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <main className="min-h-screen bg-slate-50 text-slate-950">
      <CatalogHeader />
      <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: 'error' })} />

      <section className="mx-auto max-w-7xl px-4 py-8 sm:px-6 lg:px-8">
        <div className="mb-6 flex flex-col justify-between gap-4 sm:flex-row sm:items-end">
          <div>
            <p className="text-sm font-bold uppercase tracking-wide text-slate-500">Shoe Store</p>
            <h1 className="text-3xl font-black">{isBuyNow ? 'Thanh toán mua ngay' : 'Thanh toán'}</h1>
          </div>
          <Link
            to={isBuyNow && buyNowItem?.productId ? `/products/${buyNowItem.productId}` : isBuyNow ? '/' : '/cart'}
            className="flex h-11 items-center justify-center rounded-lg border border-slate-300 px-4 text-sm font-bold text-slate-700 hover:border-slate-950"
          >
            {isBuyNow ? 'Quay lại sản phẩm' : 'Quay lại giỏ hàng'}
          </Link>
        </div>

        {loading ? (
          <div className="h-96 animate-pulse rounded-xl border border-slate-200 bg-white" />
        ) : !items.length ? (
          <div className="rounded-xl border border-slate-200 bg-white px-6 py-16 text-center">
            <ShoppingBag className="mx-auto h-14 w-14 text-slate-300" />
            <h2 className="mt-4 text-xl font-black">{isBuyNow ? 'Chưa có sản phẩm mua ngay' : 'Giỏ hàng đang trống'}</h2>
            <p className="mt-2 text-sm text-slate-500">
              {isBuyNow ? 'Vui lòng chọn lại size, màu và số lượng của sản phẩm.' : 'Không có sản phẩm còn đủ tồn kho để thanh toán.'}
            </p>
            <Link
              to={isBuyNow && buyNowItem?.productId ? `/products/${buyNowItem.productId}` : isBuyNow ? '/' : '/cart'}
              className="mt-6 inline-flex h-11 items-center justify-center rounded-lg bg-slate-950 px-5 text-sm font-black text-white transition hover:bg-slate-800"
            >
              {isBuyNow ? 'Chọn lại sản phẩm' : 'Quay lại giỏ hàng'}
            </Link>
          </div>
        ) : (
          <form onSubmit={handleSubmit} className="grid gap-6 lg:grid-cols-[1fr_380px]">
            <div className="space-y-5">
              <section className="rounded-xl border border-slate-200 bg-white p-5">
                <div className="mb-4 flex items-center gap-2">
                  <MapPin className="h-5 w-5 text-slate-500" />
                  <h2 className="text-lg font-black">Thông tin giao hàng</h2>
                </div>

                <div className="grid gap-4 md:grid-cols-2">
                  <label>
                    <span className="mb-1 block text-sm font-bold text-slate-700">Họ tên người nhận</span>
                    <input value={form.fullname} onChange={(event) => updateField('fullname', event.target.value)} className="h-11 w-full rounded-lg border border-slate-300 px-3 outline-none focus:border-slate-950" />
                  </label>
                  <label>
                    <span className="mb-1 block text-sm font-bold text-slate-700">Số điện thoại</span>
                    <input
                      type="tel"
                      inputMode="numeric"
                      autoComplete="tel"
                      maxLength="10"
                      pattern="[0-9]{10}"
                      title="Số điện thoại phải gồm đúng 10 chữ số"
                      value={form.phoneNumber}
                      onChange={(event) => updateField('phoneNumber', event.target.value.replace(/\D/g, '').slice(0, 10))}
                      className="h-11 w-full rounded-lg border border-slate-300 px-3 outline-none focus:border-slate-950"
                      placeholder="Nhập 10 chữ số"
                    />
                  </label>
                  <label className="md:col-span-2">
                    <span className="mb-1 block text-sm font-bold text-slate-700">Email</span>
                    <input
                      type="email"
                      autoComplete="email"
                      pattern="^[A-Za-z0-9._%+-]+@gmail\.com$"
                      title="Email phải sử dụng địa chỉ @gmail.com"
                      value={form.email}
                      onChange={(event) => updateField('email', event.target.value)}
                      className="h-11 w-full rounded-lg border border-slate-300 px-3 outline-none focus:border-slate-950"
                      placeholder="example@gmail.com"
                    />
                  </label>
                  <label>
                    <span className="mb-1 block text-sm font-bold text-slate-700">Tỉnh/Thành phố</span>
                    <select value={form.provinceId} onChange={(event) => updateField('provinceId', event.target.value)} className="h-11 w-full rounded-lg border border-slate-300 px-3 outline-none focus:border-slate-950">
                      <option value="">Chọn tỉnh/thành phố</option>
                      {provinces.map((province) => (
                        <option key={province.id} value={province.id}>
                          {province.name}
                        </option>
                      ))}
                    </select>
                  </label>
                  <label>
                    <span className="mb-1 block text-sm font-bold text-slate-700">Quận/Huyện</span>
                    <select value={form.districtId} onChange={(event) => updateField('districtId', event.target.value)} disabled={!form.provinceId} className="h-11 w-full rounded-lg border border-slate-300 px-3 outline-none focus:border-slate-950 disabled:bg-slate-100">
                      <option value="">Chọn quận/huyện</option>
                      {districts.map((district) => (
                        <option key={district.id} value={district.id}>
                          {district.name}
                        </option>
                      ))}
                    </select>
                  </label>
                  <label>
                    <span className="mb-1 block text-sm font-bold text-slate-700">Phường/Xã</span>
                    <select value={form.wardCode} onChange={(event) => updateField('wardCode', event.target.value)} disabled={!form.districtId} className="h-11 w-full rounded-lg border border-slate-300 px-3 outline-none focus:border-slate-950 disabled:bg-slate-100">
                      <option value="">Chọn phường/xã</option>
                      {wards.map((ward) => (
                        <option key={ward.code} value={ward.code}>
                          {ward.name}
                        </option>
                      ))}
                    </select>
                  </label>
                  <label>
                    <span className="mb-1 block text-sm font-bold text-slate-700">Địa chỉ chi tiết</span>
                    <input value={form.address} onChange={(event) => updateField('address', event.target.value)} className="h-11 w-full rounded-lg border border-slate-300 px-3 outline-none focus:border-slate-950" placeholder="Số nhà, tên đường..." />
                  </label>
                  <label className="md:col-span-2">
                    <span className="mb-1 block text-sm font-bold text-slate-700">Ghi chú</span>
                    <textarea value={form.note} onChange={(event) => updateField('note', event.target.value)} rows="3" className="w-full rounded-lg border border-slate-300 px-3 py-2 outline-none focus:border-slate-950" placeholder="Ghi chú giao hàng nếu có" />
                  </label>
                </div>
              </section>

              <section className="rounded-xl border border-slate-200 bg-white p-5">
                <div className="mb-4 flex items-center gap-2">
                  <CreditCard className="h-5 w-5 text-slate-500" />
                  <h2 className="text-lg font-black">Phương thức thanh toán</h2>
                </div>
                <div className="grid gap-3 sm:grid-cols-2">
                  {['COD', 'VNPAY'].map((method) => (
                    <button
                      key={method}
                      type="button"
                      onClick={() => updateField('paymentMethod', method)}
                      className={`rounded-xl border p-4 text-left transition ${
                        form.paymentMethod === method ? 'border-slate-950 bg-slate-950 text-white' : 'border-slate-200 bg-white text-slate-700 hover:border-slate-950'
                      }`}
                    >
                      <span className="block font-black">{method === 'COD' ? 'Thanh toán khi nhận hàng' : 'Thanh toán VNPay'}</span>
                      <span className={`mt-1 block text-sm font-semibold ${form.paymentMethod === method ? 'text-slate-200' : 'text-slate-500'}`}>
                        {method === 'COD' ? 'Nhận hàng rồi thanh toán' : 'Chuyển sang cổng VNPay'}
                      </span>
                    </button>
                  ))}
                </div>
              </section>
            </div>

            <aside className="h-fit rounded-xl border border-slate-200 bg-white p-5">
              <h2 className="text-lg font-black">Tóm tắt đơn hàng</h2>
              <div className="mt-4 space-y-3">
                {items.length ? (
                  items.map((item) => (
                    <div key={item.cartId} className="flex gap-3 rounded-lg bg-slate-50 p-3">
                      <div className="flex h-16 w-16 shrink-0 items-center justify-center overflow-hidden rounded-lg bg-slate-100">
                        {item.imageUrl ? <img src={item.imageUrl} alt={item.productName} className="h-full w-full object-cover" /> : <Package className="h-6 w-6 text-slate-400" />}
                      </div>
                      <div className="min-w-0 flex-1">
                        <p className="truncate font-black">{item.productName}</p>
                        <p className="text-xs font-semibold text-slate-500">Size {item.sizeName} • {item.variantName} • SL {item.quantity}</p>
                        <p className="mt-1 text-sm font-black">{formatCurrency(item.totalPrice)}</p>
                      </div>
                    </div>
                  ))
                ) : (
                  <div className="rounded-lg bg-slate-50 px-4 py-8 text-center">
                    <ShoppingBag className="mx-auto h-10 w-10 text-slate-300" />
                    <p className="mt-3 text-sm font-bold text-slate-500">Giỏ hàng đang trống.</p>
                  </div>
                )}
              </div>

              <div className="mt-5 space-y-3 border-t border-slate-200 pt-4 text-sm font-semibold text-slate-600">
                <div className="rounded-lg border border-dashed border-emerald-300 bg-emerald-50/60 p-3">
                  <label className="mb-2 flex items-center gap-2 text-sm font-black text-emerald-800">
                    <Tag className="h-4 w-4" />
                    Voucher đơn hàng
                  </label>
                  {appliedVoucher ? (
                    <div className="flex items-center justify-between gap-3 rounded-lg bg-white px-3 py-2">
                      <div className="min-w-0">
                        <p className="truncate font-black text-slate-950">{appliedVoucher.code}</p>
                        <p className="text-xs font-bold text-emerald-700">Giảm {formatCurrency(appliedVoucher.discountAmount)}</p>
                      </div>
                      <button type="button" onClick={clearVoucher} title="Bỏ voucher" className="rounded-lg p-2 text-slate-500 hover:bg-slate-100 hover:text-red-600"><X className="h-4 w-4" /></button>
                    </div>
                  ) : (
                    <div className="flex gap-2">
                      <input value={voucherInput} onChange={(event) => setVoucherInput(event.target.value.toUpperCase().replace(/\s/g, ''))} onKeyDown={(event) => { if (event.key === 'Enter') { event.preventDefault(); handleApplyVoucher(); } }} className="h-10 min-w-0 flex-1 rounded-lg border border-slate-300 bg-white px-3 font-bold uppercase outline-none focus:border-emerald-600" placeholder="Nhập mã voucher" />
                      <button type="button" onClick={handleApplyVoucher} disabled={voucherLoading} className="h-10 shrink-0 rounded-lg bg-emerald-600 px-3 text-xs font-black text-white hover:bg-emerald-700 disabled:opacity-50">{voucherLoading ? 'Đang kiểm tra' : 'Áp dụng'}</button>
                    </div>
                  )}
                </div>
                <div className="flex justify-between">
                  <span>Tạm tính</span>
                  <span>{formatCurrency(productTotal)}</span>
                </div>
                {appliedVoucher && (
                  <div className="flex justify-between font-bold text-emerald-700">
                    <span>Voucher {appliedVoucher.code}</span>
                    <span>-{formatCurrency(voucherDiscount)}</span>
                  </div>
                )}
                <div className="flex justify-between">
                  <span>Phí vận chuyển</span>
                  <span>{shippingLoading ? 'Đang tính...' : formatCurrency(form.shippingFee)}</span>
                </div>
                <div className="flex justify-between border-t border-slate-200 pt-3 text-base font-black text-slate-950">
                  <span>Tổng thanh toán</span>
                  <span>{formatCurrency(orderTotal)}</span>
                </div>
              </div>

              <button type="submit" disabled={submitting || shippingLoading || !items.length} className="mt-5 flex h-12 w-full items-center justify-center rounded-lg bg-slate-950 px-4 text-sm font-black text-white transition hover:bg-slate-800 disabled:opacity-50">
                {submitting ? 'Đang xử lý...' : form.paymentMethod === 'VNPAY' ? 'Thanh toán VNPay' : 'Đặt hàng COD'}
              </button>
            </aside>
          </form>
        )}
      </section>
    </main>
  );
};

export default CheckoutPage;
