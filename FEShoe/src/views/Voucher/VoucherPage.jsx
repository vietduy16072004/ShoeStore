import { Edit, Eye, Mail, Plus, Search, TicketPercent, Trash2 } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { deleteVoucher, getVouchers } from '../../api/voucherApi';
import Toast from '../../components/toast/Toast';
import CreateVoucherModal from './_CreateVoucherModal';
import DistributionModal from './_DistributeVoucherModal';
import EditVoucherModal from './_EditVoucherModal';
import VoucherDetailModal from './_VoucherDetailModal';

const valueOf = (source, ...keys) => keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null);
const normalizeVoucher = (voucher) => ({
  id: valueOf(voucher, 'voucher_Id', 'Voucher_Id'),
  code: valueOf(voucher, 'code', 'Code') || '',
  name: valueOf(voucher, 'name', 'Name') || '',
  description: valueOf(voucher, 'description', 'Description') || '',
  discountType: valueOf(voucher, 'discountType', 'DiscountType') || 1,
  discountValue: valueOf(voucher, 'discountValue', 'DiscountValue') || 0,
  maxDiscountAmount: valueOf(voucher, 'maxDiscountAmount', 'MaxDiscountAmount'),
  minOrderValue: valueOf(voucher, 'minOrderValue', 'MinOrderValue') || 0,
  startDate: valueOf(voucher, 'startDate', 'StartDate'),
  endDate: valueOf(voucher, 'endDate', 'EndDate'),
  usageLimit: valueOf(voucher, 'usageLimit', 'UsageLimit'),
  usageLimitPerUser: valueOf(voucher, 'usageLimitPerUser', 'UsageLimitPerUser'),
  distributionType: valueOf(voucher, 'distributionType', 'DistributionType') || 1,
  showOnHome: valueOf(voucher, 'showOnHome', 'ShowOnHome') ?? false,
  allowGuest: valueOf(voucher, 'allowGuest', 'AllowGuest') ?? false,
  isActive: valueOf(voucher, 'isActive', 'IsActive') ?? true,
  usedCount: valueOf(voucher, 'usedCount', 'UsedCount') || 0,
  assignedCount: valueOf(voucher, 'assignedCount', 'AssignedCount') || 0,
  discountDisplay: valueOf(voucher, 'discountDisplay', 'DiscountDisplay') || '',
  statusLabel: valueOf(voucher, 'statusLabel', 'StatusLabel') || '',
  raw: voucher,
});

const formatDate = (value) => value ? new Intl.DateTimeFormat('vi-VN', { dateStyle: 'short', timeStyle: 'short' }).format(new Date(value)) : '-';
const statusClassName = (status) => {
  if (status === 'Đang hoạt động') return 'border-emerald-200 bg-emerald-50 text-emerald-700';
  if (status === 'Sắp diễn ra') return 'border-sky-200 bg-sky-50 text-sky-700';
  return 'border-slate-200 bg-slate-100 text-slate-600';
};

