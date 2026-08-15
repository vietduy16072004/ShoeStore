import { ArrowLeft, CalendarDays, Clock, Search, Tag } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { getActiveSaleEvents } from '../../api/catalogApi';
import { getDiscountEventById } from '../../api/discountEventApi';
import { getPublicVouchers } from '../../api/voucherApi';
import AddToCartModal from '../../components/catalog/AddToCartModal';
import CatalogFooter from '../../components/catalog/CatalogFooter';
import CatalogHeader from '../../components/catalog/CatalogHeader';
import CatalogVoucher from '../../components/catalog/CatalogVoucher';
import ProductCard from '../../components/catalog/ProductCard';
import Toast from '../../components/toast/Toast';
import { buildImageUrl } from '../../utils/catalogMapper';

const valueOf = (source, ...keys) => keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null);

const formatDate = (value) => {
  if (!value) return '-';
  return new Intl.DateTimeFormat('vi-VN', {
    dateStyle: 'medium',
    timeStyle: 'short',
  }).format(new Date(value));
};

const getTimeLeft = (endDate) => {
  const end = new Date(endDate).getTime();
  const diff = end - Date.now();

  if (!endDate || Number.isNaN(end)) return 'Chưa xác định';
  if (diff <= 0) return 'Đã kết thúc';

  const totalMinutes = Math.floor(diff / 60000);
  const days = Math.floor(totalMinutes / 1440);
  const hours = Math.floor((totalMinutes % 1440) / 60);
  const minutes = totalMinutes % 60;

  if (days > 0) return `${days} ngày ${hours} giờ`;
  if (hours > 0) return `${hours} giờ ${minutes} phút`;
  return `${minutes} phút`;
};

const getDiscountText = (summary, detail) => {
  const display = valueOf(detail, 'discountDisplay', 'DiscountDisplay');
  if (display) return display;

  const discountValue = valueOf(summary, 'discountValue', 'DiscountValue');
  const discountType = valueOf(summary, 'discountType', 'DiscountType');
  const isPercent = Number(discountType) === 1 || String(discountType || '').toLowerCase().includes('percent');
  return isPercent ? `${discountValue}%` : `${Number(discountValue || 0).toLocaleString('vi-VN')}đ`;
};

const normalizeEventProduct = (product, eventName) => {
  const originalPrice = Number(valueOf(product, 'originalPrice', 'OriginalPrice', 'price', 'Price') || 0);
  const finalPrice = Number(valueOf(product, 'finalPrice', 'FinalPrice') || originalPrice);
  const discountPercent = originalPrice > finalPrice ? Math.round(((originalPrice - finalPrice) / originalPrice) * 100) : 0;

  return {
    id: valueOf(product, 'product_Id', 'Product_Id'),
    name: valueOf(product, 'product_Name', 'Product_Name') || 'Sản phẩm',
    originalPrice,
    finalPrice,
    discountPercent,
    imageUrl: buildImageUrl(valueOf(product, 'imageUrl', 'ImageUrl')),
    brandName: eventName,
    categoryName: valueOf(product, 'category_Name', 'Category_Name') || 'Đang giảm giá',
    status: '',
  };
};

const normalizeEvent = (summary, detail) => {
  const id =
    valueOf(summary, 'event_Id', 'Event_Id', 'id', 'Id') ||
    valueOf(detail, 'event_Id', 'Event_Id', 'id', 'Id');
  const name = valueOf(summary, 'eventName', 'EventName') || valueOf(detail, 'eventName', 'EventName') || 'Sự kiện giảm giá';
  const products = (valueOf(detail, 'products', 'Products') || valueOf(summary, 'productsInEvent', 'ProductsInEvent') || []).map((product) =>
    normalizeEventProduct(product, name),
  );

  return {
    id,
    name,
    description: valueOf(detail, 'description', 'Description') || 'Ưu đãi đang được áp dụng cho các sản phẩm trong chương trình.',
    discountText: getDiscountText(summary, detail),
    startDate: valueOf(detail, 'startDate', 'StartDate'),
    endDate: valueOf(summary, 'endDate', 'EndDate') || valueOf(detail, 'endDate', 'EndDate'),
    products,
  };
};

