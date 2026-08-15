import { CalendarDays, Clock, ShoppingBag, Tag } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { getDiscountEventById } from '../../api/discountEventApi';
import { getProductById } from '../../api/productApi';
import { buildAssetUrl } from '../../api/request';
import { formatCurrency } from '../../utils/formatCurrency';

const CARD_PATTERN = /\[(PRODUCT_CARD|EVENT_CARD):(\d+)\]/gi;

const valueOf = (source, ...keys) => keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null && value !== '');

const normalizeProduct = (product) => ({
  id: valueOf(product, 'product_Id', 'Product_Id'),
  name: valueOf(product, 'product_Name', 'Product_Name') || 'Sản phẩm',
  brandName: valueOf(product, 'brand_Name', 'Brand_Name') || 'Thương hiệu',
  categoryName: valueOf(product, 'category_Name', 'Category_Name') || 'Loại giày',
  imageUrl: buildAssetUrl(valueOf(product, 'imageUrl', 'ImageUrl')),
  originalPrice: Number(valueOf(product, 'price', 'Price') || 0),
  finalPrice: Number(valueOf(product, 'finalPrice', 'FinalPrice') || valueOf(product, 'price', 'Price') || 0),
  discountPercent: Number(valueOf(product, 'discount', 'Discount') || 0),
});

const normalizeEventProduct = (product) => ({
  id: valueOf(product, 'product_Id', 'Product_Id'),
  name: valueOf(product, 'product_Name', 'Product_Name') || 'Sản phẩm',
  imageUrl: buildAssetUrl(valueOf(product, 'imageUrl', 'ImageUrl')),
});

const normalizeEvent = (event) => ({
  id: valueOf(event, 'event_Id', 'Event_Id'),
  name: valueOf(event, 'eventName', 'EventName') || 'Sự kiện giảm giá',
  description: valueOf(event, 'description', 'Description') || 'Ưu đãi đang được áp dụng tại Shoe Store.',
  discountDisplay: valueOf(event, 'discountDisplay', 'DiscountDisplay') || 'Ưu đãi',
  startDate: valueOf(event, 'startDate', 'StartDate'),
  endDate: valueOf(event, 'endDate', 'EndDate'),
  statusLabel: valueOf(event, 'statusLabel', 'StatusLabel') || '',
  productCount: Number(valueOf(event, 'productCount', 'ProductCount') || 0),
  products: (valueOf(event, 'products', 'Products') || []).map(normalizeEventProduct),
});

const formatDate = (value) => {
  if (!value) return '';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '';

  return new Intl.DateTimeFormat('vi-VN', {
    day: '2-digit',
    month: '2-digit',
    year: '2-digit',
  }).format(date);
};

const getTimeLeft = (value) => {
  if (!value) return '';

  const endDate = new Date(value).getTime();
  const diff = endDate - Date.now();

  if (Number.isNaN(endDate)) return '';
  if (diff <= 0) return 'Đã kết thúc';

  const totalMinutes = Math.floor(diff / 60000);
  const days = Math.floor(totalMinutes / 1440);
  const hours = Math.floor((totalMinutes % 1440) / 60);
  const minutes = totalMinutes % 60;

  if (days > 0) return `${days} ngày ${hours} giờ`;
  if (hours > 0) return `${hours} giờ ${minutes} phút`;
  return `${minutes} phút`;
};

const splitMessageContent = (content) => {
  const text = String(content || '');
  const parts = [];
  let lastIndex = 0;

  for (const match of text.matchAll(CARD_PATTERN)) {
    if (match.index > lastIndex) {
      parts.push({ type: 'text', value: text.slice(lastIndex, match.index) });
    }

    parts.push({ type: match[1] === 'EVENT_CARD' ? 'event' : 'product', id: match[2] });
    lastIndex = match.index + match[0].length;
  }

  if (lastIndex < text.length) {
    parts.push({ type: 'text', value: text.slice(lastIndex) });
  }

  return parts.length ? parts : [{ type: 'text', value: text }];
};

const ReferenceCardShell = ({ interactive, to, className, children }) => {
  if (interactive) {
    return (
      <Link to={to} className={className}>
        {children}
      </Link>
    );
  }

  return <div className={`${className} cursor-default hover:border-inherit`}>{children}</div>;
};

