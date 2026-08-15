import { TicketPercent, X } from 'lucide-react';
import { useMemo, useState } from 'react';
import CurrencyInput from '../../components/form/CurrencyInput';

const valueOf = (source, ...keys) => keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null);

const toInputDateTime = (value) => {
  if (!value) return '';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '';
  const local = new Date(date.getTime() - date.getTimezoneOffset() * 60000);
  return local.toISOString().slice(0, 16);
};

const createInitialForm = (voucher) => ({
  code: valueOf(voucher, 'code', 'Code') || '',
  name: valueOf(voucher, 'name', 'Name') || '',
  description: valueOf(voucher, 'description', 'Description') || '',
  discountType: String(valueOf(voucher, 'discountType', 'DiscountType') || 1),
  discountValue: valueOf(voucher, 'discountValue', 'DiscountValue') ?? '',
  maxDiscountAmount: valueOf(voucher, 'maxDiscountAmount', 'MaxDiscountAmount') ?? '',
  minOrderValue: valueOf(voucher, 'minOrderValue', 'MinOrderValue') ?? 0,
  startDate: toInputDateTime(valueOf(voucher, 'startDate', 'StartDate')),
  endDate: toInputDateTime(valueOf(voucher, 'endDate', 'EndDate')),
  usageLimit: valueOf(voucher, 'usageLimit', 'UsageLimit') ?? '',
  usageLimitPerUser: valueOf(voucher, 'usageLimitPerUser', 'UsageLimitPerUser') ?? '',
  distributionType: String(valueOf(voucher, 'distributionType', 'DistributionType') || 1),
  showOnHome: valueOf(voucher, 'showOnHome', 'ShowOnHome') ?? true,
  allowGuest: valueOf(voucher, 'allowGuest', 'AllowGuest') ?? true,
  isActive: valueOf(voucher, 'isActive', 'IsActive') ?? true,
});

