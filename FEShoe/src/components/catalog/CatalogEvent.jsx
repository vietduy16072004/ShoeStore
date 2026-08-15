import { BadgePercent, Clock, Gift, Sparkles, Tag } from 'lucide-react';
import { Link } from 'react-router-dom';

const eventStyles = [
  { icon: BadgePercent, card: 'border-emerald-200 bg-emerald-50', badge: 'bg-emerald-500 text-white' },
  { icon: Gift, card: 'border-sky-200 bg-sky-50', badge: 'bg-sky-500 text-white' },
  { icon: Sparkles, card: 'border-amber-200 bg-amber-50', badge: 'bg-amber-500 text-white' },
  { icon: Clock, card: 'border-rose-200 bg-rose-50', badge: 'bg-rose-500 text-white' },
  { icon: Tag, card: 'border-violet-200 bg-violet-50', badge: 'bg-violet-500 text-white' },
];

const formatDiscount = (event) => {
  const isPercent = Number(event.discountType) === 1 || String(event.discountType || '').toLowerCase().includes('percent');
  return isPercent ? `${event.discountValue}%` : `${Number(event.discountValue || 0).toLocaleString('vi-VN')}đ`;
};

const CatalogEvent = ({ saleEvents }) => (
  <section className="bg-white">
    <div className="mx-auto grid max-w-7xl gap-6 px-4 py-8 sm:px-6 lg:grid-cols-[1.1fr_0.9fr] lg:px-8">
      <div className="flex min-h-56 flex-col justify-center">
        <p className="mb-3 text-sm font-semibold uppercase tracking-wide text-emerald-700">Sale Event</p>
        <h2 className="max-w-3xl text-4xl font-black leading-tight text-slate-950 sm:text-5xl">
          Ưu đãi đang diễn ra
        </h2>
        <p className="mt-4 max-w-2xl text-base leading-7 text-slate-600">
          Theo dõi đầy đủ các chương trình giảm giá đang hoạt động và chọn nhanh sản phẩm trong từng sự kiện.
        </p>
        {saleEvents.length > 0 && (
          <Link to="/events" className="mt-5 inline-flex h-11 w-fit items-center rounded-lg bg-slate-950 px-4 text-sm font-bold text-white transition hover:bg-slate-800">
            Xem tất cả sự kiện
          </Link>
        )}
      </div>

      <div className="rounded-2xl border border-slate-200 bg-slate-50/70 p-3">
        <div className="grid max-h-80 gap-3 overflow-y-auto pr-1 sm:grid-cols-2">
          {saleEvents.map((event, index) => {
            const style = eventStyles[index % eventStyles.length];
            const Icon = style.icon;

            return (
              <Link key={event.id || event.name} to={`/events#event-${event.id}`} className={`rounded-xl border p-4 transition hover:-translate-y-0.5 hover:shadow-md ${style.card}`}>
                <div className={`mb-4 flex h-10 w-10 items-center justify-center rounded-lg ${style.badge}`}>
                  <Icon className="h-5 w-5" />
                </div>
                <h3 className="line-clamp-2 text-base font-black text-slate-950">{event.name}</h3>
                <p className="mt-2 text-sm font-semibold text-slate-700">
                  Giảm {formatDiscount(event)}
                  {event.products.length ? ` cho ${event.products.length} sản phẩm` : ''}
                </p>
              </Link>
            );
          })}

          {!saleEvents.length && (
            <article className="rounded-xl border border-slate-200 bg-white p-5 sm:col-span-2">
              <h3 className="text-lg font-bold text-slate-950">Chưa có sự kiện đang hoạt động</h3>
              <p className="mt-2 text-sm text-slate-600">Các chương trình giảm giá sẽ hiển thị tại đây khi được kích hoạt.</p>
            </article>
          )}
        </div>
      </div>
    </div>
  </section>
);

export default CatalogEvent;
