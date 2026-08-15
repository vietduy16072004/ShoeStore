import { AlertTriangle, Image, Package, Save, X } from 'lucide-react';
import { useEffect, useState } from 'react';
import { getProductDetailById, getProductDetailsByProductId } from '../../api/productDetailApi';
import {
  getAdminReturnRequestDetail,
  reviewReturnRequest,
  updateReturnRequestStatus,
} from '../../api/returnApi';
import {
  getAdminWarrantyRequestDetail,
  reviewWarrantyRequest,
  updateWarrantyRequestStatus,
} from '../../api/warrantyApi';
import {
  formatDateTime,
  getAfterSalesStatusMeta,
  normalizeRequestDetail,
  RETURN_RESOLUTION,
  RETURN_STATUS,
  valueOf,
  WARRANTY_RESOLUTION,
  WARRANTY_STATUS,
} from '../../utils/afterSales';
import { formatCurrency } from '../../utils/formatCurrency';

const configs = {
  return: {
    title: 'Chi tiết yêu cầu trả hàng',
    getDetail: getAdminReturnRequestDetail,
    review: reviewReturnRequest,
    updateStatus: updateReturnRequestStatus,
    statuses: RETURN_STATUS,
    transitions: {
      Approved: ['AwaitingReturn', 'Canceled'],
      PartiallyApproved: ['AwaitingReturn', 'Canceled'],
      AwaitingReturn: ['Received', 'Canceled'],
      Received: ['Inspecting'],
      Inspecting: ['Refunded', 'Replacing', 'Rejected'],
      Refunded: ['Completed'],
      Replacing: ['ReturningToCustomer'],
      ReturningToCustomer: ['Completed'],
    },
  },
  warranty: {
    title: 'Chi tiết yêu cầu bảo hành',
    getDetail: getAdminWarrantyRequestDetail,
    review: reviewWarrantyRequest,
    updateStatus: updateWarrantyRequestStatus,
    statuses: WARRANTY_STATUS,
    transitions: {
      Approved: ['AwaitingProduct', 'Canceled'],
      PartiallyApproved: ['AwaitingProduct', 'Canceled'],
      AwaitingProduct: ['Received', 'Canceled'],
      Received: ['Inspecting'],
      Inspecting: ['Repairing', 'Replacing', 'Rejected'],
      Repairing: ['ReturningToCustomer'],
      Replacing: ['ReturningToCustomer'],
      ReturningToCustomer: ['Completed'],
    },
  },
};

const StatusBadge = ({ status }) => {
  const meta = getAfterSalesStatusMeta(status);
  return <span className={`inline-flex whitespace-nowrap rounded-full border px-3 py-1 text-xs font-black ${meta.className}`}>{meta.label}</span>;
};

const normalizeReplacement = (item) => ({
  id: Number(valueOf(item, 'productDetail_Id', 'ProductDetail_Id')),
  productId: Number(valueOf(item, 'product_Id', 'Product_Id')),
  sizeName: valueOf(item, 'size_Name', 'Size_Name') || '-',
  variantName: valueOf(item, 'variants_Name', 'Variants_Name') || '-',
  quantity: Number(valueOf(item, 'quantity', 'Quantity') || 0),
});

const getReplaceResolution = (type) => type === 'return'
  ? RETURN_RESOLUTION.Replace
  : WARRANTY_RESOLUTION.Replace;

const getDefaultResolution = (type) => type === 'return'
  ? RETURN_RESOLUTION.None
  : WARRANTY_RESOLUTION.Repair;