const VoucherFormModal = ({ title, submitText, initialVoucher, onClose, onSubmit }) => {
  const [form, setForm] = useState(() => createInitialForm(initialVoucher));
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState('');
  const isPercentage = form.discountType === '1';
  const isPublic = form.distributionType === '1';

  const validationMessage = useMemo(() => {
    if (!form.code.trim()) return 'Vui lòng nhập mã voucher.';
    if (!form.name.trim()) return 'Vui lòng nhập tên voucher.';
    if (Number(form.discountValue) <= 0) return 'Giá trị giảm phải lớn hơn 0.';
    if (isPercentage && Number(form.discountValue) > 100) return 'Voucher phần trăm không được giảm quá 100%.';
    if (!form.startDate || !form.endDate) return 'Vui lòng chọn đầy đủ thời gian áp dụng.';
    if (new Date(form.endDate) <= new Date(form.startDate)) return 'Ngày kết thúc phải sau ngày bắt đầu.';
    return '';
  }, [form, isPercentage]);

  const updateField = (field, value) => {
    setForm((current) => {
      const next = { ...current, [field]: value };
      if (field === 'distributionType' && value === '2') {
        next.showOnHome = false;
        next.allowGuest = false;
      }
      if (field === 'allowGuest' && value) next.usageLimitPerUser = '';
      return next;
    });
  };

  const handleSubmit = async (event) => {
    event.preventDefault();
    if (validationMessage) {
      setError(validationMessage);
      return;
    }

    setSubmitting(true);
    setError('');
    try {
      await onSubmit(form);
    } catch (submitError) {
      setError(submitError.message);
    } finally {
      setSubmitting(false);
    }
  };

  const inputClassName = 'h-11 w-full rounded-lg border border-slate-300 px-3 outline-none transition focus:border-slate-950';

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/60 p-4 backdrop-blur-sm">
      <form onSubmit={handleSubmit} className="flex max-h-[92vh] w-full max-w-5xl flex-col overflow-hidden rounded-lg bg-white shadow-2xl">
        <header className="flex shrink-0 items-center justify-between border-b border-slate-200 px-6 py-5">
          <div>
            <p className="text-xs font-bold uppercase tracking-wide text-slate-500">Quản lý khuyến mãi</p>
            <h2 className="mt-1 text-2xl font-black text-slate-950">{title}</h2>
          </div>
          <button type="button" onClick={onClose} className="rounded-lg p-2 text-slate-500 hover:bg-slate-100" aria-label="Đóng">
            <X className="h-5 w-5" />
          </button>
        </header>

        <div className="flex-1 overflow-y-auto px-6 py-5">
          {error && <div className="mb-5 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm font-semibold whitespace-pre-line text-red-700">{error}</div>}

          <div className="grid gap-4 md:grid-cols-2">
            <label>
              <span className="mb-1 block text-sm font-bold text-slate-700">Mã voucher</span>
              <input value={form.code} onChange={(event) => updateField('code', event.target.value.toUpperCase().replace(/\s/g, ''))} maxLength="50" className={inputClassName} placeholder="VD: SHOESTORE10" />
            </label>
            <label>
              <span className="mb-1 block text-sm font-bold text-slate-700">Tên voucher</span>
              <input value={form.name} onChange={(event) => updateField('name', event.target.value)} maxLength="200" className={inputClassName} />
            </label>
            <label className="md:col-span-2">
              <span className="mb-1 block text-sm font-bold text-slate-700">Mô tả</span>
              <textarea value={form.description} onChange={(event) => updateField('description', event.target.value)} maxLength="1000" rows="3" className="w-full rounded-lg border border-slate-300 px-3 py-2 outline-none focus:border-slate-950" />
            </label>
            <label>
              <span className="mb-1 block text-sm font-bold text-slate-700">Loại giảm giá</span>
              <select value={form.discountType} onChange={(event) => updateField('discountType', event.target.value)} className={inputClassName}>
                <option value="1">Phần trăm (%)</option>
                <option value="2">Số tiền cố định</option>
              </select>
            </label>
            <label>
              <span className="mb-1 block text-sm font-bold text-slate-700">Giá trị giảm</span>
              {isPercentage ? (
                <input type="number" min="0.01" max="100" step="0.01" value={form.discountValue} onChange={(event) => updateField('discountValue', event.target.value)} className={inputClassName} />
              ) : (
                <CurrencyInput value={form.discountValue} onChange={(value) => updateField('discountValue', value)} className={inputClassName} placeholder="0" />
              )}
            </label>
            <label>
              <span className="mb-1 block text-sm font-bold text-slate-700">Đơn hàng tối thiểu</span>
              <CurrencyInput value={form.minOrderValue} onChange={(value) => updateField('minOrderValue', value)} className={inputClassName} placeholder="0" />
            </label>
            <label>
              <span className="mb-1 block text-sm font-bold text-slate-700">Giảm tối đa {isPercentage ? '' : '(không bắt buộc)'}</span>
              <CurrencyInput value={form.maxDiscountAmount} onChange={(value) => updateField('maxDiscountAmount', value)} disabled={!isPercentage} className={`${inputClassName} disabled:bg-slate-100 disabled:text-slate-400`} placeholder={isPercentage ? 'Không giới hạn' : 'Không áp dụng'} />
            </label>
            <label>
              <span className="mb-1 block text-sm font-bold text-slate-700">Bắt đầu</span>
              <input type="datetime-local" value={form.startDate} onChange={(event) => updateField('startDate', event.target.value)} className={inputClassName} />
            </label>
            <label>
              <span className="mb-1 block text-sm font-bold text-slate-700">Kết thúc</span>
              <input type="datetime-local" value={form.endDate} onChange={(event) => updateField('endDate', event.target.value)} className={inputClassName} />
            </label>
            <label>
              <span className="mb-1 block text-sm font-bold text-slate-700">Tổng lượt sử dụng</span>
              <input type="number" min="1" value={form.usageLimit} onChange={(event) => updateField('usageLimit', event.target.value)} className={inputClassName} placeholder="Không giới hạn" />
            </label>
            <label>
              <span className="mb-1 block text-sm font-bold text-slate-700">Lượt dùng mỗi tài khoản</span>
              <input type="number" min="1" value={form.usageLimitPerUser} onChange={(event) => updateField('usageLimitPerUser', event.target.value)} disabled={form.allowGuest} className={`${inputClassName} disabled:bg-slate-100 disabled:text-slate-400`} placeholder={form.allowGuest ? 'Không áp dụng cho khách vãng lai' : 'Không giới hạn'} />
            </label>
            <label>
              <span className="mb-1 block text-sm font-bold text-slate-700">Phạm vi voucher</span>
              <select value={form.distributionType} onChange={(event) => updateField('distributionType', event.target.value)} className={inputClassName}>
                <option value="1">Công khai</option>
                <option value="2">Cấp riêng cho tài khoản</option>
              </select>
            </label>
            <div className="grid grid-cols-2 gap-3 rounded-lg border border-slate-200 bg-slate-50 p-3">
              <label className="flex items-center gap-2 text-sm font-bold text-slate-700">
                <input type="checkbox" checked={form.isActive} onChange={(event) => updateField('isActive', event.target.checked)} className="h-4 w-4 accent-slate-950" />
                Hoạt động
              </label>
              <label className={`flex items-center gap-2 text-sm font-bold ${isPublic ? 'text-slate-700' : 'text-slate-400'}`}>
                <input type="checkbox" checked={form.showOnHome} onChange={(event) => updateField('showOnHome', event.target.checked)} disabled={!isPublic} className="h-4 w-4 accent-slate-950" />
                Hiện trang chủ
              </label>
              <label className={`col-span-2 flex items-center gap-2 text-sm font-bold ${isPublic ? 'text-slate-700' : 'text-slate-400'}`}>
                <input type="checkbox" checked={form.allowGuest} onChange={(event) => updateField('allowGuest', event.target.checked)} disabled={!isPublic} className="h-4 w-4 accent-slate-950" />
                Cho phép khách vãng lai sử dụng
              </label>
            </div>
          </div>
        </div>

        <footer className="flex shrink-0 justify-end gap-3 border-t border-slate-200 px-6 py-4">
          <button type="button" onClick={onClose} className="h-11 rounded-lg border border-slate-300 px-5 text-sm font-bold text-slate-700 hover:border-slate-950">Hủy</button>
          <button type="submit" disabled={submitting} className="inline-flex h-11 items-center gap-2 rounded-lg bg-slate-950 px-5 text-sm font-black text-white hover:bg-slate-800 disabled:opacity-50">
            <TicketPercent className="h-4 w-4" />
            {submitting ? 'Đang lưu...' : submitText}
          </button>
        </footer>
      </form>
    </div>
  );
};

export default VoucherFormModal;
