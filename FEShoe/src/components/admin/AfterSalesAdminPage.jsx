import { CalendarClock, Eye, Package, RefreshCcw, Save } from 'lucide-react';
import { useCallback, useEffect, useMemo, useState } from 'react';
import { getAdminReturnRequests, getReturnPolicy, updateReturnPolicy } from '../../api/returnApi';
import { getAdminWarrantyRequests, getWarrantyPolicy, updateWarrantyPolicy } from '../../api/warrantyApi';
import { formatDateTime, getAfterSalesStatusMeta, normalizeRequestListItem, RETURN_STATUS, WARRANTY_STATUS } from '../../utils/afterSales';
import { formatCurrency } from '../../utils/formatCurrency';
import Toast from '../toast/Toast';
import AfterSalesAdminDetailModal from './AfterSalesAdminDetailModal';

const configs = {
  return: {
    eyebrow: 'Quản trị hậu mãi',
    title: 'Quản lý trả hàng',
    getList: getAdminReturnRequests,
    statuses: RETURN_STATUS,
    empty: 'Chưa có yêu cầu trả hàng.',
  },
  warranty: {
    eyebrow: 'Quản trị hậu mãi',
    title: 'Quản lý bảo hành',
    getList: getAdminWarrantyRequests,
    statuses: WARRANTY_STATUS,
    empty: 'Chưa có yêu cầu bảo hành.',
  },
};

