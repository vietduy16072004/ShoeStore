import { ArrowLeft, ImageOff } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { getDiscountEventById } from '../../api/discountEventApi';
import { buildAssetUrl } from '../../api/request';
import Toast from '../../components/toast/Toast';
import { formatCurrency } from '../../utils/formatCurrency';

const valueOf = (source, ...keys) => keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null);

const formatDate = (value) => {
  if (!value) return '-';
  return new Intl.DateTimeFormat('vi-VN', {
    dateStyle: 'medium',
    timeStyle: 'short',
  }).format(new Date(value));
};

const normalizeProduct = (product) => ({
  id: valueOf(product, 'product_Id', 'Product_Id'),
  name: valueOf(product, 'product_Name', 'Product_Name'),
  originalPrice: valueOf(product, 'originalPrice', 'OriginalPrice') || 0,
  finalPrice: valueOf(product, 'finalPrice', 'FinalPrice') || 0,
  imageUrl: buildAssetUrl(valueOf(product, 'imageUrl', 'ImageUrl')),
  categoryName: valueOf(product, 'category_Name', 'Category_Name') || 'Chưa phân loại',
});

const Detail = () => {
  const { eventId } = useParams();
  const [event, setEvent] = useState(null);
  const [loading, setLoading] = useState(true);
  const [toast, setToast] = useState({ message: '', type: 'error' });

  useEffect(() => {
    let ignore = false;

    const loadDetail = async () => {
      setLoading(true);
      try {
        const data = await getDiscountEventById(eventId);
        if (!ignore) setEvent(data);
      } catch (error) {
        if (!ignore) setToast({ message: error.message, type: 'error' });
      } finally {
        if (!ignore) setLoading(false);
      }
    };

    loadDetail();

    return () => {
      ignore = true;
    };
  }, [eventId]);

  const products = (valueOf(event, 'products', 'Products') || []).map(normalizeProduct);

  return (
    <section>
      <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: 'error' })} />

      <Link to="/admin/discount-events" className="mb-5 inline-flex items-center gap-2 text-sm font-bold text-slate-600 hover:text-slate-950">
        <ArrowLeft className="h-4 w-4" />
        Quay lại chương trình giảm giá
      </Link>

      {loading ? (
        <div className="h-64 animate-pulse rounded-lg bg-white" />
      ) : (
        <>
          <div className="mb-6 rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
            <p className="text-sm font-semibold uppercase tracking-wide text-slate-500">Chi tiết chương trình</p>
            <div className="mt-2 flex flex-col justify-between gap-4 lg:flex-row lg:items-start">
              <div>
                <h1 className="text-3xl font-black text-slate-950">{valueOf(event, 'eventName', 'EventName') || `Chương trình #${eventId}`}</h1>
                <p className="mt-2 max-w-3xl text-sm text-slate-600">{valueOf(event, 'description', 'Description') || 'Không có mô tả.'}</p>
              </div>
              <span className="rounded-2xl bg-indigo-50 px-5 py-3 text-xl font-black text-indigo-700">{valueOf(event, 'discountDisplay', 'DiscountDisplay')}</span>
            </div>

            <dl className="mt-6 grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
              <div className="rounded-xl border border-slate-200 p-4">
                <dt className="text-xs font-bold uppercase text-slate-500">Bắt đầu</dt>
                <dd className="mt-1 font-black">{formatDate(valueOf(event, 'startDate', 'StartDate'))}</dd>
              </div>
              <div className="rounded-xl border border-slate-200 p-4">
                <dt className="text-xs font-bold uppercase text-slate-500">Kết thúc</dt>
                <dd className="mt-1 font-black">{formatDate(valueOf(event, 'endDate', 'EndDate'))}</dd>
              </div>
              <div className="rounded-xl border border-slate-200 p-4">
                <dt className="text-xs font-bold uppercase text-slate-500">Trạng thái</dt>
                <dd className="mt-1 font-black">{valueOf(event, 'statusLabel', 'StatusLabel')}</dd>
              </div>
              <div className="rounded-xl border border-slate-200 p-4">
                <dt className="text-xs font-bold uppercase text-slate-500">Sản phẩm</dt>
                <dd className="mt-1 font-black">{products.length}</dd>
              </div>
            </dl>
          </div>

          <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-3">
            {products.length ? (
              products.map((product) => (
                <article key={product.id} className="overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm">
                  <div className="flex gap-4 p-4">
                    <div className="flex h-24 w-24 shrink-0 items-center justify-center overflow-hidden rounded-xl bg-slate-100">
                      {product.imageUrl ? <img src={product.imageUrl} alt={product.name} className="h-full w-full object-cover" /> : <ImageOff className="h-6 w-6 text-slate-400" />}
                    </div>
                    <div className="min-w-0">
                      <h2 className="truncate font-black text-slate-950">{product.name}</h2>
                      <p className="mt-1 text-sm font-semibold text-slate-500">{product.categoryName}</p>
                      <p className="mt-3 text-sm text-slate-500 line-through">{formatCurrency(product.originalPrice)}</p>
                      <p className="text-lg font-black text-indigo-700">{formatCurrency(product.finalPrice)}</p>
                    </div>
                  </div>
                </article>
              ))
            ) : (
              <div className="col-span-full rounded-2xl border border-dashed border-slate-200 bg-white p-10 text-center text-sm font-bold text-slate-500">
                Chương trình này chưa áp dụng sản phẩm nào.
              </div>
            )}
          </div>
        </>
      )}
    </section>
  );
};

export default Detail;