const VoucherPage = () => {
  const [vouchers, setVouchers] = useState([]);
  const [loading, setLoading] = useState(true);
  const [search, setSearch] = useState('');
  const [toast, setToast] = useState({ message: '', type: 'error' });
  const [createOpen, setCreateOpen] = useState(false);
  const [distributionOpen, setDistributionOpen] = useState(false);
  const [editingVoucher, setEditingVoucher] = useState(null);
  const [viewingVoucherId, setViewingVoucherId] = useState(null);

  const loadVouchers = async ({ showLoading = true } = {}) => {
    try {
      if (showLoading) setLoading(true);
      const data = await getVouchers();
      setVouchers((data || []).map(normalizeVoucher));
    } catch (error) {
      setToast({ message: error.message, type: 'error' });
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    let isMounted = true;

    getVouchers()
      .then((data) => {
        if (isMounted) setVouchers((data || []).map(normalizeVoucher));
      })
      .catch((error) => {
        if (isMounted) setToast({ message: error.message, type: 'error' });
      })
      .finally(() => {
        if (isMounted) setLoading(false);
      });

    return () => {
      isMounted = false;
    };
  }, []);

  const filteredVouchers = useMemo(() => {
    const keyword = search.trim().toLowerCase();
    return vouchers.filter((voucher) => !keyword || [voucher.code, voucher.name, voucher.statusLabel].some((value) => value.toLowerCase().includes(keyword)));
  }, [search, vouchers]);

  const handleSaved = async (message) => {
    setCreateOpen(false);
    setEditingVoucher(null);
    setDistributionOpen(false);
    setToast({ message, type: 'success' });
    await loadVouchers({ showLoading: false });
  };

  const handleDelete = async (voucher) => {
    if (!window.confirm(`Xóa hoặc ngừng hoạt động voucher "${voucher.code}"?`)) return;
    try {
      const result = await deleteVoucher(voucher.id);
      setToast({ message: valueOf(result, 'message', 'Message') || 'Đã xử lý voucher.', type: 'success' });
      await loadVouchers({ showLoading: false });
    } catch (error) {
      setToast({ message: error.message, type: 'error' });
    }
  };

  return (
    <section>
      <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: 'error' })} />
      <div className="mb-6 flex flex-col justify-between gap-4 xl:flex-row xl:items-center">
        <div><p className="text-sm font-semibold uppercase tracking-wide text-slate-500">Quản lý khuyến mãi</p><h1 className="mt-1 text-3xl font-black">Voucher đơn hàng</h1></div>
        <div className="flex flex-wrap gap-3">
          <button onClick={() => setDistributionOpen(true)} className="inline-flex h-11 items-center gap-2 rounded-lg border border-slate-300 bg-white px-4 text-sm font-bold text-slate-800 hover:border-slate-950"><Mail className="h-4 w-4" />Gửi voucher</button>
          <button onClick={() => setCreateOpen(true)} className="inline-flex h-11 items-center gap-2 rounded-lg bg-slate-950 px-4 text-sm font-bold text-white hover:bg-slate-800"><Plus className="h-4 w-4" />Thêm voucher</button>
        </div>
      </div>

      <div className="mb-5 rounded-lg border border-slate-200 bg-white p-4">
        <label className="relative block max-w-2xl"><Search className="absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" /><input value={search} onChange={(event) => setSearch(event.target.value)} className="h-11 w-full rounded-lg border border-slate-300 pl-10 pr-3 outline-none focus:border-slate-950" placeholder="Tìm mã, tên hoặc trạng thái voucher" /></label>
      </div>

      <div className="overflow-x-auto rounded-lg border border-slate-200 bg-white shadow-sm">
        <table className="w-full min-w-[1080px] table-fixed text-left text-sm">
          <colgroup><col className="w-[22%]" /><col className="w-[11%]" /><col className="w-[19%]" /><col className="w-[12%]" /><col className="w-[12%]" /><col className="w-[11%]" /><col className="w-[13%]" /></colgroup>
          <thead className="bg-slate-100 text-xs font-bold uppercase tracking-wide text-slate-600"><tr><th className="px-4 py-3">Voucher</th><th className="px-4 py-3">Mức giảm</th><th className="px-4 py-3">Thời gian</th><th className="px-4 py-3">Phạm vi</th><th className="px-4 py-3">Lượt dùng</th><th className="px-4 py-3">Trạng thái</th><th className="px-4 py-3 text-right">Thao tác</th></tr></thead>
          <tbody className="divide-y divide-slate-200">
            {loading ? <tr><td colSpan="7" className="px-4 py-10 text-center font-semibold text-slate-500">Đang tải voucher...</td></tr> : filteredVouchers.length ? filteredVouchers.map((voucher) => (
              <tr key={voucher.id}>
                <td className="px-4 py-4"><div className="flex items-center gap-3"><span className="flex h-10 w-10 shrink-0 items-center justify-center rounded-lg bg-indigo-50 text-indigo-700"><TicketPercent className="h-5 w-5" /></span><span className="min-w-0"><span className="block truncate font-black" title={voucher.code}>{voucher.code}</span><span className="block truncate text-xs font-semibold text-slate-500" title={voucher.name}>{voucher.name}</span></span></div></td>
                <td className="px-4 py-4 font-black text-emerald-700">{voucher.discountDisplay}</td>
                <td className="px-4 py-4 text-xs font-semibold leading-5 text-slate-600"><span className="block">{formatDate(voucher.startDate)}</span><span className="block">đến {formatDate(voucher.endDate)}</span></td>
                <td className="px-4 py-4"><span className="block font-bold">{Number(voucher.distributionType) === 1 ? 'Công khai' : 'Cấp riêng'}</span><span className="text-xs text-slate-500">{voucher.assignedCount} tài khoản</span></td>
                <td className="px-4 py-4"><span className="font-black">{voucher.usedCount}</span><span className="text-slate-500"> / {voucher.usageLimit || '∞'}</span></td>
                <td className="px-4 py-4"><span className={`inline-flex whitespace-nowrap rounded-full border px-3 py-1 text-xs font-bold ${statusClassName(voucher.statusLabel)}`}>{voucher.statusLabel}</span></td>
                <td className="px-4 py-4"><div className="flex justify-end gap-2"><button title="Xem chi tiết voucher" onClick={() => setViewingVoucherId(voucher.id)} className="rounded-lg border border-slate-300 p-2 text-slate-700 hover:border-slate-950"><Eye className="h-4 w-4" /></button><button title="Sửa voucher" onClick={() => setEditingVoucher(voucher)} className="rounded-lg border border-slate-300 p-2 text-slate-700 hover:border-slate-950"><Edit className="h-4 w-4" /></button><button title="Xóa hoặc ngừng voucher" onClick={() => handleDelete(voucher)} className="rounded-lg border border-red-200 p-2 text-red-600 hover:bg-red-50"><Trash2 className="h-4 w-4" /></button></div></td>
              </tr>
            )) : <tr><td colSpan="7" className="px-4 py-10 text-center font-semibold text-slate-500">Không có voucher.</td></tr>}
          </tbody>
        </table>
      </div>
      <p className="mt-5 text-sm font-medium text-slate-600">Hiển thị {filteredVouchers.length}/{vouchers.length} voucher</p>

      {createOpen && <CreateVoucherModal onClose={() => setCreateOpen(false)} onSaved={handleSaved} />}
      {editingVoucher && <EditVoucherModal voucher={editingVoucher} onClose={() => setEditingVoucher(null)} onSaved={handleSaved} />}
      {distributionOpen && <DistributionModal vouchers={vouchers} onClose={() => setDistributionOpen(false)} onSaved={handleSaved} />}
      {viewingVoucherId && <VoucherDetailModal voucherId={viewingVoucherId} onClose={() => setViewingVoucherId(null)} />}
    </section>
  );
};

export default VoucherPage;