const AfterSalesAdminPage = ({ type }) => {
  const config = configs[type] || configs.return;
  const [requests, setRequests] = useState([]);
  const [statusFilter, setStatusFilter] = useState('');
  const [search, setSearch] = useState('');
  const [selectedId, setSelectedId] = useState(null);
  const [loading, setLoading] = useState(true);
  const [returnWindowDays, setReturnWindowDays] = useState(5);
  const [warrantyMonths, setWarrantyMonths] = useState(6);
  const [policyLoading, setPolicyLoading] = useState(type === 'return' || type === 'warranty');
  const [policySaving, setPolicySaving] = useState(false);
  const [toast, setToast] = useState({ message: '', type: 'error' });

  const loadRequests = useCallback(async () => {
    setLoading(true);
    try {
      const data = await config.getList(statusFilter);
      setRequests((data || []).map((item) => normalizeRequestListItem(item, type)));
    } catch (error) {
      setToast({ message: error.message, type: 'error' });
    } finally {
      setLoading(false);
    }
  }, [config, statusFilter, type]);

  useEffect(() => {
    let ignore = false;

    const loadInitial = async () => {
      try {
        const data = await config.getList(statusFilter);
        if (!ignore) setRequests((data || []).map((item) => normalizeRequestListItem(item, type)));
      } catch (error) {
        if (!ignore) setToast({ message: error.message, type: 'error' });
      } finally {
        if (!ignore) setLoading(false);
      }
    };

    loadInitial();
    return () => { ignore = true; };
  }, [config, statusFilter, type]);

  useEffect(() => {
    if (type !== 'return' && type !== 'warranty') return undefined;

    let ignore = false;
    const loadPolicy = async () => {
      setPolicyLoading(true);
      try {
        if (type === 'return') {
          const data = await getReturnPolicy();
          const days = Number(data?.returnWindowDays ?? data?.ReturnWindowDays ?? 5);
          if (!ignore) setReturnWindowDays(days);
        } else {
          const data = await getWarrantyPolicy();
          const months = Number(data?.warrantyMonths ?? data?.WarrantyMonths ?? 6);
          if (!ignore) setWarrantyMonths(months);
        }
      } catch (error) {
        if (!ignore) setToast({ message: error.message, type: 'error' });
      } finally {
        if (!ignore) setPolicyLoading(false);
      }
    };

    loadPolicy();
    return () => { ignore = true; };
  }, [type]);

  const filtered = useMemo(() => {
    const keyword = search.trim().toLowerCase();
    if (!keyword) return requests;
    return requests.filter((item) => `${item.id} ${item.orderId} ${item.customerName} ${item.email} ${item.reason}`.toLowerCase().includes(keyword));
  }, [requests, search]);

  const pendingCount = requests.filter((item) => item.status === 'Requested').length;

  const handleChanged = (message) => {
    setToast({ message, type: 'success' });
    loadRequests();
  };

  const handleSavePolicy = async () => {
    setPolicySaving(true);
    try {
      if (type === 'return') {
        const days = Number(returnWindowDays);
        if (!Number.isInteger(days) || days < 1 || days > 365) {
          throw new Error('Thời hạn trả hàng phải là số nguyên từ 1 đến 365 ngày.');
        }
        const data = await updateReturnPolicy(days);
        const savedDays = Number(data?.returnWindowDays ?? data?.ReturnWindowDays ?? days);
        setReturnWindowDays(savedDays);
        setToast({ message: `Đã thiết lập thời hạn trả hàng ${savedDays} ngày.`, type: 'success' });
      } else {
        const data = await updateWarrantyPolicy(warrantyMonths);
        const months = Number(data?.warrantyMonths ?? data?.WarrantyMonths ?? warrantyMonths);
        setWarrantyMonths(months);
        setToast({ message: `Đã áp dụng bảo hành ${months} tháng cho các đơn hàng mới.`, type: 'success' });
      }
    } catch (error) {
      setToast({ message: error.message, type: 'error' });
    } finally {
      setPolicySaving(false);
    }
  };

  return (
    <section>
      <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: 'error' })} />
      <div className="mb-6 flex flex-col justify-between gap-4 lg:flex-row lg:items-center">
        <div><p className="text-sm font-semibold uppercase tracking-wide text-slate-500">{config.eyebrow}</p><h1 className="mt-1 text-3xl font-black">{config.title}</h1></div>
        <button type="button" onClick={loadRequests} className="inline-flex h-11 items-center gap-2 rounded-lg border border-slate-300 bg-white px-4 text-sm font-bold text-slate-700 hover:border-slate-950"><RefreshCcw className="h-4 w-4" />Tải lại</button>
      </div>

      {type === 'return' && (
        <div className="mb-5 flex flex-col gap-4 rounded-lg border border-emerald-200 bg-white p-4 sm:flex-row sm:items-end sm:justify-between">
          <div>
            <p className="flex items-center gap-2 text-sm font-black text-slate-950">
              <CalendarClock className="h-5 w-5 text-emerald-600" />
              Thời hạn trả hàng
            </p>
            <p className="mt-1 text-sm font-semibold text-slate-500">Áp dụng khi kiểm tra điều kiện tạo yêu cầu trả hàng.</p>
          </div>
          <div className="flex flex-wrap items-end gap-3">
            <label className="grid gap-1 text-xs font-bold uppercase text-slate-500">
              Số ngày
              <div className="flex h-11 overflow-hidden rounded-lg border border-slate-300 bg-white focus-within:border-emerald-600">
                <input
                  type="number"
                  min="1"
                  max="365"
                  step="1"
                  value={returnWindowDays}
                  onChange={(event) => setReturnWindowDays(event.target.value)}
                  disabled={policyLoading || policySaving}
                  className="w-28 px-3 text-sm font-bold normal-case text-slate-950 outline-none disabled:opacity-60"
                />
                <span className="grid place-items-center border-l border-slate-200 px-3 text-sm font-bold normal-case text-slate-600">ngày</span>
              </div>
            </label>
            <button
              type="button"
              onClick={handleSavePolicy}
              disabled={policyLoading || policySaving}
              className="inline-flex h-11 items-center gap-2 rounded-lg bg-slate-950 px-4 text-sm font-bold text-white hover:bg-slate-800 disabled:cursor-not-allowed disabled:opacity-50"
            >
              <Save className="h-4 w-4" />
              {policySaving ? 'Đang lưu...' : 'Xác nhận'}
            </button>
          </div>
        </div>
      )}

      {type === 'warranty' && (
        <div className="mb-5 flex flex-col gap-4 rounded-lg border border-indigo-200 bg-white p-4 sm:flex-row sm:items-end sm:justify-between">
          <div>
            <p className="flex items-center gap-2 text-sm font-black text-slate-950">
              <CalendarClock className="h-5 w-5 text-indigo-600" />
              Thời hạn bảo hành cho đơn hàng mới
            </p>
            <p className="mt-1 text-sm font-semibold text-slate-500">Đơn đã tạo vẫn giữ nguyên thời hạn được cấp trước đó.</p>
          </div>
          <div className="flex items-end gap-3">
            <label className="grid gap-1 text-xs font-bold uppercase text-slate-500">
              Số tháng
              <select
                value={warrantyMonths}
                onChange={(event) => setWarrantyMonths(Number(event.target.value))}
                disabled={policyLoading || policySaving}
                className="h-11 min-w-36 rounded-lg border border-slate-300 bg-white px-3 text-sm font-bold normal-case text-slate-950 outline-none focus:border-indigo-600 disabled:opacity-60"
              >
                {Array.from({ length: 12 }, (_, index) => index + 1).map((months) => (
                  <option key={months} value={months}>{months} tháng</option>
                ))}
              </select>
            </label>
            <button
              type="button"
              onClick={handleSavePolicy}
              disabled={policyLoading || policySaving}
              className="inline-flex h-11 items-center gap-2 rounded-lg bg-slate-950 px-4 text-sm font-bold text-white hover:bg-slate-800 disabled:cursor-not-allowed disabled:opacity-50"
            >
              <Save className="h-4 w-4" />
              {policySaving ? 'Đang lưu...' : 'Lưu thời hạn'}
            </button>
          </div>
        </div>
      )}

      <div className="mb-5 grid gap-4 md:grid-cols-3">
        <div className="rounded-lg border border-slate-200 bg-white p-4"><p className="text-sm font-bold text-slate-500">Tổng yêu cầu</p><p className="mt-1 text-2xl font-black">{requests.length}</p></div>
        <div className="rounded-lg border border-amber-200 bg-amber-50 p-4"><p className="text-sm font-bold text-amber-700">Chờ duyệt</p><p className="mt-1 text-2xl font-black text-amber-800">{pendingCount}</p></div>
        <div className="rounded-lg border border-slate-200 bg-white p-4"><p className="text-sm font-bold text-slate-500">Đang hiển thị</p><p className="mt-1 text-2xl font-black">{filtered.length}</p></div>
      </div>

      <div className="mb-5 grid gap-3 rounded-lg border border-slate-200 bg-white p-4 md:grid-cols-[1fr_280px]">
        <input value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Tìm mã yêu cầu, đơn hàng, khách hàng..." className="h-11 rounded-lg border border-slate-300 px-4 outline-none focus:border-slate-950" />
        <select value={statusFilter} onChange={(event) => { setLoading(true); setStatusFilter(event.target.value); }} className="h-11 rounded-lg border border-slate-300 bg-white px-3 font-bold text-slate-700"><option value="">Tất cả trạng thái</option>{Object.entries(config.statuses).map(([name, value]) => <option key={name} value={value}>{getAfterSalesStatusMeta(name).label}</option>)}</select>
      </div>

      <div className="overflow-x-auto rounded-lg border border-slate-200 bg-white shadow-sm">
        <table className="w-full min-w-[980px] table-fixed text-left text-sm">
          <colgroup><col className="w-[11%]" /><col className="w-[10%]" /><col className="w-[21%]" /><col className="w-[25%]" /><col className="w-[14%]" /><col className="w-[13%]" /><col className="w-[6%]" /></colgroup>
          <thead className="bg-slate-100 text-xs font-bold uppercase text-slate-600"><tr><th className="px-4 py-3">Yêu cầu</th><th className="px-4 py-3">Đơn</th><th className="px-4 py-3">Khách hàng</th><th className="px-4 py-3">Lý do</th><th className="px-4 py-3">Ngày gửi</th><th className="px-4 py-3">Trạng thái</th><th className="px-3 py-3 text-center">Xem</th></tr></thead>
          <tbody className="divide-y divide-slate-200">
            {loading ? <tr><td colSpan="7" className="px-4 py-10 text-center font-semibold text-slate-500">Đang tải dữ liệu...</td></tr> : filtered.length ? filtered.map((item) => {
              const status = getAfterSalesStatusMeta(item.status);
              return <tr key={item.id}><td className="px-4 py-4 font-black">#{item.id}</td><td className="px-4 py-4 font-bold">#{item.orderId}<p className="text-xs text-slate-500">{item.itemCount} SP</p></td><td className="px-4 py-4"><p className="truncate font-black">{item.customerName}</p><p className="truncate text-xs font-semibold text-slate-500">{item.email}</p></td><td className="px-4 py-4"><p className="line-clamp-2 font-semibold text-slate-700">{item.reason}</p>{type === 'return' && item.refundAmount > 0 && <p className="mt-1 text-xs font-black text-emerald-700">Hoàn {formatCurrency(item.refundAmount)}</p>}</td><td className="px-4 py-4 font-semibold text-slate-600">{formatDateTime(item.requestedAt)}</td><td className="px-4 py-4"><span className={`inline-flex whitespace-nowrap rounded-full border px-3 py-1 text-xs font-black ${status.className}`}>{status.label}</span></td><td className="px-3 py-4 text-center"><button type="button" onClick={() => setSelectedId(item.id)} className="rounded-lg border border-slate-300 p-2 text-slate-700 hover:border-slate-950" title="Xem và xử lý"><Eye className="h-4 w-4" /></button></td></tr>;
            }) : <tr><td colSpan="7" className="px-4 py-12 text-center"><Package className="mx-auto h-9 w-9 text-slate-300" /><p className="mt-2 font-bold text-slate-500">{config.empty}</p></td></tr>}
          </tbody>
        </table>
      </div>

      {selectedId && <AfterSalesAdminDetailModal requestId={selectedId} type={type} onClose={() => setSelectedId(null)} onChanged={handleChanged} />}
    </section>
  );
};

export default AfterSalesAdminPage;
