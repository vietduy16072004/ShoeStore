import { AlertTriangle, Image, Package, X } from 'lucide-react';
import { useEffect, useState } from 'react';
import {
  cancelMyReturnRequest,
  getMyReturnRequestDetail,
} from '../../api/returnApi';
import {
  cancelMyWarrantyRequest,
  getMyWarrantyRequestDetail,
} from '../../api/warrantyApi';
import {
  formatDateTime,
  getAfterSalesResolutionLabel,
  getAfterSalesStatusMeta,
  normalizeRequestDetail,
} from '../../utils/afterSales';

const configs = {
  return: {
    title: 'Chi tiết yêu cầu trả hàng',
    noun: 'trả hàng',
    getDetail: getMyReturnRequestDetail,
    cancel: cancelMyReturnRequest,
  },
  warranty: {
    title: 'Chi tiết yêu cầu bảo hành',
    noun: 'bảo hành',
    getDetail: getMyWarrantyRequestDetail,
    cancel: cancelMyWarrantyRequest,
  },
};

const StatusBadge = ({ status }) => {
  const meta = getAfterSalesStatusMeta(status);
  return <span className={`inline-flex whitespace-nowrap rounded-full border px-3 py-1 text-xs font-black ${meta.className}`}>{meta.label}</span>;
};