const EventPage = () => {
  const location = useLocation();
  const [events, setEvents] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [activeEventId, setActiveEventId] = useState('');
  const [buyNowProduct, setBuyNowProduct] = useState(null);
  const [vouchers, setVouchers] = useState([]);
  const [toast, setToast] = useState({ message: '', type: 'success' });

  useEffect(() => {
    let ignore = false;

    const loadEvents = async () => {
      setLoading(true);
      setError('');

      try {
        const [summaries, publicVouchers] = await Promise.all([getActiveSaleEvents(), getPublicVouchers(false)]);
        const details = await Promise.all(
          (summaries || []).map(async (summary) => {
            try {
              return await getDiscountEventById(valueOf(summary, 'event_Id', 'Event_Id', 'id', 'Id'));
            } catch (detailError) {
              console.error(detailError);
              return {};
            }
          }),
        );

        if (!ignore) {
          setEvents((summaries || []).map((summary, index) => normalizeEvent(summary, details[index] || {})));
          setVouchers(publicVouchers || []);
        }
      } catch (fetchError) {
        if (!ignore) setError(fetchError.message || 'Không thể tải sự kiện giảm giá.');
      } finally {
        if (!ignore) setLoading(false);
      }
    };

    loadEvents();

    return () => {
      ignore = true;
    };
  }, []);

  useEffect(() => {
    if (!loading && location.hash) {
      const target = document.querySelector(location.hash);
      if (target) {
        target.scrollIntoView({ behavior: 'smooth', block: 'start' });
      }
    }
  }, [loading, location.hash]);

  const handleEventJump = (eventId) => {
    setActiveEventId(String(eventId));
    const target = document.getElementById(`event-${eventId}`);
    if (target) target.scrollIntoView({ behavior: 'smooth', block: 'start' });
  };

  const selectedEventId = activeEventId || (location.hash.startsWith('#event-') ? location.hash.replace('#event-', '') : '');

  return (
    <main className="min-h-screen bg-slate-50 text-slate-950">
      <CatalogHeader />
      <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: 'success' })} />

      <section className="mx-auto max-w-7xl px-4 py-8 sm:px-6 lg:px-8">
        <Link to="/" className="mb-6 inline-flex items-center gap-2 text-sm font-bold text-slate-600 hover:text-slate-950">
          <ArrowLeft className="h-4 w-4" />
          Quay lại trang chủ
        </Link>

        <div className="mb-6 rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
          <p className="text-sm font-semibold uppercase tracking-wide text-emerald-700">Sale Event</p>
          <h1 className="mt-2 text-4xl font-black text-slate-950">Tất cả sự kiện giảm giá</h1>
          <p className="mt-3 max-w-3xl text-base leading-7 text-slate-600">
            Chọn nhanh tên sự kiện để chuyển đến phần thông tin và danh sách sản phẩm đang được áp dụng ưu đãi.
          </p>
        </div>

        {vouchers.length > 0 && (
          <section id="vouchers" className="mb-10 scroll-mt-28 overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm">
            <div className="border-b border-slate-200 p-6">
              <p className="text-sm font-bold uppercase tracking-wide text-emerald-700">Voucher đơn hàng</p>
              <h2 className="mt-1 text-2xl font-black">Mã ưu đãi đang áp dụng</h2>
              <p className="mt-2 text-sm text-slate-600">Sao chép mã phù hợp và nhập tại bước thanh toán.</p>
            </div>
            <CatalogVoucher vouchers={vouchers} detailed showHeading={false} onCopied={(message) => setToast({ message, type: 'success' })} />
          </section>
        )}

        <div className="sticky top-0 z-20 mb-8 rounded-2xl border border-slate-200 bg-white/95 p-4 shadow-sm backdrop-blur">
          <div className="mb-3 flex items-center gap-2 text-sm font-black uppercase tracking-wide text-slate-500">
            <Search className="h-4 w-4" />
            Bộ lọc sự kiện
          </div>
          <div className="flex gap-2 overflow-x-auto pb-1">
            {events.length ? (
              events.map((event) => (
                <button
                  key={event.id}
                  type="button"
                  onClick={() => handleEventJump(event.id)}
                  className={`shrink-0 rounded-full border px-4 py-2 text-sm font-bold transition ${
                    String(selectedEventId) === String(event.id)
                      ? 'border-emerald-500 bg-emerald-50 text-emerald-700'
                      : 'border-slate-200 bg-slate-50 text-slate-700 hover:border-slate-400'
                  }`}
                >
                  {event.name}
                </button>
              ))
            ) : (
              <span className="text-sm font-semibold text-slate-500">Chưa có sự kiện đang hoạt động để lọc.</span>
            )}
          </div>
        </div>

        {error && <div className="mb-6 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm font-semibold whitespace-pre-line text-red-700">{error}</div>}

        {loading ? (
          <div className="space-y-6">
            {[1, 2].map((item) => (
              <div key={item} className="h-96 animate-pulse rounded-2xl border border-slate-200 bg-white" />
            ))}
          </div>
        ) : events.length ? (
          <div className="space-y-10">
            {events.map((event) => (
              <section
                key={event.id}
                id={`event-${event.id}`}
                className={`scroll-mt-28 rounded-2xl border bg-white p-5 shadow-sm transition sm:p-6 ${
                  String(selectedEventId) === String(event.id) ? 'border-emerald-300 ring-4 ring-emerald-100' : 'border-slate-200'
                }`}
              >
                <div className="mb-6 grid gap-5 lg:grid-cols-[1fr_auto] lg:items-start">
                  <div>
                    <div className="mb-3 inline-flex items-center gap-2 rounded-full bg-emerald-50 px-3 py-1 text-xs font-black uppercase tracking-wide text-emerald-700">
                      <Tag className="h-4 w-4" />
                      Đang diễn ra
                    </div>
                    <h2 className="text-3xl font-black text-slate-950">{event.name}</h2>
                    <p className="mt-3 max-w-3xl text-sm leading-6 text-slate-600">{event.description}</p>
                    <div className="mt-4 flex flex-wrap gap-3 text-sm font-semibold text-slate-600">
                      <span className="inline-flex items-center gap-2 rounded-lg bg-slate-100 px-3 py-2">
                        <CalendarDays className="h-4 w-4" />
                        Kết thúc: {formatDate(event.endDate)}
                      </span>
                      <span className="inline-flex items-center gap-2 rounded-lg bg-amber-50 px-3 py-2 text-amber-700">
                        <Clock className="h-4 w-4" />
                        Còn lại: {getTimeLeft(event.endDate)}
                      </span>
                    </div>
                  </div>

                  <div className="rounded-2xl bg-emerald-600 px-7 py-5 text-center text-white shadow-lg">
                    <p className="text-xs font-black uppercase tracking-widest text-emerald-100">Mức giảm</p>
                    <p className="mt-1 text-4xl font-black">{event.discountText}</p>
                  </div>
                </div>

                <div className="grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
                  {event.products.length ? (
                    event.products.map((product) => (
                      <ProductCard key={product.id} product={product} onBuyNow={setBuyNowProduct} />
                    ))
                  ) : (
                    <div className="rounded-lg border border-dashed border-slate-200 bg-slate-50 px-6 py-10 text-center text-sm font-bold text-slate-500 sm:col-span-2 lg:col-span-3">
                      Chương trình này chưa có sản phẩm.
                    </div>
                  )}
                </div>
              </section>
            ))}
          </div>
        ) : (
          <div className="rounded-2xl border border-slate-200 bg-white px-6 py-14 text-center">
            <h2 className="text-xl font-black text-slate-950">Chưa có sự kiện giảm giá đang hoạt động</h2>
            <p className="mt-2 text-sm text-slate-600">Vui lòng quay lại sau để xem các chương trình ưu đãi mới.</p>
          </div>
        )}
      </section>

      <CatalogFooter />

      {buyNowProduct && (
        <AddToCartModal product={buyNowProduct} mode="buy-now" onClose={() => setBuyNowProduct(null)} />
      )}
    </main>
  );
};

export default EventPage;