const EventReferenceCard = ({ eventId, interactive }) => {
  const [event, setEvent] = useState(null);
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    let ignore = false;

    const loadEvent = async () => {
      try {
        const data = await getDiscountEventById(eventId);
        if (!ignore) setEvent(normalizeEvent(data));
      } catch {
        if (!ignore) setFailed(true);
      }
    };

    loadEvent();

    return () => {
      ignore = true;
    };
  }, [eventId]);

  if (failed) {
    return (
      <div className="rounded-xl border border-red-100 bg-red-50 p-3 text-sm font-bold text-red-700">
        Không tải được sự kiện #{eventId}.
      </div>
    );
  }

  if (!event) {
    return (
      <div className="rounded-xl border border-slate-200 bg-white p-3 text-sm font-bold text-slate-500">
        Đang tải sự kiện #{eventId}...
      </div>
    );
  }

  const timeLeft = getTimeLeft(event.endDate);
  const previewProducts = event.products.slice(0, 3);

  return (
    <ReferenceCardShell
      interactive={interactive}
      to={`/events#event-${event.id}`}
      className="block overflow-hidden rounded-xl border border-emerald-200 bg-emerald-50 text-slate-950 shadow-sm transition hover:border-emerald-500"
    >
      <div className="p-3">
        <div className="mb-3 flex items-start justify-between gap-3">
          <div className="min-w-0">
            <div className="mb-1 flex items-center gap-1.5 text-[11px] font-black uppercase tracking-wide text-emerald-700">
              <Tag className="h-3.5 w-3.5" />
              Chương trình giảm giá
            </div>
            <h3 className="line-clamp-2 text-base font-black leading-5 text-slate-950">{event.name}</h3>
          </div>
          <span className="shrink-0 rounded-full bg-red-100 px-2.5 py-1 text-sm font-black text-red-700">
            {event.discountDisplay}
          </span>
        </div>

        <p className="line-clamp-2 text-sm font-semibold leading-6 text-slate-700">{event.description}</p>

        <div className="mt-3 grid gap-2 text-xs font-bold text-slate-600 sm:grid-cols-2">
          <div className="flex items-center gap-1.5 rounded-lg bg-white/80 px-2.5 py-2">
            <CalendarDays className="h-3.5 w-3.5 text-emerald-700" />
            {formatDate(event.startDate)} - {formatDate(event.endDate)}
          </div>
          <div className="flex items-center gap-1.5 rounded-lg bg-white/80 px-2.5 py-2">
            <Clock className="h-3.5 w-3.5 text-emerald-700" />
            {timeLeft || event.statusLabel || 'Đang diễn ra'}
          </div>
        </div>

        <div className="mt-3 flex items-center justify-between gap-3">
          <div className="flex -space-x-2">
            {previewProducts.length ? (
              previewProducts.map((product) => (
                <div key={product.id} className="flex h-9 w-9 items-center justify-center overflow-hidden rounded-full border-2 border-emerald-50 bg-white">
                  {product.imageUrl ? (
                    <img src={product.imageUrl} alt={product.name} className="h-full w-full object-cover" loading="lazy" />
                  ) : (
                    <ShoppingBag className="h-4 w-4 text-slate-400" />
                  )}
                </div>
              ))
            ) : (
              <span className="text-xs font-bold text-slate-500">Chưa có sản phẩm</span>
            )}
          </div>
          <span className="rounded-full bg-white px-2.5 py-1 text-xs font-black text-emerald-700">
            {event.productCount || event.products.length} sản phẩm
          </span>
        </div>
      </div>
    </ReferenceCardShell>
  );
};

const ProductReferenceCard = ({ productId, interactive }) => {
  const [product, setProduct] = useState(null);
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    let ignore = false;

    const loadProduct = async () => {
      try {
        const data = await getProductById(productId);
        if (!ignore) setProduct(normalizeProduct(data));
      } catch {
        if (!ignore) setFailed(true);
      }
    };

    loadProduct();

    return () => {
      ignore = true;
    };
  }, [productId]);

  if (failed) {
    return (
      <div className="rounded-xl border border-red-100 bg-red-50 p-3 text-sm font-bold text-red-700">
        Không tải được sản phẩm #{productId}.
      </div>
    );
  }

  if (!product) {
    return (
      <div className="rounded-xl border border-slate-200 bg-white p-3 text-sm font-bold text-slate-500">
        Đang tải sản phẩm #{productId}...
      </div>
    );
  }

  return (
    <ReferenceCardShell
      interactive={interactive}
      to={`/products/${product.id}`}
      className="block overflow-hidden rounded-xl border border-slate-200 bg-white text-slate-950 shadow-sm transition hover:border-slate-400"
    >
      <div className="flex gap-3 p-3">
        <div className="flex h-20 w-20 shrink-0 items-center justify-center overflow-hidden rounded-lg bg-slate-100">
          {product.imageUrl ? (
            <img src={product.imageUrl} alt={product.name} className="h-full w-full object-cover" loading="lazy" />
          ) : (
            <ShoppingBag className="h-7 w-7 text-slate-400" />
          )}
        </div>

        <div className="min-w-0 flex-1">
          <div className="flex flex-wrap gap-1.5 text-[11px] font-black uppercase text-slate-500">
            <span className="truncate">{product.brandName}</span>
            <span>•</span>
            <span className="truncate">{product.categoryName}</span>
          </div>
          <h3 className="mt-1 line-clamp-2 text-sm font-black leading-5 text-slate-950">{product.name}</h3>
          <div className="mt-2 flex flex-wrap items-end gap-2">
            <p className="text-base font-black text-red-600">{formatCurrency(product.finalPrice)}</p>
            {product.discountPercent > 0 && (
              <span className="rounded-full bg-emerald-100 px-2 py-0.5 text-xs font-black text-emerald-700">
                -{product.discountPercent}%
              </span>
            )}
          </div>
          {product.discountPercent > 0 && (
            <p className="mt-0.5 text-xs font-semibold text-slate-400 line-through">{formatCurrency(product.originalPrice)}</p>
          )}
        </div>
      </div>
    </ReferenceCardShell>
  );
};

const ChatMessageContent = ({ content, interactiveCards = true }) => {
  const parts = splitMessageContent(content);

  return (
    <div className="space-y-2">
      {parts.map((part, index) => {
        if (part.type === 'product') {
          return <ProductReferenceCard key={`${part.id}-${index}`} productId={part.id} interactive={interactiveCards} />;
        }

        if (part.type === 'event') {
          return <EventReferenceCard key={`${part.id}-${index}`} eventId={part.id} interactive={interactiveCards} />;
        }

        if (!part.value.trim()) return null;

        return (
          <p key={`text-${index}`} className="whitespace-pre-line text-sm font-semibold leading-6">
            {part.value.trim()}
          </p>
        );
      })}
    </div>
  );
};

export default ChatMessageContent;