const ReturnWarrantyRequestDetailModal = ({ requestId, type, onClose, onChanged }) => {
  const config = configs[type] || configs.return;
  const [detail, setDetail] = useState(null);
  const [loading, setLoading] = useState(true);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    let ignore = false;

    const load = async () => {
      try {
        const data = await config.getDetail(requestId);
        if (!ignore) setDetail(normalizeRequestDetail(data, type));
      } catch (requestError) {
        if (!ignore) setError(requestError.message);
      } finally {
        if (!ignore) setLoading(false);
      }
    };

    load();
    return () => { ignore = true; };
  }, [config, requestId, type]);

  const handleCancel = async () => {
    if (!window.confirm(`Bạn có chắc muốn hủy yêu cầu ${config.noun} này?`)) return;
    setSubmitting(true);
    setError('');
    try {
      await config.cancel(requestId);
      onChanged?.(`Đã hủy yêu cầu ${config.noun}.`);
      onClose();
    } catch (requestError) {
      setError(requestError.message);
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="fixed inset-0 z-[60] flex items-center justify-center bg-slate-950/65 p-3 backdrop-blur-sm sm:p-5">
      <section className="flex max-h-[94vh] w-full max-w-5xl flex-col overflow-hidden rounded-xl bg-white shadow-2xl">
        <header className="flex shrink-0 items-center justify-between border-b border-slate-200 px-5 py-4 sm:px-6">
          <div>
            <p className="text-xs font-bold uppercase tracking-wide text-slate-500">Đơn hàng #{detail?.orderId || '-'}</p>
            <h2 className="text-xl font-black text-slate-950 sm:text-2xl">{config.title} #{requestId}</h2>
          </div>
          <button type="button" onClick={onClose} className="rounded-lg p-2 text-slate-500 hover:bg-slate-100" aria-label="Đóng">
            <X className="h-5 w-5" />
          </button>
        </header>

        <div className="overflow-y-auto px-5 py-5 sm:px-6">
          {error && (
            <div className="mb-4 flex items-start gap-2 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm font-bold text-red-700">
              <AlertTriangle className="mt-0.5 h-4 w-4 shrink-0" />
              {error}
            </div>
          )}

          {loading ? (
            <div className="h-80 animate-pulse rounded-lg bg-slate-100" />
          ) : detail ? (
            <>
              <div className="grid gap-3 md:grid-cols-3">
                <div className="rounded-lg border border-slate-200 bg-slate-50 p-4">
                  <p className="text-xs font-bold uppercase text-slate-500">Trạng thái</p>
                  <div className="mt-2"><StatusBadge status={detail.status} /></div>
                  <p className="mt-3 text-xs font-semibold text-slate-500">Gửi lúc {formatDateTime(detail.requestedAt)}</p>
                </div>
                <div className="rounded-lg border border-slate-200 bg-slate-50 p-4 md:col-span-2">
                  <p className="text-xs font-bold uppercase text-slate-500">Lý do</p>
                  <p className="mt-2 font-bold text-slate-900">{detail.reason}</p>
                  {detail.customerNote && <p className="mt-2 text-sm font-semibold text-slate-600">{detail.customerNote}</p>}
                </div>
              </div>

              {detail.adminNote && (
                <div className="mt-4 rounded-lg border border-blue-200 bg-blue-50 px-4 py-3">
                  <p className="text-xs font-black uppercase text-blue-700">Phản hồi từ cửa hàng</p>
                  <p className="mt-1 text-sm font-semibold text-blue-900">{detail.adminNote}</p>
                </div>
              )}

              <div className="mt-5 overflow-hidden rounded-lg border border-slate-200">
                <div className="border-b border-slate-200 bg-slate-100 px-4 py-3 text-xs font-black uppercase text-slate-600">Sản phẩm yêu cầu</div>
                <div className="divide-y divide-slate-200">
                  {detail.items.map((item) => (
                    <article key={item.id} className="grid gap-4 p-4 md:grid-cols-[1fr_auto] md:items-center">
                      <div className="flex min-w-0 gap-3">
                        <div className="flex h-16 w-16 shrink-0 items-center justify-center overflow-hidden rounded-lg bg-slate-100">
                          {item.imageUrl ? <img src={item.imageUrl} alt={item.productName} className="h-full w-full object-cover" /> : <Package className="h-6 w-6 text-slate-400" />}
                        </div>
                        <div className="min-w-0">
                          <h3 className="font-black text-slate-950">{item.productName}</h3>
                          <p className="mt-1 text-xs font-semibold text-slate-500">Size {item.sizeName} · Màu {item.variantName}</p>
                          {item.adminNote && <p className="mt-2 text-sm font-semibold text-slate-600">Ghi chú: {item.adminNote}</p>}
                          {item.resolution === 'Replace' && item.replacementProductDetailId && (
                            <p className="mt-2 text-sm font-bold text-indigo-700">
                              Đổi sang: {item.replacementProductName || item.productName} · Size {item.replacementSizeName} · Màu {item.replacementVariantName} · SL {item.replacementQuantity}
                            </p>
                          )}
                        </div>
                      </div>
                      <div className="flex flex-wrap items-center gap-2 md:justify-end">
                        <span className="rounded-md bg-slate-100 px-3 py-2 text-xs font-bold text-slate-700">Yêu cầu: {item.requestedQuantity}</span>
                        <span className="rounded-md bg-emerald-50 px-3 py-2 text-xs font-black text-emerald-700">Đã duyệt: {item.approvedQuantity}</span>
                        <StatusBadge status={item.status} />
                        {item.resolution !== 'None' && <span className="rounded-md bg-indigo-50 px-3 py-2 text-xs font-black text-indigo-700">Xử lý: {getAfterSalesResolutionLabel(item.resolution)}</span>}
                      </div>
                    </article>
                  ))}
                </div>
              </div>

              {detail.imageUrls.length > 0 && (
                <div className="mt-5">
                  <p className="mb-3 flex items-center gap-2 text-sm font-black text-slate-800"><Image className="h-4 w-4" /> Ảnh bằng chứng</p>
                  <div className="flex flex-wrap gap-3">
                    {detail.imageUrls.map((url, index) => <a key={url} href={url} target="_blank" rel="noreferrer"><img src={url} alt={`Bằng chứng ${index + 1}`} className="h-24 w-24 rounded-lg border border-slate-200 object-cover" /></a>)}
                  </div>
                </div>
              )}

              {type === 'return' && detail.refundAmount > 0 && (
                <div className="mt-5 rounded-lg border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm font-bold text-emerald-800">
                  Số tiền hoàn: {new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(detail.refundAmount)}
                  {detail.refundMethod ? ` · ${detail.refundMethod}` : ''}
                </div>
              )}
            </>
          ) : null}
        </div>

        <footer className="flex shrink-0 justify-end gap-3 border-t border-slate-200 px-5 py-4 sm:px-6">
          {detail?.status === 'Requested' && (
            <button type="button" onClick={handleCancel} disabled={submitting} className="h-11 rounded-lg border border-red-200 px-5 text-sm font-black text-red-700 hover:bg-red-50 disabled:opacity-50">
              {submitting ? 'Đang hủy...' : 'Hủy yêu cầu'}
            </button>
          )}
          <button type="button" onClick={onClose} className="h-11 rounded-lg bg-slate-950 px-5 text-sm font-black text-white">Đóng</button>
        </footer>
      </section>
    </div>
  );
};

export default ReturnWarrantyRequestDetailModal;
