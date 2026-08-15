import { CalendarDays, Copy, TicketPercent } from 'lucide-react';
import { Link } from 'react-router-dom';

const valueOf = (source, ...keys) => keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null);

const normalizeVoucher = (voucher) => ({
  id: valueOf(voucher, 'voucher_Id', 'Voucher_Id'),
  code: valueOf(voucher, 'code', 'Code') || '',
  name: valueOf(voucher, 'name', 'Name') || '',
  description: valueOf(voucher, 'description', 'Description') || '',
  discountDisplay: valueOf(voucher, 'discountDisplay', 'DiscountDisplay') || '',
  minOrderValue: Number(valueOf(voucher, 'minOrderValue', 'MinOrderValue') || 0),
  endDate: valueOf(voucher, 'endDate', 'EndDate'),
  allowGuest: valueOf(voucher, 'allowGuest', 'AllowGuest') ?? false,
});

const formatDate = (value) => value ? new Intl.DateTimeFormat('vi-VN').format(new Date(value)) : '-';

const VoucherCard = ({ voucher, onCopied, detailed = false }) => {
  const item = normalizeVoucher(voucher);
  const copyCode = async () => {
    try {
      await navigator.clipboard.writeText(item.code);
      onCopied?.(`Đã sao chép mã ${item.code}.`);
    } catch {
      onCopied?.(`Mã voucher: ${item.code}`);
    }
  };

  return (
    <article id={`voucher-${item.id}`} className="scroll-mt-28 overflow-hidden rounded-lg border border-emerald-200 bg-white shadow-sm">
      <div className="flex h-full">
        <div className="flex w-20 shrink-0 flex-col items-center justify-center bg-emerald-600 px-2 text-center text-white">
          <TicketPercent className="h-7 w-7" />
          <span className="mt-2 text-sm font-black">{item.discountDisplay}</span>
        </div>
        <div className="min-w-0 flex-1 p-4">
          <div className="flex items-start justify-between gap-3">
            <div className="min-w-0">
              <p className="truncate text-base font-black text-slate-950">{item.name}</p>
              <p className="mt-1 text-xs font-semibold text-slate-500">Đơn tối thiểu {item.minOrderValue.toLocaleString('vi-VN')}đ</p>
            </div>
            {!item.allowGuest && <span className="shrink-0 rounded-full bg-amber-50 px-2 py-1 text-[11px] font-black text-amber-700">Cần đăng nhập</span>}
          </div>
          {detailed && item.description && <p className="mt-3 line-clamp-2 text-sm leading-5 text-slate-600">{item.description}</p>}
          <div className="mt-3 flex items-center justify-between gap-3 border-t border-dashed border-slate-200 pt-3">
            <span className="inline-flex items-center gap-1 text-xs font-bold text-slate-500"><CalendarDays className="h-3.5 w-3.5" />HSD {formatDate(item.endDate)}</span>
            <button type="button" onClick={copyCode} className="inline-flex h-9 items-center gap-2 rounded-lg bg-slate-950 px-3 text-xs font-black text-white hover:bg-slate-800"><Copy className="h-3.5 w-3.5" />{item.code}</button>
          </div>
        </div>
      </div>
    </article>
  );
};

const CatalogVoucher = ({ vouchers = [], onCopied, detailed = false, showHeading = true }) => {
  if (!vouchers.length) return null;

  return (
    <section className="border-y border-slate-200 bg-sky-50/60">
      <div className="mx-auto max-w-7xl px-4 py-8 sm:px-6 lg:px-8">
        {showHeading && (
          <div className="mb-5 flex flex-col justify-between gap-3 sm:flex-row sm:items-end">
            <div><p className="text-sm font-bold uppercase tracking-wide text-emerald-700">Voucher</p><h2 className="mt-1 text-2xl font-black text-slate-950">Ưu đãi cho đơn hàng</h2></div>
            <Link to="/events#vouchers" className="text-sm font-black text-slate-700 hover:text-slate-950">Xem tất cả voucher</Link>
          </div>
        )}
        <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-3">
          {vouchers.map((voucher) => <VoucherCard key={valueOf(voucher, 'voucher_Id', 'Voucher_Id')} voucher={voucher} onCopied={onCopied} detailed={detailed} />)}
        </div>
      </div>
    </section>
  );
};

export default CatalogVoucher;
