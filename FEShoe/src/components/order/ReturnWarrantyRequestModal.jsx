import {
  AlertTriangle,
  CheckCircle2,
  PackageCheck,
  PackageX,
  ShieldCheck,
  Upload,
  X,
} from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { createReturnRequest, getReturnEligibility } from '../../api/returnApi';
import { createWarrantyRequest, getWarrantyEligibility } from '../../api/warrantyApi';
import { formatDate, normalizeEligibility } from '../../utils/afterSales';

const typeConfig = {
  return: {
    eyebrow: 'Trả hàng theo sản phẩm',
    title: 'Tạo yêu cầu trả hàng',
    action: 'Gửi yêu cầu trả hàng',
    reasonLabel: 'Lý do trả hàng',
    reasonPlaceholder: 'Mô tả lý do và tình trạng sản phẩm...',
    eligibleLabel: 'Đủ điều kiện trả hàng',
    deadlineLabel: 'Hạn trả hàng',
    getEligibility: getReturnEligibility,
    createRequest: createReturnRequest,
    Icon: PackageCheck,
  },
  warranty: {
    eyebrow: 'Bảo hành theo sản phẩm',
    title: 'Tạo yêu cầu bảo hành',
    action: 'Gửi yêu cầu bảo hành',
    reasonLabel: 'Lỗi cần bảo hành',
    reasonPlaceholder: 'Mô tả lỗi, thời điểm phát hiện và tình trạng sản phẩm...',
    eligibleLabel: 'Còn thời hạn bảo hành',
    deadlineLabel: 'Hạn bảo hành',
    getEligibility: getWarrantyEligibility,
    createRequest: createWarrantyRequest,
    Icon: ShieldCheck,
  },
};

