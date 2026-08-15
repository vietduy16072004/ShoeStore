import {
  CalendarDays,
  CheckCircle2,
  Clock3,
  ReceiptText,
  TicketPercent,
  Users,
  X,
  XCircle,
} from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { getVoucherById } from '../../api/voucherApi';
import { formatCurrency } from '../../utils/formatCurrency';

const valueOf = (source, ...keys) => keys
  .map((key) => source?.[key])
  .find((value) => value !== undefined && value !== null);

const toArray = (value) => {
  if (Array.isArray(value)) return value;
  if (Array.isArray(value?.$values)) return value.$values;
  return [];
};

const formatDateTime = (value) => {
  if (!value) return '-';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '-';
  return new Intl.DateTimeFormat('vi-VN', {
    dateStyle: 'short',
    timeStyle: 'short',
  }).format(date);
};

const DetailItem = ({ label, children }) => (
  <div className="min-w-0">
    <p className="text-xs font-bold uppercase text-slate-500">{label}</p>
    <div className="mt-1 text-sm font-bold text-slate-900">{children}</div>
  </div>
);

const VoucherDetailModal = ({ voucherId, onClose }) => {
  const [voucher, setVoucher] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    let isMounted = true;
    setLoading(true);
    setError('');

    getVoucherById(voucherId)
      .then((data) => {
        if (isMounted) setVoucher(data);
      })
      .catch((loadError) => {
        if (isMounted) setError(loadError.message);
      })
      .finally(() => {
        if (isMounted) setLoading(false);
      });

    return () => {
      isMounted = false;
    };
  }, [voucherId]);

  const usages = useMemo(
    () => toArray(valueOf(voucher, 'usages', 'Usages')),
    [voucher],
  );

  const discountType = Number(valueOf(voucher, 'discountType', 'DiscountType'));
  const maxDiscount = valueOf(voucher, 'maxDiscountAmount', 'MaxDiscountAmount');
  const usageLimit = valueOf(voucher, 'usageLimit', 'UsageLimit');
  const usageLimitPerUser = valueOf(voucher, 'usageLimitPerUser', 'UsageLimitPerUser');
  const distributionType = Number(valueOf(voucher, 'distributionType', 'DistributionType'));
  const isActive = valueOf(voucher, 'isActive', 'IsActive') ?? false;

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/60 p-4 backdrop-blur-sm">
      <div className="flex max-h-[92vh] w-full max-w-5xl flex-col overflow-hidden rounded-lg bg-white shadow-2xl">
        <header className="flex shrink-0 items-center justify-between border-b border-slate-200 px-6 py-5">
          <div className="flex min-w-0 items-center gap-3">
            <span className="flex h-11 w-11 shrink-0 items-center justify-center rounded-lg bg-indigo-50 text-indigo-700">
              <TicketPercent className="h-5 w-5" />
            </span>
            <div className="min-w-0">
              <p className="text-xs font-bold uppercase text-slate-500">Chi tiết voucher</p>
              <h2 className="truncate text-2xl font-black text-slate-950">
                {valueOf(voucher, 'code', 'Code') || 'Voucher'}
              </h2>
            </div>
          </div>
          <button type="button" onClick={onClose} className="rounded-lg p-2 text-slate-500 hover:bg-slate-100" aria-label="Đóng">
            <X className="h-5 w-5" />
          </button>
        </header>

        <div className="flex-1 overflow-y-auto px-6 py-5">
          {loading && <p className="py-12 text-center font-semibold text-slate-500">Đang tải chi tiết voucher...</p>}
          {error && <div className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm font-semibold text-red-700">{error}</div>}

          {!loading && !error && voucher && (
            <div className="space-y-5">
              <section className="rounded-lg border border-slate-200 bg-slate-50 p-5">
                <div className="flex flex-col justify-between gap-4 md:flex-row md:items-start">
                  <div className="min-w-0">
                    <h3 className="text-xl font-black text-slate-950">{valueOf(voucher, 'name', 'Name')}</h3>
                    <p className="mt-2 whitespace-pre-line text-sm leading-6 text-slate-600">
                      {valueOf(voucher, 'description', 'Description') || 'Không có mô tả.'}
                    </p>
                  </div>
                  <div className="flex shrink-0 flex-wrap gap-2">
                    <span className={`rounded-full border px-3 py-1 text-xs font-bold ${isActive ? 'border-emerald-200 bg-emerald-50 text-emerald-700' : 'border-slate-200 bg-slate-100 text-slate-600'}`}>
                      {valueOf(voucher, 'statusLabel', 'StatusLabel') || (isActive ? 'Hoạt động' : 'Ngừng hoạt động')}
                    </span>
                    <span className="rounded-full bg-slate-950 px-3 py-1 text-xs font-bold text-white">
                      {valueOf(voucher, 'discountDisplay', 'DiscountDisplay')}
                    </span>
                  </div>
                </div>
              </section>

              <section className="grid gap-5 rounded-lg border border-slate-200 p-5 sm:grid-cols-2 lg:grid-cols-4">
                <DetailItem label="Giá trị giảm">
                  {discountType === 1
                    ? `${valueOf(voucher, 'discountValue', 'DiscountValue')}%`
                    : formatCurrency(valueOf(voucher, 'discountValue', 'DiscountValue'))}
                </DetailItem>
                <DetailItem label="Đơn tối thiểu">{formatCurrency(valueOf(voucher, 'minOrderValue', 'MinOrderValue'))}</DetailItem>
                <DetailItem label="Giảm tối đa">
                  {discountType === 1 && Number(maxDiscount) > 0 ? formatCurrency(maxDiscount) : 'Không giới hạn'}
                </DetailItem>
                <DetailItem label="Phạm vi">{distributionType === 1 ? 'Công khai' : 'Cấp riêng'}</DetailItem>
                <DetailItem label="Bắt đầu">
                  <span className="inline-flex items-center gap-2"><CalendarDays className="h-4 w-4 text-slate-500" />{formatDateTime(valueOf(voucher, 'startDate', 'StartDate'))}</span>
                </DetailItem>
                <DetailItem label="Kết thúc">
                  <span className="inline-flex items-center gap-2"><Clock3 className="h-4 w-4 text-slate-500" />{formatDateTime(valueOf(voucher, 'endDate', 'EndDate'))}</span>
                </DetailItem>
                <DetailItem label="Tổng lượt dùng">
                  {valueOf(voucher, 'usedCount', 'UsedCount') || 0} / {usageLimit || 'Không giới hạn'}
                </DetailItem>
                <DetailItem label="Mỗi tài khoản">{usageLimitPerUser || 'Không giới hạn'}</DetailItem>
                <DetailItem label="Tài khoản được cấp">
                  <span className="inline-flex items-center gap-2"><Users className="h-4 w-4 text-slate-500" />{valueOf(voucher, 'assignedCount', 'AssignedCount') || 0}</span>
                </DetailItem>
                <DetailItem label="Hiện trang chủ">{valueOf(voucher, 'showOnHome', 'ShowOnHome') ? 'Có' : 'Không'}</DetailItem>
                <DetailItem label="Khách vãng lai">{valueOf(voucher, 'allowGuest', 'AllowGuest') ? 'Được sử dụng' : 'Không được sử dụng'}</DetailItem>
                <DetailItem label="Trạng thái cấu hình">{isActive ? 'Đang bật' : 'Đang tắt'}</DetailItem>
              </section>

              <section>
                <div className="mb-3">
                  <h3 className="flex items-center gap-2 text-lg font-black text-slate-950"><ReceiptText className="h-5 w-5" />Lịch sử sử dụng</h3>
                  <p className="mt-1 text-sm text-slate-500">{usages.length} lượt phát sinh</p>
                </div>

                <div className="overflow-x-auto rounded-lg border border-slate-200">
                  <table className="w-full min-w-[760px] text-left text-sm">
                    <thead className="bg-slate-100 text-xs font-bold uppercase text-slate-600">
                      <tr><th className="px-4 py-3">Đơn hàng</th><th className="px-4 py-3">Khách hàng</th><th className="px-4 py-3">Tiền giảm</th><th className="px-4 py-3">Thời gian</th><th className="px-4 py-3">Trạng thái</th></tr>
                    </thead>
                    <tbody className="divide-y divide-slate-200">
                      {usages.length ? usages.map((usage, index) => {
                        const reversed = valueOf(usage, 'isReversed', 'IsReversed') ?? false;
                        return (
                          <tr key={`${valueOf(usage, 'order_Id', 'Order_Id')}-${index}`}>
                            <td className="px-4 py-3 font-black">#{valueOf(usage, 'order_Id', 'Order_Id')}</td>
                            <td className="px-4 py-3"><span className="block font-bold">{valueOf(usage, 'customerName', 'CustomerName') || 'Khách vãng lai'}</span><span className="block text-xs text-slate-500">{valueOf(usage, 'email', 'Email') || '-'}</span></td>
                            <td className="px-4 py-3 font-black text-emerald-700">{formatCurrency(valueOf(usage, 'discountAmount', 'DiscountAmount'))}</td>
                            <td className="whitespace-nowrap px-4 py-3 text-slate-600">{formatDateTime(valueOf(usage, 'usedAt', 'UsedAt'))}</td>
                            <td className="px-4 py-3"><span className={`inline-flex items-center gap-1 whitespace-nowrap rounded-full border px-2.5 py-1 text-xs font-bold ${reversed ? 'border-slate-200 bg-slate-100 text-slate-600' : 'border-emerald-200 bg-emerald-50 text-emerald-700'}`}>{reversed ? <XCircle className="h-3.5 w-3.5" /> : <CheckCircle2 className="h-3.5 w-3.5" />}{reversed ? 'Đã hoàn tác' : 'Đã áp dụng'}</span></td>
                          </tr>
                        );
                      }) : <tr><td colSpan="5" className="px-4 py-8 text-center font-semibold text-slate-500">Voucher chưa được sử dụng.</td></tr>}
                    </tbody>
                  </table>
                </div>
              </section>
            </div>
          )}
        </div>

        <footer className="flex shrink-0 justify-end border-t border-slate-200 px-6 py-4">
          <button type="button" onClick={onClose} className="h-11 rounded-lg bg-slate-950 px-5 text-sm font-bold text-white hover:bg-slate-800">Đóng</button>
        </footer>
      </div>
    </div>
  );
};

export default VoucherDetailModal;