const AfterSalesAdminDetailModal = ({ requestId, type, onClose, onChanged }) => {
  const config = configs[type] || configs.return;
  const [detail, setDetail] = useState(null);
  const [reviewItems, setReviewItems] = useState({});
  const [nextStatus, setNextStatus] = useState('');
  const [adminNote, setAdminNote] = useState('');
  const [refund, setRefund] = useState({ method: '', code: '' });
  const [restock, setRestock] = useState({});
  const [decisions, setDecisions] = useState({});
  const [replacementOptions, setReplacementOptions] = useState({});
  const [loading, setLoading] = useState(true);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState('');

  const loadDetail = async () => {
    setLoading(true);
    setError('');
    try {
      const data = normalizeRequestDetail(await config.getDetail(requestId), type);
      setDetail(data);
      setAdminNote(data.adminNote || '');
      setReviewItems(Object.fromEntries(data.items.map((item) => [item.id, { approvedQuantity: item.approvedQuantity, adminNote: item.adminNote || '' }])));
      setRestock(Object.fromEntries(data.items.map((item) => [item.id, item.restockQuantity || 0])));
      setDecisions(Object.fromEntries(data.items.map((item) => [item.id, {
        resolution: item.resolution === 'Replace' ? getReplaceResolution(type) : getDefaultResolution(type),
        replacementProductDetailId: item.replacementProductDetailId || '',
        replacementQuantity: item.replacementQuantity || Math.max(1, item.approvedQuantity),
        adminNote: item.adminNote || '',
      }])));
    } catch (requestError) {
      setError(requestError.message);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    let ignore = false;

    const loadInitial = async () => {
      try {
        const data = normalizeRequestDetail(await config.getDetail(requestId), type);
        if (ignore) return;
        setDetail(data);
        setAdminNote(data.adminNote || '');
        setReviewItems(Object.fromEntries(data.items.map((item) => [item.id, { approvedQuantity: item.approvedQuantity, adminNote: item.adminNote || '' }])));
        setRestock(Object.fromEntries(data.items.map((item) => [item.id, item.restockQuantity || 0])));
        setDecisions(Object.fromEntries(data.items.map((item) => [item.id, {
          resolution: item.resolution === 'Replace' ? getReplaceResolution(type) : getDefaultResolution(type),
          replacementProductDetailId: item.replacementProductDetailId || '',
          replacementQuantity: item.replacementQuantity || Math.max(1, item.approvedQuantity),
          adminNote: item.adminNote || '',
        }])));
      } catch (requestError) {
        if (!ignore) setError(requestError.message);
      } finally {
        if (!ignore) setLoading(false);
      }
    };

    loadInitial();
    return () => { ignore = true; };
  }, [config, requestId, type]);

  const transitions = config.transitions[detail?.status] || [];

  const loadReplacementOptions = async () => {
    const approvedItems = detail.items.filter((item) => item.approvedQuantity > 0);
    const entries = await Promise.all(approvedItems.map(async (item) => {
      const current = await getProductDetailById(item.productDetailId);
      const productId = Number(valueOf(current, 'product_Id', 'Product_Id'));
      const list = productId ? await getProductDetailsByProductId(productId) : [];
      return [item.id, (list || []).map(normalizeReplacement).filter((option) => option.quantity > 0)];
    }));
    setReplacementOptions(Object.fromEntries(entries));
  };

  const handleStatusSelection = async (value) => {
    setNextStatus(value);
    setError('');
    if (value === 'Replacing') {
      const replaceResolution = getReplaceResolution(type);
      setDecisions((current) => Object.fromEntries(detail.items.map((item) => [
        item.id,
        {
          ...current[item.id],
          resolution: replaceResolution,
          replacementQuantity: current[item.id]?.replacementQuantity || Math.max(1, item.approvedQuantity),
        },
      ])));

      if (Object.keys(replacementOptions).length) return;
      try {
        await loadReplacementOptions();
      } catch (requestError) {
        setError(`Không tải được cấu hình thay thế: ${requestError.message}`);
      }
    }
  };

  const submitReview = async () => {
    setSubmitting(true);
    setError('');
    try {
      const items = detail.items.map((item) => ({
        [`${type === 'return' ? 'return' : 'warranty'}RequestItem_Id`]: item.id,
        approvedQuantity: Math.min(item.requestedQuantity, Math.max(0, Number(reviewItems[item.id]?.approvedQuantity) || 0)),
        adminNote: reviewItems[item.id]?.adminNote || '',
      }));
      await config.review(requestId, { items, adminNote });
      onChanged?.('Đã duyệt yêu cầu theo từng sản phẩm.');
      await loadDetail();
    } catch (requestError) {
      setError(requestError.message);
    } finally {
      setSubmitting(false);
    }
  };

  const submitStatus = async () => {
    if (!nextStatus) return setError('Vui lòng chọn trạng thái tiếp theo.');
    setSubmitting(true);
    setError('');
    try {
      const payload = { newStatus: config.statuses[nextStatus], adminNote, items: [] };
      if (nextStatus === 'Replacing') {
        const replaceResolution = getReplaceResolution(type);
        payload.items = detail.items.filter((item) => item.approvedQuantity > 0).map((item) => {
          const decision = decisions[item.id] || {};
          return {
            [`${type === 'return' ? 'return' : 'warranty'}RequestItem_Id`]: item.id,
            resolution: replaceResolution,
            replacementProductDetail_Id: Number(decision.replacementProductDetailId) || null,
            replacementQuantity: item.approvedQuantity,
            adminNote: decision.adminNote || '',
          };
        });

        if (payload.items.some((item) => !item.replacementProductDetail_Id)) {
          setSubmitting(false);
          return setError('Vui lòng chọn sản phẩm thay thế cho từng sản phẩm được duyệt.');
        }
      } else if (type === 'return') {
        if (nextStatus === 'Refunded') {
          if (!refund.method) {
            setSubmitting(false);
            return setError('Vui lòng chọn phương thức hoàn tiền.');
          }
          payload.refundMethod = refund.method;
          payload.refundTransactionCode = refund.method === 'Chuyển khoản' ? refund.code : '';
        }
        if (nextStatus === 'Completed') {
          payload.items = detail.items.filter((item) => item.approvedQuantity > 0).map((item) => ({
            returnRequestItem_Id: item.id,
            restockQuantity: Math.min(item.approvedQuantity, Math.max(0, Number(restock[item.id]) || 0)),
          }));
        }
      }

      await config.updateStatus(requestId, payload);
      onChanged?.('Đã cập nhật tiến trình xử lý.');
      setNextStatus('');
      await loadDetail();
    } catch (requestError) {
      setError(requestError.message);
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="fixed inset-0 z-[60] flex items-center justify-center bg-slate-950/70 p-3 backdrop-blur-sm sm:p-5">
      <section className="flex max-h-[94vh] w-full max-w-6xl flex-col overflow-hidden rounded-xl bg-white shadow-2xl">
        <header className="flex shrink-0 items-center justify-between border-b border-slate-200 px-5 py-4 sm:px-6">
          <div><p className="text-xs font-bold uppercase text-slate-500">Đơn hàng #{detail?.orderId || '-'}</p><h2 className="text-2xl font-black">{config.title} #{requestId}</h2></div>
          <button type="button" onClick={onClose} className="rounded-lg p-2 text-slate-500 hover:bg-slate-100" aria-label="Đóng"><X className="h-5 w-5" /></button>
        </header>

        <div className="overflow-y-auto p-5 sm:p-6">
          {error && <div className="mb-4 flex gap-2 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm font-bold text-red-700"><AlertTriangle className="h-4 w-4 shrink-0" />{error}</div>}
          {loading ? <div className="h-96 animate-pulse rounded-lg bg-slate-100" /> : detail && (
            <>
              <div className="grid gap-3 lg:grid-cols-4">
                <div className="rounded-lg border border-slate-200 bg-slate-50 p-4"><p className="text-xs font-bold uppercase text-slate-500">Trạng thái</p><div className="mt-2"><StatusBadge status={detail.status} /></div><p className="mt-3 text-xs font-semibold text-slate-500">{formatDateTime(detail.requestedAt)}</p></div>
                <div className="rounded-lg border border-slate-200 bg-slate-50 p-4"><p className="text-xs font-bold uppercase text-slate-500">Khách hàng</p><p className="mt-2 font-black">{detail.customerName}</p><p className="mt-1 truncate text-sm font-semibold text-slate-500">{detail.email}</p></div>
                <div className="rounded-lg border border-slate-200 bg-slate-50 p-4 lg:col-span-2"><p className="text-xs font-bold uppercase text-slate-500">Lý do</p><p className="mt-2 font-bold">{detail.reason}</p>{detail.customerNote && <p className="mt-1 text-sm font-semibold text-slate-500">{detail.customerNote}</p>}</div>
              </div>

              <div className="mt-5 overflow-hidden rounded-lg border border-slate-200">
                <div className="border-b border-slate-200 bg-slate-100 px-4 py-3 text-xs font-black uppercase text-slate-600">Xử lý theo từng sản phẩm</div>
                <div className="divide-y divide-slate-200">
                  {detail.items.map((item) => {
                    const decision = decisions[item.id] || {};
                    const options = replacementOptions[item.id] || [];
                    return (
                      <article key={item.id} className="p-4">
                        <div className="grid gap-4 lg:grid-cols-[1fr_auto] lg:items-center">
                          <div className="flex min-w-0 gap-3">
                            <div className="flex h-16 w-16 shrink-0 items-center justify-center overflow-hidden rounded-lg bg-slate-100">{item.imageUrl ? <img src={item.imageUrl} alt={item.productName} className="h-full w-full object-cover" /> : <Package className="h-6 w-6 text-slate-400" />}</div>
                            <div><h3 className="font-black">{item.productName}</h3><p className="mt-1 text-xs font-semibold text-slate-500">Size {item.sizeName} · Màu {item.variantName}</p>{item.adminNote && <p className="mt-2 text-xs font-semibold text-slate-600">{item.adminNote}</p>}{item.resolution === 'Replace' && item.replacementProductDetailId && <p className="mt-2 text-xs font-black text-indigo-700">Đổi sang: {item.replacementProductName || item.productName} · Size {item.replacementSizeName} · Màu {item.replacementVariantName} · SL {item.replacementQuantity}</p>}</div>
                          </div>
                          <div className="flex flex-wrap items-center gap-2"><span className="rounded-md bg-slate-100 px-3 py-2 text-xs font-bold">Đã mua {item.purchasedQuantity}</span><span className="rounded-md bg-amber-50 px-3 py-2 text-xs font-black text-amber-700">Yêu cầu {item.requestedQuantity}</span><span className="rounded-md bg-emerald-50 px-3 py-2 text-xs font-black text-emerald-700">Duyệt {item.approvedQuantity}</span><StatusBadge status={item.status} /></div>
                        </div>

                        {detail.status === 'Requested' && (
                          <div className="mt-3 grid gap-3 border-t border-slate-200 pt-3 sm:grid-cols-[180px_1fr]">
                            <label className="text-xs font-bold text-slate-600">Số lượng duyệt<input type="number" min="0" max={item.requestedQuantity} value={reviewItems[item.id]?.approvedQuantity ?? 0} onChange={(event) => setReviewItems((current) => ({ ...current, [item.id]: { ...current[item.id], approvedQuantity: event.target.value } }))} className="mt-1 h-10 w-full rounded-lg border border-slate-300 px-3 font-black outline-none focus:border-slate-950" /></label>
                            <label className="text-xs font-bold text-slate-600">Ghi chú cho sản phẩm<input value={reviewItems[item.id]?.adminNote || ''} onChange={(event) => setReviewItems((current) => ({ ...current, [item.id]: { ...current[item.id], adminNote: event.target.value } }))} className="mt-1 h-10 w-full rounded-lg border border-slate-300 px-3 outline-none focus:border-slate-950" /></label>
                          </div>
                        )}

                        {type === 'return' && nextStatus === 'Completed' && item.approvedQuantity > 0 && <label className="mt-3 block max-w-xs text-xs font-bold text-slate-600">Số lượng nhập lại kho<input type="number" min="0" max={item.approvedQuantity} value={restock[item.id] ?? 0} onChange={(event) => setRestock((current) => ({ ...current, [item.id]: event.target.value }))} className="mt-1 h-10 w-full rounded-lg border border-slate-300 px-3 font-black" /></label>}

                        {nextStatus === 'Replacing' && item.approvedQuantity > 0 && (
                          <div className="mt-3 grid gap-3 border-t border-slate-200 pt-3 md:grid-cols-3">
                            <label className="text-xs font-bold text-slate-600">Sản phẩm thay thế<select value={decision.replacementProductDetailId || ''} onChange={(event) => setDecisions((current) => ({ ...current, [item.id]: { ...current[item.id], resolution: getReplaceResolution(type), replacementProductDetailId: event.target.value } }))} className="mt-1 h-10 w-full rounded-lg border border-slate-300 px-3"><option value="">Chọn sản phẩm thay thế</option>{options.map((option) => <option key={option.id} value={option.id}>Size {option.sizeName} · {option.variantName} · Kho {option.quantity}</option>)}</select></label>
                            <label className="text-xs font-bold text-slate-600">Số lượng đổi<input type="number" min={item.approvedQuantity} max={item.approvedQuantity} value={item.approvedQuantity} readOnly className="mt-1 h-10 w-full cursor-not-allowed rounded-lg border border-slate-300 bg-slate-100 px-3" /></label>
                            <label className="text-xs font-bold text-slate-600">Ghi chú<input value={decision.adminNote || ''} onChange={(event) => setDecisions((current) => ({ ...current, [item.id]: { ...current[item.id], adminNote: event.target.value } }))} className="mt-1 h-10 w-full rounded-lg border border-slate-300 px-3" /></label>
                          </div>
                        )}
                      </article>
                    );
                  })}
                </div>
              </div>

              {detail.imageUrls.length > 0 && <div className="mt-5"><p className="mb-3 flex items-center gap-2 text-sm font-black"><Image className="h-4 w-4" />Ảnh bằng chứng</p><div className="flex flex-wrap gap-3">{detail.imageUrls.map((url, index) => <a key={url} href={url} target="_blank" rel="noreferrer"><img src={url} alt={`Bằng chứng ${index + 1}`} className="h-24 w-24 rounded-lg border border-slate-200 object-cover" /></a>)}</div></div>}

              <div className="mt-5 rounded-lg border border-slate-200 bg-slate-50 p-4">
                <label className="block text-sm font-bold text-slate-700">Ghi chú xử lý<textarea rows="3" maxLength="1000" value={adminNote} onChange={(event) => setAdminNote(event.target.value)} className="mt-2 w-full rounded-lg border border-slate-300 bg-white px-3 py-2 outline-none focus:border-slate-950" /></label>
                {detail.status === 'Requested' ? (
                  <div className="mt-3 flex justify-end"><button type="button" onClick={submitReview} disabled={submitting} className="inline-flex h-11 items-center gap-2 rounded-lg bg-slate-950 px-5 text-sm font-black text-white disabled:opacity-50"><Save className="h-4 w-4" />{submitting ? 'Đang lưu...' : 'Lưu kết quả duyệt'}</button></div>
                ) : transitions.length > 0 && (
                  <div className="mt-3 grid gap-3 lg:grid-cols-[1fr_auto] lg:items-end">
                    <div className="grid gap-3 sm:grid-cols-3">
                      <label className="text-xs font-bold text-slate-600">Trạng thái tiếp theo<select value={nextStatus} onChange={(event) => handleStatusSelection(event.target.value)} className="mt-1 h-11 w-full rounded-lg border border-slate-300 bg-white px-3 font-bold"><option value="">Chọn trạng thái</option>{transitions.map((status) => <option key={status} value={status}>{getAfterSalesStatusMeta(status).label}</option>)}</select></label>
                      {type === 'return' && nextStatus === 'Refunded' && <><label className="text-xs font-bold text-slate-600">Phương thức hoàn<select value={refund.method} onChange={(event) => setRefund((current) => ({ method: event.target.value, code: event.target.value === 'Chuyển khoản' ? current.code : '' }))} className="mt-1 h-11 w-full rounded-lg border border-slate-300 bg-white px-3"><option value="">Chọn phương thức</option><option value="Tiền mặt">Tiền mặt</option><option value="Chuyển khoản">Chuyển khoản</option></select></label><label className="text-xs font-bold text-slate-600">Mã giao dịch<input value={refund.code} onChange={(event) => setRefund((current) => ({ ...current, code: event.target.value }))} disabled={refund.method !== 'Chuyển khoản'} placeholder={refund.method === 'Chuyển khoản' ? 'Nhập mã giao dịch' : 'Không áp dụng'} className="mt-1 h-11 w-full rounded-lg border border-slate-300 bg-white px-3 disabled:cursor-not-allowed disabled:bg-slate-100 disabled:text-slate-400" /></label></>}
                    </div>
                    <button type="button" onClick={submitStatus} disabled={submitting || !nextStatus} className="h-11 rounded-lg bg-indigo-600 px-5 text-sm font-black text-white disabled:opacity-50">{submitting ? 'Đang cập nhật...' : 'Cập nhật tiến trình'}</button>
                  </div>
                )}
              </div>

              {type === 'return' && detail.refundAmount > 0 && <p className="mt-4 text-right text-sm font-black text-emerald-700">Giá trị hoàn: {formatCurrency(detail.refundAmount)}</p>}
            </>
          )}
        </div>
      </section>
    </div>
  );
};

export default AfterSalesAdminDetailModal;