const ReturnWarrantyRequestModal = ({ orderId, type, onClose, onSuccess }) => {
  const config = typeConfig[type] || typeConfig.return;
  const [eligibility, setEligibility] = useState(null);
  const [selection, setSelection] = useState({});
  const [reason, setReason] = useState('');
  const [customerNote, setCustomerNote] = useState('');
  const [files, setFiles] = useState([]);
  const [loading, setLoading] = useState(true);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState('');

  const previews = useMemo(() => files.map((file) => ({ file, url: URL.createObjectURL(file) })), [files]);

  useEffect(() => () => previews.forEach((preview) => URL.revokeObjectURL(preview.url)), [previews]);

  useEffect(() => {
    let ignore = false;

    const loadEligibility = async () => {
      setLoading(true);
      setError('');
      try {
        const data = await config.getEligibility(orderId);
        if (!ignore) setEligibility(normalizeEligibility(data, type));
      } catch (requestError) {
        if (!ignore) setError(requestError.message);
      } finally {
        if (!ignore) setLoading(false);
      }
    };

    loadEligibility();
    return () => { ignore = true; };
  }, [config, orderId, type]);

  const selectedItems = eligibility?.items
    .filter((item) => item.isEligible && selection[item.orderDetailId]?.selected)
    .map((item) => ({
      orderDetailId: item.orderDetailId,
      quantity: Number(selection[item.orderDetailId]?.quantity || 1),
    })) || [];

  const toggleItem = (item) => {
    if (!item.isEligible) return;
    setSelection((current) => ({
      ...current,
      [item.orderDetailId]: {
        selected: !current[item.orderDetailId]?.selected,
        quantity: current[item.orderDetailId]?.quantity || 1,
      },
    }));
  };

  const updateQuantity = (item, value) => {
    const quantity = Math.min(item.eligibleQuantity, Math.max(1, Number(value) || 1));
    setSelection((current) => ({
      ...current,
      [item.orderDetailId]: { selected: true, quantity },
    }));
  };

  const handleFiles = (event) => {
    const nextFiles = Array.from(event.target.files || []).slice(0, 5);
    setFiles(nextFiles);
    event.target.value = '';
  };

  const handleSubmit = async (event) => {
    event.preventDefault();
    setError('');

    if (!selectedItems.length) {
      setError('Vui lòng chọn ít nhất một sản phẩm đủ điều kiện.');
      return;
    }
    if (!reason.trim()) {
      setError(`Vui lòng nhập ${config.reasonLabel.toLowerCase()}.`);
      return;
    }

    setSubmitting(true);
    try {
      await config.createRequest({ orderId, reason, customerNote, items: selectedItems, evidenceImages: files });
      onSuccess?.(`Đã gửi ${type === 'return' ? 'yêu cầu trả hàng' : 'yêu cầu bảo hành'} thành công.`);
      onClose();
    } catch (requestError) {
      setError(requestError.message);
    } finally {
      setSubmitting(false);
    }
  };

  const Icon = config.Icon;

  return (
    <div className="fixed inset-0 z-[60] flex items-center justify-center bg-slate-950/70 p-3 backdrop-blur-sm sm:p-5">
      <form onSubmit={handleSubmit} className="flex max-h-[94vh] w-full max-w-5xl flex-col overflow-hidden rounded-xl bg-white shadow-2xl">
        <header className="flex shrink-0 items-center justify-between border-b border-slate-200 px-5 py-4 sm:px-6">
          <div className="flex items-center gap-3">
            <span className="flex h-11 w-11 items-center justify-center rounded-lg bg-slate-950 text-white">
              <Icon className="h-5 w-5" />
            </span>
            <div>
              <p className="text-xs font-bold uppercase tracking-wide text-slate-500">{config.eyebrow} · Đơn #{orderId}</p>
              <h2 className="text-xl font-black text-slate-950 sm:text-2xl">{config.title}</h2>
            </div>
          </div>
          <button type="button" onClick={onClose} className="rounded-lg p-2 text-slate-500 hover:bg-slate-100" aria-label="Đóng">
            <X className="h-5 w-5" />
          </button>
        </header>

        <div className="overflow-y-auto px-5 py-5 sm:px-6">
          {error && (
            <div className="mb-5 flex items-start gap-2 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm font-semibold text-red-700">
              <AlertTriangle className="mt-0.5 h-4 w-4 shrink-0" />
              <span className="whitespace-pre-line">{error}</span>
            </div>
          )}

          {loading ? (
            <div className="grid gap-3 sm:grid-cols-2">
              {[0, 1].map((item) => <div key={item} className="h-40 animate-pulse rounded-lg bg-slate-100" />)}
            </div>
          ) : eligibility ? (
            <>
              {eligibility.generalReason && (
                <div className="mb-4 rounded-lg border border-amber-200 bg-amber-50 px-4 py-3 text-sm font-bold text-amber-800">
                  {eligibility.generalReason}
                </div>
              )}

              <div className="mb-3 flex items-end justify-between gap-4">
                <div>
                  <h3 className="font-black text-slate-950">Sản phẩm trong đơn</h3>
                  <p className="text-sm font-semibold text-slate-500">Điều kiện được kiểm tra riêng cho từng sản phẩm và số lượng.</p>
                </div>
                <p className="shrink-0 text-xs font-bold text-slate-500">Đã chọn {selectedItems.length}</p>
              </div>

              <div className="grid gap-3 lg:grid-cols-2">
                {eligibility.items.map((item) => {
                  const selected = Boolean(selection[item.orderDetailId]?.selected);
                  return (
                    <article
                      key={item.orderDetailId}
                      className={`rounded-lg border p-4 transition ${
                        item.isEligible
                          ? selected ? 'border-slate-950 bg-slate-50 ring-1 ring-slate-950' : 'border-emerald-200 bg-white hover:border-emerald-400'
                          : 'border-red-200 bg-red-50/60'
                      }`}
                    >
                      <div className="flex gap-3">
                        <div className="flex h-20 w-20 shrink-0 items-center justify-center overflow-hidden rounded-lg bg-slate-100">
                          {item.imageUrl ? <img src={item.imageUrl} alt={item.productName} className="h-full w-full object-cover" /> : <PackageX className="h-7 w-7 text-slate-400" />}
                        </div>
                        <div className="min-w-0 flex-1">
                          <div className="flex items-start justify-between gap-2">
                            <div>
                              <h4 className="font-black text-slate-950">{item.productName}</h4>
                              <p className="mt-1 text-xs font-semibold text-slate-500">Size {item.sizeName} · Màu {item.variantName}</p>
                            </div>
                            {item.isEligible ? <CheckCircle2 className="h-5 w-5 shrink-0 text-emerald-600" /> : <PackageX className="h-5 w-5 shrink-0 text-red-600" />}
                          </div>
                          <div className="mt-3 flex flex-wrap gap-2 text-xs font-bold">
                            <span className="rounded-md bg-slate-100 px-2 py-1">Đã mua: {item.purchasedQuantity}</span>
                            <span className={`rounded-md px-2 py-1 ${item.isEligible ? 'bg-emerald-100 text-emerald-700' : 'bg-red-100 text-red-700'}`}>
                              Có thể yêu cầu: {item.eligibleQuantity}
                            </span>
                          </div>
                        </div>
                      </div>

                      {item.isEligible ? (
                        <div className="mt-4 flex flex-col gap-3 border-t border-slate-200 pt-3 sm:flex-row sm:items-center sm:justify-between">
                          <div>
                            <p className="text-xs font-bold text-emerald-700">{config.eligibleLabel}</p>
                            <p className="text-xs font-semibold text-slate-500">{config.deadlineLabel}: {formatDate(item.deadline)}</p>
                          </div>
                          <div className="flex items-center gap-2">
                            <label className="text-xs font-bold text-slate-600" htmlFor={`quantity-${type}-${item.orderDetailId}`}>Số lượng</label>
                            <input
                              id={`quantity-${type}-${item.orderDetailId}`}
                              type="number"
                              min="1"
                              max={item.eligibleQuantity}
                              disabled={!selected}
                              value={selection[item.orderDetailId]?.quantity || 1}
                              onChange={(event) => updateQuantity(item, event.target.value)}
                              className="h-9 w-20 rounded-lg border border-slate-300 px-2 text-center font-black outline-none focus:border-slate-950 disabled:bg-slate-100"
                            />
                            <button type="button" onClick={() => toggleItem(item)} className={`h-9 rounded-lg px-3 text-xs font-black ${selected ? 'bg-slate-950 text-white' : 'border border-slate-300 bg-white text-slate-700'}`}>
                              {selected ? 'Đã chọn' : 'Chọn'}
                            </button>
                          </div>
                        </div>
                      ) : (
                        <div className="mt-4 rounded-lg bg-red-100 px-3 py-2 text-sm font-bold text-red-700">
                          Không đủ điều kiện: {item.ineligibleReason || 'Sản phẩm không thể gửi yêu cầu.'}
                        </div>
                      )}
                    </article>
                  );
                })}
              </div>

              <div className="mt-6 grid gap-4 lg:grid-cols-2">
                <label className="block">
                  <span className="mb-2 block text-sm font-bold text-slate-700">{config.reasonLabel}</span>
                  <textarea value={reason} onChange={(event) => setReason(event.target.value)} maxLength="500" rows="4" placeholder={config.reasonPlaceholder} className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm font-semibold outline-none focus:border-slate-950" />
                </label>
                <label className="block">
                  <span className="mb-2 block text-sm font-bold text-slate-700">Ghi chú bổ sung</span>
                  <textarea value={customerNote} onChange={(event) => setCustomerNote(event.target.value)} maxLength="1000" rows="4" placeholder="Thông tin đóng gói, liên hệ hoặc lưu ý khác..." className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm font-semibold outline-none focus:border-slate-950" />
                </label>
              </div>

              <div className="mt-4 rounded-lg border border-dashed border-slate-300 bg-slate-50 p-4">
                <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
                  <div>
                    <p className="font-black text-slate-800">Ảnh bằng chứng</p>
                    <p className="text-xs font-semibold text-slate-500">Tối đa 5 ảnh JPG, PNG hoặc WEBP; mỗi ảnh không quá 5 MB.</p>
                  </div>
                  <label className="inline-flex h-10 cursor-pointer items-center justify-center gap-2 rounded-lg border border-slate-300 bg-white px-4 text-sm font-bold text-slate-700 hover:border-slate-950">
                    <Upload className="h-4 w-4" />
                    Chọn ảnh
                    <input type="file" accept="image/jpeg,image/png,image/webp" multiple onChange={handleFiles} className="sr-only" />
                  </label>
                </div>
                {previews.length > 0 && (
                  <div className="mt-4 flex flex-wrap gap-3">
                    {previews.map((preview) => <img key={`${preview.file.name}-${preview.file.lastModified}`} src={preview.url} alt="Ảnh bằng chứng" className="h-20 w-20 rounded-lg border border-slate-200 object-cover" />)}
                  </div>
                )}
              </div>
            </>
          ) : null}
        </div>

        <footer className="flex shrink-0 justify-end gap-3 border-t border-slate-200 px-5 py-4 sm:px-6">
          <button type="button" onClick={onClose} className="h-11 rounded-lg border border-slate-300 px-5 text-sm font-bold text-slate-700">Hủy</button>
          <button type="submit" disabled={loading || submitting || !eligibility?.canCreateRequest} className="h-11 rounded-lg bg-slate-950 px-5 text-sm font-black text-white hover:bg-slate-800 disabled:cursor-not-allowed disabled:opacity-40">
            {submitting ? 'Đang gửi...' : config.action}
          </button>
        </footer>
      </form>
    </div>
  );
};

export default ReturnWarrantyRequestModal;
