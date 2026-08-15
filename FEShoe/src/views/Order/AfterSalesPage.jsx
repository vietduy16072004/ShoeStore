import { ArrowLeft, Eye, PackageCheck, RefreshCcw, ShieldCheck } from 'lucide-react';
import { useCallback, useEffect, useState } from 'react';
import { Link, Navigate } from 'react-router-dom';
import { getMyReturnRequests } from '../../api/returnApi';
import { getMyWarrantyRequests } from '../../api/warrantyApi';
import CatalogHeader from '../../components/catalog/CatalogHeader';
import ReturnWarrantyRequestDetailModal from '../../components/order/ReturnWarrantyRequestDetailModal';
import Toast from '../../components/toast/Toast';
import { getAuthUser } from '../../utils/authStorage';
import { formatDateTime, getAfterSalesStatusMeta, normalizeRequestListItem } from '../../utils/afterSales';

const tabConfig = {
  return: { label: 'Trả hàng', empty: 'Bạn chưa có yêu cầu trả hàng.', getList: getMyReturnRequests, Icon: PackageCheck },
  warranty: { label: 'Bảo hành', empty: 'Bạn chưa có yêu cầu bảo hành.', getList: getMyWarrantyRequests, Icon: ShieldCheck },
};

const AfterSalesPage = () => {
  const authUser = getAuthUser();
  const [tab, setTab] = useState('return');
  const [requests, setRequests] = useState([]);
  const [selectedId, setSelectedId] = useState(null);
  const [loading, setLoading] = useState(true);
  const [toast, setToast] = useState({ message: '', type: 'error' });
  const config = tabConfig[tab];

  const loadRequests = useCallback(async () => {
    setLoading(true);
    try {
      const data = await config.getList();
      setRequests((data || []).map((item) => normalizeRequestListItem(item, tab)));
    } catch (error) {
      setToast({ message: error.message, type: 'error' });
    } finally {
      setLoading(false);
    }
  }, [config, tab]);

  useEffect(() => {
    let ignore = false;

    const loadInitial = async () => {
      try {
        const data = await config.getList();
        if (!ignore) setRequests((data || []).map((item) => normalizeRequestListItem(item, tab)));
      } catch (error) {
        if (!ignore) setToast({ message: error.message, type: 'error' });
      } finally {
        if (!ignore) setLoading(false);
      }
    };

    loadInitial();
    return () => { ignore = true; };
  }, [config, tab]);

  if (!authUser?.token) return <Navigate to="/login" replace />;

  const handleChanged = (message) => {
    setToast({ message, type: 'success' });
    loadRequests();
  };

  return (
    <main className="min-h-screen bg-slate-50 text-slate-950">
      <CatalogHeader />
      <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: 'error' })} />

      <section className="mx-auto max-w-7xl px-4 py-8 sm:px-6 lg:px-8">
        <div className="mb-6 flex flex-col justify-between gap-4 sm:flex-row sm:items-end">
          <div>
            <p className="text-sm font-bold uppercase tracking-wide text-slate-500">Chăm sóc sau mua hàng</p>
            <h1 className="text-3xl font-black">Trả hàng và bảo hành</h1>
          </div>
          <div className="flex gap-3">
            <Link to="/orders" className="inline-flex h-11 items-center justify-center gap-2 rounded-lg border border-slate-300 bg-white px-4 text-sm font-bold text-slate-700 hover:border-slate-950">
              <ArrowLeft className="h-4 w-4" /> Lịch sử đơn hàng
            </Link>
            <button type="button" onClick={loadRequests} className="inline-flex h-11 items-center justify-center gap-2 rounded-lg border border-slate-300 bg-white px-4 text-sm font-bold text-slate-700 hover:border-slate-950">
              <RefreshCcw className="h-4 w-4" /> Tải lại
            </button>
          </div>
        </div>

        <div className="mb-5 inline-flex rounded-lg border border-slate-300 bg-white p-1">
          {Object.entries(tabConfig).map(([key, item]) => {
            const Icon = item.Icon;
            return (
              <button key={key} type="button" onClick={() => { setLoading(true); setTab(key); }} className={`inline-flex h-10 items-center gap-2 rounded-md px-4 text-sm font-black ${tab === key ? 'bg-slate-950 text-white' : 'text-slate-600 hover:bg-slate-100'}`}>
                <Icon className="h-4 w-4" /> {item.label}
              </button>
            );
          })}
        </div>

        <div className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
          <table className="w-full min-w-[860px] table-fixed text-left text-sm">
            <colgroup><col className="w-[13%]" /><col className="w-[15%]" /><col className="w-[31%]" /><col className="w-[17%]" /><col className="w-[17%]" /><col className="w-[7%]" /></colgroup>
            <thead className="bg-slate-100 text-xs font-bold uppercase text-slate-600">
              <tr><th className="px-4 py-3">Yêu cầu</th><th className="px-4 py-3">Đơn hàng</th><th className="px-4 py-3">Lý do</th><th className="px-4 py-3">Ngày gửi</th><th className="px-4 py-3">Trạng thái</th><th className="px-4 py-3 text-right">Xem</th></tr>
            </thead>
            <tbody className="divide-y divide-slate-200">
              {loading ? (
                <tr><td colSpan="6" className="px-4 py-10 text-center font-semibold text-slate-500">Đang tải dữ liệu...</td></tr>
              ) : requests.length ? requests.map((item) => {
                const status = getAfterSalesStatusMeta(item.status);
                return (
                  <tr key={item.id}>
                    <td className="px-4 py-4 font-black">#{item.id}</td>
                    <td className="px-4 py-4 font-bold">#{item.orderId}<p className="mt-1 text-xs text-slate-500">{item.itemCount} sản phẩm</p></td>
                    <td className="px-4 py-4 font-semibold text-slate-700"><p className="line-clamp-2">{item.reason}</p></td>
                    <td className="px-4 py-4 font-semibold text-slate-600">{formatDateTime(item.requestedAt)}</td>
                    <td className="px-4 py-4"><span className={`inline-flex whitespace-nowrap rounded-full border px-3 py-1 text-xs font-black ${status.className}`}>{status.label}</span></td>
                    <td className="px-4 py-4 text-right"><button type="button" onClick={() => setSelectedId(item.id)} className="rounded-lg border border-slate-300 p-2 text-slate-700 hover:border-slate-950" title="Xem chi tiết"><Eye className="h-4 w-4" /></button></td>
                  </tr>
                );
              }) : <tr><td colSpan="6" className="px-4 py-12 text-center font-semibold text-slate-500">{config.empty}</td></tr>}
            </tbody>
          </table>
        </div>
      </section>

      {selectedId && <ReturnWarrantyRequestDetailModal requestId={selectedId} type={tab} onClose={() => setSelectedId(null)} onChanged={handleChanged} />}
    </main>
  );
};

export default AfterSalesPage;
